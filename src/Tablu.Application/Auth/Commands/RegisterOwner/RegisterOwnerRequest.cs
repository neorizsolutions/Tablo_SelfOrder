namespace Tablu.Application.Auth.Commands.RegisterOwner
{
    public record RegisterOwnerRequest(
        string RestaurantName,
        string Username,
        string Email,
        string Password
    );
}
