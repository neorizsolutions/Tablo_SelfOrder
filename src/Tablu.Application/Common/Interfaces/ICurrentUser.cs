using System;
using System.Collections.Generic;

namespace Tablu.Application.Common.Interfaces
{
    public interface ICurrentUser
    {
        Guid? Id { get; }
        string? Username { get; }
        string? Email { get; }
        string? Role { get; }
        IReadOnlyList<string> Permissions { get; }
        bool IsAuthenticated { get; }
    }
}
