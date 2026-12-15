using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Features.Auth;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(UserManager<User> userManager) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<RegisterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegisterResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                [nameof(request.Email)] = ["Email is required."]
            }));
        }

        if (string.IsNullOrEmpty(request.Password))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                [nameof(request.Password)] = ["Password is required."]
            }));
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Email is already registered.",
                Detail = "A user with the same email already exists.",
                Status = StatusCodes.Status409Conflict
            });
        }

        var user = new User
        {
            UserName = email,
            Email = email
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail"))
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Email is already registered.",
                    Detail = "A user with the same email already exists.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            var errors = result.Errors
                .GroupBy(e => MapErrorKey(e.Code))
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

            return ValidationProblem(new ValidationProblemDetails(errors));
        }

        return StatusCode(StatusCodes.Status201Created, new RegisterResponse(user.Id, user.Email!));
    }

    private static string MapErrorKey(string code)
    {
        if (code.StartsWith("Password", StringComparison.Ordinal))
        {
            return nameof(RegisterRequest.Password);
        }

        if (code.Contains("Email", StringComparison.Ordinal) ||
            code.Contains("UserName", StringComparison.Ordinal))
        {
            return nameof(RegisterRequest.Email);
        }

        return nameof(RegisterRequest.Email);
    }
}
