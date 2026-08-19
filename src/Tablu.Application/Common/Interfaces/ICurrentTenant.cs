using System;

namespace Tablu.Application.Common.Interfaces
{
    public interface ICurrentTenant
    {
        Guid? Id { get; }
        bool IsTenantSet { get; }
    }
}
