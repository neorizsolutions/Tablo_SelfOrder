using System;
using System.Collections.Generic;
using System.Security.Claims;
using Tablo.Domain.Entities;

namespace Tablo.Application.Common.Interfaces
{
    public interface IJwtTokenGenerator
    {
        (string Token, DateTime ExpiresAt) GenerateAccessToken(Employee employee, IEnumerable<string> permissions);
        string GenerateRefreshToken();
        ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    }
}
