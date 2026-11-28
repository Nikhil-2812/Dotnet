namespace team_6_dotnet.Data;

public sealed class RevokedToken
{
    public int Id { get; set; }

    public string Jti { get; set; } = string.Empty;

    public int UserId { get; set; }

    public DateTime RevokedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}
