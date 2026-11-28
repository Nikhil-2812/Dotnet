namespace team_6_dotnet.Services.Users;

public interface IUserService
{
    Task<IReadOnlyList<UserSummary>> SearchAsync(
        string? query,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<UserDetails?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<bool> UsernameExistsAsync(string username, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<int> CreateAsync(UserWriteData data, CancellationToken cancellationToken = default);

    Task UpdateAsync(int userId, UserWriteData data, CancellationToken cancellationToken = default);

    Task DeleteAsync(int userId, CancellationToken cancellationToken = default);

    Task<bool> ChangePasswordAsync(
        int userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task ActivateAsync(int userId, CancellationToken cancellationToken = default);

    Task DeactivateAsync(int userId, CancellationToken cancellationToken = default);
}

public class UserSummary
{
    public int Id { get; init; }

    public string Username { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public bool IsActive { get; init; }
}

public sealed class UserDetails : UserSummary
{
    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}

public sealed class UserWriteData
{
    public string Username { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string? Password { get; init; }

    public bool IsActive { get; init; } = true;
}