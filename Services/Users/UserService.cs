using System.Net.Mail;
using team_6_dotnet.Models.Users;
using team_6_dotnet.Services.Authentication;

namespace team_6_dotnet.Services.Users;

public sealed class UserService : IUserService
{
    private readonly IUserPersistence _persistence;

    public UserService(IUserPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<IReadOnlyList<UserSummary>> SearchAsync(
        string? query,
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var users = await _persistence.GetUsersAsync(cancellationToken).ConfigureAwait(false);
        var normalizedQuery = query?.Trim();

        return users
            .Where(user => activeOnly is null || user.IsActive == activeOnly.Value)
            .Where(user => string.IsNullOrWhiteSpace(normalizedQuery)
                || user.Username.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase)
                || user.Email.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            .OrderBy(user => user.Username)
            .Select(ToSummary)
            .ToList();
    }

    public async Task<UserDetails?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _persistence.GetUserByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        return user is null ? null : new UserDetails
        {
            Id = user.Id,
            Username = user.Username,
            FullName = user.FullName,
            Email = user.Email,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }

    public async Task<bool> UsernameExistsAsync(
        string username,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = NormalizeUsername(username);
        return await _persistence.GetUserByUsernameAsync(normalizedUsername, cancellationToken).ConfigureAwait(false)
            is not null;
    }

    public async Task<bool> EmailExistsAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = NormalizeEmail(email);
        return await _persistence.GetUserByEmailAsync(normalizedEmail, cancellationToken).ConfigureAwait(false)
            is not null;
    }

    public async Task<int> CreateAsync(UserWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var username = NormalizeUsername(data.Username);
        var email = NormalizeEmail(data.Email);
        var password = RequirePassword(data.Password);
        await EnsureUniqueAsync(username, email, null, cancellationToken).ConfigureAwait(false);

        var now = DateTime.UtcNow;
        var user = new User
        {
            Username = username,
            FullName = NormalizeFullName(data.FullName),
            Email = email,
            PasswordHash = PasswordHashing.Hash(password),
            IsActive = data.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        };

        return await _persistence.AddUserAsync(user, cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateAsync(int userId, UserWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var user = await RequireUserAsync(userId, cancellationToken).ConfigureAwait(false);
        var username = NormalizeUsername(data.Username);
        var email = NormalizeEmail(data.Email);
        await EnsureUniqueAsync(username, email, userId, cancellationToken).ConfigureAwait(false);

        user.Username = username;
        user.FullName = NormalizeFullName(data.FullName);
        user.Email = email;
        user.IsActive = data.IsActive;
        if (!string.IsNullOrWhiteSpace(data.Password))
        {
            user.PasswordHash = PasswordHashing.Hash(RequirePassword(data.Password));
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _persistence.UpdateUserAsync(user, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int userId, CancellationToken cancellationToken = default)
    {
        _ = await RequireUserAsync(userId, cancellationToken).ConfigureAwait(false);
        await _persistence.DeleteUserAsync(userId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<bool> ChangePasswordAsync(
        int userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currentPassword);
        var validatedNewPassword = RequirePassword(newPassword);
        var user = await RequireUserAsync(userId, cancellationToken).ConfigureAwait(false);
        if (!user.IsActive || !PasswordHashing.Verify(currentPassword, user.PasswordHash))
        {
            return false;
        }

        user.PasswordHash = PasswordHashing.Hash(validatedNewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _persistence.UpdateUserAsync(user, cancellationToken).ConfigureAwait(false);
        return true;
    }

    public Task ActivateAsync(int userId, CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(userId, true, cancellationToken);
    }

    public Task DeactivateAsync(int userId, CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(userId, false, cancellationToken);
    }

    private async Task SetActiveAsync(int userId, bool isActive, CancellationToken cancellationToken)
    {
        var user = await RequireUserAsync(userId, cancellationToken).ConfigureAwait(false);
        user.IsActive = isActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _persistence.UpdateUserAsync(user, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureUniqueAsync(
        string username,
        string email,
        int? exceptUserId,
        CancellationToken cancellationToken)
    {
        var existingUsername = await _persistence.GetUserByUsernameAsync(username, cancellationToken).ConfigureAwait(false);
        if (existingUsername is not null && existingUsername.Id != exceptUserId)
        {
            throw new InvalidOperationException($"Username '{username}' is already in use.");
        }

        var existingEmail = await _persistence.GetUserByEmailAsync(email, cancellationToken).ConfigureAwait(false);
        if (existingEmail is not null && existingEmail.Id != exceptUserId)
        {
            throw new InvalidOperationException($"Email '{email}' is already in use.");
        }
    }

    private async Task<User> RequireUserAsync(int userId, CancellationToken cancellationToken)
    {
        return await _persistence.GetUserByIdAsync(userId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"User {userId} was not found.");
    }

    private static UserSummary ToSummary(User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        FullName = user.FullName,
        Email = user.Email,
        IsActive = user.IsActive
    };

    private static string NormalizeFullName(string? fullName)
    {
        return fullName?.Trim() ?? string.Empty;
    }

    private static string NormalizeUsername(string? username)
    {
        var value = username?.Trim() ?? string.Empty;
        return value.Length == 0
            ? throw new ArgumentException("Username is required.", nameof(username))
            : value;
    }

    private static string NormalizeEmail(string? email)
    {
        var value = email?.Trim() ?? string.Empty;
        if (value.Length == 0)
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        try
        {
            _ = new MailAddress(value);
        }
        catch (FormatException)
        {
            throw new ArgumentException("Enter a valid email address.", nameof(email));
        }

        return value;
    }

    private static string RequirePassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            throw new ArgumentException("Password must be at least 8 characters.", nameof(password));
        }

        return password;
    }
}