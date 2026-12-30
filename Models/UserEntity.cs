namespace BlogApi.Models;

public sealed class UserEntity
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string NormalizedUsername { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Author";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed record UserDto(
    Guid Id,
    string Username,
    string Role,
    bool IsActive,
    DateTimeOffset CreatedAt);

public sealed record RegisterUserRequest(string Username, string Password);
public sealed record CreateUserRequest(string Username, string Password, string Role = "Author");
public sealed record UpdateUserRequest(string Username, string Role, bool IsActive, string? Password = null);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public static class UserMapping
{
    public static UserDto ToDto(this UserEntity user) => new(
        user.Id,
        user.Username,
        user.Role,
        user.IsActive,
        user.CreatedAt);
}
