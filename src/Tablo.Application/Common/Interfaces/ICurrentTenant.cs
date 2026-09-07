using System;

namespace Tablo.Application.Common.Interfaces
{
    public interface ICurrentTenant
    {
        Guid? Id { get; }
        bool IsTenantSet { get; }
    }
}
