using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Services.Authentication;

namespace team_6_dotnet.Data;

public sealed class SqlTokenRevocationStore : ITokenRevocationStore
{
    private readonly ApplicationDbContext _dbContext;

    public SqlTokenRevocationStore(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<bool> IsRevokedAsync(
        string tokenId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenId);
        var revokedToken = await _dbContext.RevokedTokens
            .FirstOrDefaultAsync(token => token.Jti == tokenId, cancellationToken)
            .ConfigureAwait(false);
        if (revokedToken is null)
        {
            return false;
        }

        if (revokedToken.ExpiresAt > DateTime.UtcNow)
        {
            return true;
        }

        _dbContext.RevokedTokens.Remove(revokedToken);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return false;
    }

    public async Task RevokeAsync(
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

        if (expiresAt <= DateTimeOffset.UtcNow)
        {
            return;
        }

        var alreadyRevoked = await _dbContext.RevokedTokens
            .AnyAsync(token => token.Jti == tokenId, cancellationToken)
            .ConfigureAwait(false);
        if (alreadyRevoked)
        {
            return;
        }

        _dbContext.RevokedTokens.Add(new RevokedToken
        {
            Jti = tokenId,
            UserId = userId,
            RevokedAt = DateTime.UtcNow,
            ExpiresAt = expiresAt.UtcDateTime
        });
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
