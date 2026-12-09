using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Tino.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn) : ControllerBase
{
    public sealed record RegisterRequest(
        [property: EmailAddress] string Email,
        [property: MinLength(8), MaxLength(200)] string Password);

    public sealed record LoginRequest(
        [property: EmailAddress] string Email,
        [property: Required] string Password);

    public sealed record UserDto(string Id, string Email);

    /// <summary>Create a local account and sign the browser in with an HTTP-only cookie.</summary>
    [HttpPost("register")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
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
        return Ok(new UserDto(user.Id, user.Email ?? email));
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
        return Ok(new UserDto(user.Id, user.Email ?? ""));
    }

    private ActionResult IdentityValidationProblem(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Code, error.Description);
        return ValidationProblem(ModelState);
    }
}

