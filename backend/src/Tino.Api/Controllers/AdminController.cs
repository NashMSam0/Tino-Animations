using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tino.Infrastructure;

namespace Tino.Api.Controllers;

public static class TinoRoles
{
    public const string Administrator = "Administrator";
}

[ApiController]
[Route("api/v1/admin")]
public sealed class AdminController(
    IConfiguration configuration,
    TinoDbContext db,
    RoleManager<IdentityRole> roles,
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn) : ControllerBase
{
    public sealed record BootstrapRequest(
        [property: EmailAddress] string Email,
        [property: MinLength(12), MaxLength(200)] string Password,
        [property: Required] string SetupToken);

    public sealed record AdminDto(string Id, string Email, string Role);

    /// <summary>Creates the first administrator using a one-time deployment secret.</summary>
    [AllowAnonymous]
    [HttpPost("bootstrap")]
    [ProducesResponseType<AdminDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdminDto>> Bootstrap(BootstrapRequest request, CancellationToken cancellationToken)
    {
        var configuredEmail = configuration["AdminBootstrap:Email"]?.Trim();
        var configuredToken = configuration["AdminBootstrap:Token"];
        if (string.IsNullOrWhiteSpace(configuredEmail) || string.IsNullOrWhiteSpace(configuredToken))
            return NotFound();

        if (!string.Equals(request.Email.Trim(), configuredEmail, StringComparison.OrdinalIgnoreCase) ||
            !TokenMatches(request.SetupToken, configuredToken))
            return Unauthorized(new ProblemDetails { Title = "The administrator setup details are invalid." });

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var role = await roles.FindByNameAsync(TinoRoles.Administrator);
        if (role is null)
        {
            var roleResult = await roles.CreateAsync(new IdentityRole(TinoRoles.Administrator));
            if (!roleResult.Succeeded) return IdentityProblem(roleResult);
        }

        if ((await users.GetUsersInRoleAsync(TinoRoles.Administrator)).Count > 0)
            return Conflict(new ProblemDetails { Title = "Administrator setup has already been completed." });

        var email = configuredEmail;
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
            var createResult = await users.CreateAsync(user, request.Password);
            if (!createResult.Succeeded) return IdentityProblem(createResult);
        }
        else if (!await users.CheckPasswordAsync(user, request.Password))
        {
            return Unauthorized(new ProblemDetails { Title = "That email already has an account. Sign in with its current password to grant administrator access." });
        }

        var addResult = await users.AddToRoleAsync(user, TinoRoles.Administrator);
        if (!addResult.Succeeded) return IdentityProblem(addResult);

        await transaction.CommitAsync(cancellationToken);
        await signIn.SignInAsync(user, isPersistent: true);
        return StatusCode(StatusCodes.Status201Created, new AdminDto(user.Id, email, TinoRoles.Administrator));
    }

    /// <summary>Returns the signed-in administrator's account and role.</summary>
    [Authorize(Roles = TinoRoles.Administrator)]
    [HttpGet("me")]
    [ProducesResponseType<AdminDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public ActionResult<AdminDto> Me()
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        if (id is null || email is null) return Unauthorized();
        return Ok(new AdminDto(id, email, TinoRoles.Administrator));
    }

    private bool TokenMatches(string supplied, string expected)
    {
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        return suppliedBytes.Length == expectedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes);
    }

    private ActionResult IdentityProblem(IdentityResult result)
    {
        var details = new ValidationProblemDetails();
        foreach (var error in result.Errors)
            details.Errors[error.Code] = [error.Description];
        return BadRequest(details);
    }
}

