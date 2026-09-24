namespace team_6_dotnet.Services.Authentication;

/// <summary>
/// JWT settings bound from the Jwt configuration section.
/// Production key must come from User Secrets or environment variables, not source control.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 30;
}
