using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Tino.Infrastructure;

namespace Tino.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, TinoDbContext db, IConfiguration configuration) : ControllerBase
{
    public sealed record RegisterRequest(
        [property: EmailAddress] string Email,
        [property: MinLength(8), MaxLength(200)] string Password);

    public sealed record LoginRequest(
        [property: EmailAddress] string Email,
        [property: Required] string Password);

    public sealed record UserDto(string Id, string Email, bool IsAdministrator = false);

    public sealed record SetInitialPasswordRequest(
        [property: EmailAddress, Required] string Email,
        [property: MinLength(12), MaxLength(200), Required] string Password,
        [property: RegularExpression("^[a-f0-9]{64}$"), Required] string SetupToken);

    /// <summary>Activate a pre-provisioned account using a single-use setup link.</summary>
    [HttpPost("set-initial-password")]
    public async Task<ActionResult<UserDto>> SetInitialPassword(
        SetInitialPasswordRequest request, CancellationToken cancellationToken)
    {
        const string provider = "UbuntuStories";
        const string tokenName = "InitialPassword";
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || await users.HasPasswordAsync(user))
            return InvalidSetup();

        var stored = await users.GetAuthenticationTokenAsync(user, provider, tokenName);
        var parts = stored?.Split(':', 2);
        var suppliedHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.SetupToken)));
        if (parts is not { Length: 2 } || !long.TryParse(parts[1], out var expiry) ||
            expiry <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(parts[0]), Encoding.ASCII.GetBytes(suppliedHash)))
            return InvalidSetup();

        var passwordResult = await users.AddPasswordAsync(user, request.Password);
        if (!passwordResult.Succeeded) return IdentityValidationProblem(passwordResult);

        var consumeResult = await users.RemoveAuthenticationTokenAsync(user, provider, tokenName);
        if (!consumeResult.Succeeded) return IdentityValidationProblem(consumeResult);

        var isAdministrator = await users.IsInRoleAsync(user, TinoRoles.Administrator);
        await transaction.CommitAsync(cancellationToken);
        await signIn.SignInAsync(user, isPersistent: false);
        return Ok(new UserDto(user.Id, user.Email ?? "", isAdministrator));
    }

    private ActionResult InvalidSetup() => BadRequest(new ProblemDetails
    {
        Title = "This setup link is invalid, expired, or already used."
    });

    /// <summary>Create a local account and sign the browser in with an HTTP-only cookie.</summary>
    [HttpPost("register")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue("Accounts:PublicRegistrationEnabled", false))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "Public account registration is not available yet."
            });

        var email = request.Email.Trim();
        var user = new IdentityUser { UserName = email, Email = email };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return IdentityValidationProblem(result);

        await signIn.SignInAsync(user, isPersistent: true);
        return Ok(new UserDto(user.Id, email));
    }

    /// <summary>Sign in with an existing local account.</summary>
    [HttpPost("login")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Login(LoginRequest request)
    {
        var email = request.Email.Trim();
        var result = await signIn.PasswordSignInAsync(email, request.Password, isPersistent: true, lockoutOnFailure: true);
        if (!result.Succeeded) return Unauthorized(new ProblemDetails { Title = "Invalid email or password." });

        var user = await users.FindByEmailAsync(email);
        if (user is null) return Unauthorized(new ProblemDetails { Title = "Invalid email or password." });
        return Ok(new UserDto(user.Id, user.Email ?? email, await users.IsInRoleAsync(user, TinoRoles.Administrator)));
    }

    /// <summary>Sign out and clear the authentication cookie.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return NoContent();
    }

    /// <summary>Return the signed-in account, or 401 when there is no session.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Me()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id is null) return Unauthorized();
        var user = await users.FindByIdAsync(id);
        if (user is null) return Unauthorized();
        return Ok(new UserDto(user.Id, user.Email ?? "", User.IsInRole(TinoRoles.Administrator)));
    }

    private ActionResult IdentityValidationProblem(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem(ModelState);
    }
}

