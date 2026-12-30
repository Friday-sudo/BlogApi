using System.Security.Claims;
using BlogApi.Auth;
using BlogApi.Data;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IJwtTokenService _jwtTokenService;
    private readonly BlogDbContext _dbContext;
    private readonly IPasswordHasher<UserEntity> _passwordHasher;

    public AuthController(
        IJwtTokenService jwtTokenService,
        BlogDbContext dbContext,
        IPasswordHasher<UserEntity> passwordHasher)
    {
        _jwtTokenService = jwtTokenService;
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    // POST /api/auth/register
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<UserDto>> Register([FromBody] RegisterUserRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Trim().Length > 100)
            return BadRequest(new { error = "Username is required and must be 100 characters or fewer." });

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            return BadRequest(new { error = "Password must be at least 8 characters long." });

        var username = request.Username.Trim();
        var normalizedUsername = username.ToUpperInvariant();
        if (await _dbContext.Users.AnyAsync(user => user.NormalizedUsername == normalizedUsername, ct))
            return Conflict(new { error = "That username is already in use." });

        var user = new UserEntity
        {
            Id = Guid.NewGuid(),
            Username = username,
            NormalizedUsername = normalizedUsername,
            Role = "Author",
            CreatedAt = DateTimeOffset.Now
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Me), user.ToDto());
    }

    // POST /api/auth/login
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { error = "Username and Password are required." });

        var normalizedUsername = request.Username.Trim().ToUpperInvariant();
        var user = await _dbContext.Users.SingleOrDefaultAsync(
            x => x.NormalizedUsername == normalizedUsername);

        if (user is null || !user.IsActive ||
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { error = "Invalid username or password." });
        }

        var (token, expiresAt) = _jwtTokenService.GenerateToken(
            userId: user.Id.ToString(),
            username: user.Username,
            role: user.Role);

        return Ok(new LoginResponse(token, "Bearer", expiresAt));
    }

    // GET /api/auth/me
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id))
            return Unauthorized();

        var user = await _dbContext.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null || !user.IsActive)
            return Unauthorized();

        return Ok(user.ToDto());
    }

    // POST /api/auth/change-password
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id))
            return Unauthorized();

        var user = await _dbContext.Users.SingleOrDefaultAsync(x => x.Id == id && x.IsActive, ct);
        if (user is null)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
            _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            return BadRequest(new { error = "Current password is incorrect." });

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
            return BadRequest(new { error = "New password must be at least 8 characters long." });

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword);
        await _dbContext.SaveChangesAsync(ct);
        return NoContent();
    }
}

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAt);
