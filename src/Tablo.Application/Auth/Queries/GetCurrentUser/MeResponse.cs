using System;
using System.Collections.Generic;

namespace Tablo.Application.Auth.Queries.GetCurrentUser
{
    /// <summary>
    /// Safe response for the authenticated current-user endpoint.
    /// Never contains PasswordHash, refresh token data, or any secret.
    /// </summary>
    public record MeResponse(
        Guid UserId,
        string Name,
        string Email,
        Guid? RestaurantId,
        string? RestaurantName,
        string Role,
        IReadOnlyList<string> Permissions,
        IReadOnlyList<string> EnabledModules
    );
}
