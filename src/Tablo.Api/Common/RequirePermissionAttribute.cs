using System;
using Microsoft.AspNetCore.Authorization;

namespace Tablo.Api.Common
{
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
    public class RequirePermissionAttribute : AuthorizeAttribute
    {
        public string Permission { get; }

        public RequirePermissionAttribute(string permission) : base(policy: permission)
        {
            Permission = permission;
        }
    }
}
