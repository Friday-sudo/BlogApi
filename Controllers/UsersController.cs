using BlogApi.Data;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public sealed class UsersController : ControllerBase
{
    private readonly BlogDbContext _db;
    private readonly IPasswordHasher<UserEntity> _passwordHasher;

    public UsersController(BlogDbContext db, IPasswordHasher<UserEntity> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    // GET /api/users
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAll(CancellationToken ct)
    {
        var users = await _db.Users.AsNoTracking()
            .OrderBy(user => user.Username)
            .ToListAsync(ct);
        return Ok(users.Select(user => user.ToDto()));
    }

    // GET /api/users/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserDto>> GetById(Guid id, CancellationToken ct)
    {
        var user = await _db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return user is null ? NotFound(new { error = $"User '{id}' not found." }) : Ok(user.ToDto());
    }

    // POST /api/users
    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        if (!IsValidUsername(request.Username, out var username, out var error))
            return BadRequest(new { error });
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            return BadRequest(new { error = "Password must be at least 8 characters long." });
        if (!IsValidRole(request.Role))
            return BadRequest(new { error = "Role must be either Author or Admin." });

        var normalizedUsername = username.ToUpperInvariant();
        if (await _db.Users.AnyAsync(user => user.NormalizedUsername == normalizedUsername, ct))
            return Conflict(new { error = "That username is already in use." });

        var user = new UserEntity
        {
            Id = Guid.NewGuid(),
            Username = username,
            NormalizedUsername = normalizedUsername,
            Role = string.Equals(request.Role, "Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "Author",
            CreatedAt = DateTimeOffset.Now
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, user.ToDto());
    }

    // PUT /api/users/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserDto>> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var user = await _db.Users.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null)
            return NotFound(new { error = $"User '{id}' not found." });
        if (!IsValidUsername(request.Username, out var username, out var error))
            return BadRequest(new { error });
        if (!IsValidRole(request.Role))
            return BadRequest(new { error = "Role must be either Author or Admin." });
        if (request.Password is not null && (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8))
            return BadRequest(new { error = "Password must be at least 8 characters long." });

        var normalizedUsername = username.ToUpperInvariant();
        if (await _db.Users.AnyAsync(x => x.Id != id && x.NormalizedUsername == normalizedUsername, ct))
            return Conflict(new { error = "That username is already in use." });

        user.Username = username;
        user.NormalizedUsername = normalizedUsername;
        user.Role = string.Equals(request.Role, "Admin", StringComparison.OrdinalIgnoreCase) ? "Admin" : "Author";
        user.IsActive = request.IsActive;
        if (request.Password is not null)
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);

        await _db.SaveChangesAsync(ct);
        return Ok(user.ToDto());
    }

    // DELETE /api/users/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var user = await _db.Users.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null)
            return NotFound(new { error = $"User '{id}' not found." });

        _db.Users.Remove(user);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static bool IsValidUsername(string? value, out string username, out string error)
    {
        username = value?.Trim() ?? string.Empty;
        error = "Username is required and must be 100 characters or fewer.";
        return username.Length is > 0 and <= 100;
    }

    private static bool IsValidRole(string? role)
        => string.Equals(role, "Author", StringComparison.OrdinalIgnoreCase) ||
           string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
}
