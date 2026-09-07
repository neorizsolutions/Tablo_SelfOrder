using System;
using System.Collections.Generic;

namespace Tablo.Application.Auth.Commands.Login
{
    public record LoginResponse(
        string AccessToken,
        string RefreshToken,
        DateTime ExpiresAt,
        UserDto User,
        TenantDto? Tenant,
        IReadOnlyList<string> Permissions
    );

    public record UserDto(Guid Id, string Username, string Email, string Role);
    public record TenantDto(Guid Id, string Name);
}
