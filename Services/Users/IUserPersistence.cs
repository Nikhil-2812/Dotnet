using team_6_dotnet.Models.Users;

namespace team_6_dotnet.Services.Users;

public interface IUserPersistence
{
    Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken cancellationToken = default);

    Task<User?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default);

    Task<User?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default);

    Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<int> AddUserAsync(User user, CancellationToken cancellationToken = default);

    Task UpdateUserAsync(User user, CancellationToken cancellationToken = default);

    Task DeleteUserAsync(int userId, CancellationToken cancellationToken = default);
}