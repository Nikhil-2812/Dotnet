namespace team_6_dotnet.Services.Authentication;

public interface IJwtTokenService
{
    string CreateToken(AuthenticatedUserInfo user, IReadOnlyList<string> roleNames);
}
