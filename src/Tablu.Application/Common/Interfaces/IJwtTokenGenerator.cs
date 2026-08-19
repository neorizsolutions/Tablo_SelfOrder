using System;
using System.Collections.Generic;
using System.Security.Claims;
using Tablu.Domain.Entities;

namespace Tablu.Application.Common.Interfaces
{
    public interface IJwtTokenGenerator
    {
        (string Token, DateTime ExpiresAt) GenerateAccessToken(Employee employee, IEnumerable<string> permissions);
        string GenerateRefreshToken();
        ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    }
}
