using System;
using System.Collections.Generic;

namespace Tablo.Application.Common.Interfaces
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
