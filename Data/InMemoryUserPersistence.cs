using team_6_dotnet.Models.Users;
using team_6_dotnet.Services.Authentication;
using team_6_dotnet.Services.Users;

namespace team_6_dotnet.Data;

/// <summary>
/// Development adapter for the Users module. Replace with the shared database adapter later.
/// </summary>
public sealed class InMemoryUserPersistence : IUserPersistence
{
    private readonly object _gate = new();
    private readonly List<User> _users = new();
    private int _nextUserId = 1;

    public InMemoryUserPersistence()
    {
        var now = DateTime.UtcNow;
        AddSeed(new User
        {
            Username = "admin",
            FullName = "System Administrator",
            Email = "admin@example.com",
            PasswordHash = PasswordHashing.Hash("ChangeMe123!"),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        AddSeed(new User
        {
            Username = "inventory.user",
            FullName = "Inventory User",
            Email = "inventory.user@example.com",
            PasswordHash = PasswordHashing.Hash("ChangeMe123!"),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
    }

    public Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<User>>(_users.ToList());
        }
    }

    public Task<User?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_users.FirstOrDefault(user => user.Id == userId));
        }
    }

    public Task<User?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_users.FirstOrDefault(user =>
                string.Equals(user.Username, username, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_users.FirstOrDefault(user =>
                string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public Task<int> AddUserAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            user.Id = _nextUserId++;
            _users.Add(user);
            return Task.FromResult(user.Id);
        }
    }

    public Task UpdateUserAsync(User user, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _users.FindIndex(item => item.Id == user.Id);
            if (index >= 0)
            {
                _users[index] = user;
            }

            return Task.CompletedTask;
        }
    }

    public Task DeleteUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _users.RemoveAll(user => user.Id == userId);
        }

        return Task.CompletedTask;
    }

    private void AddSeed(User user)
    {
        user.Id = _nextUserId++;
        _users.Add(user);
    }
}