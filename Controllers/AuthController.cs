using System.Security.Claims;
using BlogApi.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IConfiguration _configuration;

    public AuthController(IJwtTokenService jwtTokenService, IConfiguration configuration)
    {
        _jwtTokenService = jwtTokenService;
        _configuration = configuration;
    }

    // POST /api/auth/login
    [AllowAnonymous]
    [HttpPost("login")]
    public ActionResult<LoginResponse> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { error = "Username and Password are required." });

        // Placeholder check against configured dev/demo credentials.
        // Replace with a database user store or ASP.NET Core Identity in production.
        var expectedUser = _configuration["Auth:DemoUsername"];
        var expectedPass = _configuration["Auth:DemoPassword"];
        var role = _configuration["Auth:DemoRole"] ?? "Author";

        if (string.IsNullOrEmpty(expectedUser) || string.IsNullOrEmpty(expectedPass) ||
            !string.Equals(request.Username, expectedUser, StringComparison.OrdinalIgnoreCase) ||
            request.Password != expectedPass)
        {
            return Unauthorized(new { error = "Invalid username or password." });
        }

        var (token, expiresAtUtc) = _jwtTokenService.GenerateToken(
            userId: expectedUser.ToLowerInvariant(),
            username: expectedUser,
            role: role);

        return Ok(new LoginResponse(token, "Bearer", expiresAtUtc));
    }

    // GET /api/auth/me
    [Authorize]
    [HttpGet("me")]
    public ActionResult<object> Me()
    {
        return Ok(new
        {
            userId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            username = User.FindFirstValue(ClaimTypes.Name),
            role = User.FindFirstValue(ClaimTypes.Role)
        });
    }
}

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAtUtc);
