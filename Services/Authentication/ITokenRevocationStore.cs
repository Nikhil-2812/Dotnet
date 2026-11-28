namespace team_6_dotnet.Services.Authentication;

public interface ITokenRevocationStore
{
    Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken = default);

    Task RevokeAsync(
        string tokenId,
        int userId,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);
}
