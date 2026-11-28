using System.Collections.Concurrent;

namespace team_6_dotnet.Services.Authentication;

public sealed class InMemoryTokenRevocationStore : ITokenRevocationStore
{
    private readonly ConcurrentDictionary<string, DateTimeOffset> _revokedTokens =
        new(StringComparer.Ordinal);

    public Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_revokedTokens.TryGetValue(tokenId, out var expiresAt))
        {
            return Task.FromResult(false);
        }

        if (expiresAt > DateTimeOffset.UtcNow)
        {
            return Task.FromResult(true);
        }

        _revokedTokens.TryRemove(tokenId, out _);
        return Task.FromResult(false);
    }

    public Task RevokeAsync(
        string tokenId,
        int userId,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);
        if (userId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(userId));
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (expiresAt <= DateTimeOffset.UtcNow)
        {
            return Task.CompletedTask;
        }

        _revokedTokens[tokenId] = expiresAt;
        return Task.CompletedTask;
    }
}
