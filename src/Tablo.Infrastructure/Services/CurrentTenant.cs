using System;
using Microsoft.AspNetCore.Http;
using Tablo.Application.Common.Interfaces;

namespace Tablo.Infrastructure.Services
{
    public class CurrentTenant : ICurrentTenant
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentTenant(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public Guid? Id
        {
            get
            {
                var claimsPrincipal = _httpContextAccessor.HttpContext?.User;
                if (claimsPrincipal == null) return null;

                var tenantClaim = claimsPrincipal.FindFirst("restaurant_id")?.Value;
                if (Guid.TryParse(tenantClaim, out var tenantId))
                {
                    return tenantId;
                }

                return null;
            }
        }

        public bool IsTenantSet => Id.HasValue;
    }
}
