namespace Tablu.Application.Auth.Commands.RefreshToken
{
    public record RefreshTokenRequest(string AccessToken, string RefreshToken);
}
