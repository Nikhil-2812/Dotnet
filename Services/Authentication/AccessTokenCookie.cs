using Microsoft.AspNetCore.Http;

namespace team_6_dotnet.Services.Authentication;

/// <summary>
/// HttpOnly JWT cookie used by MVC. The token is never exposed to JavaScript.
/// </summary>
public static class AccessTokenCookie
{
    public const string Name = "access_token";

    public static CookieOptions Create(TimeSpan lifetime)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true,
            MaxAge = lifetime
        };
    }

    public static CookieOptions CreatePersistent(TimeSpan lifetime)
    {
        var options = Create(lifetime);
        options.Expires = DateTimeOffset.UtcNow.Add(lifetime);
        return options;
    }

    public static CookieOptions CreateDeletion()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        };
    }
}
