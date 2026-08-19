using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tablu.Application.Tables;

namespace Tablu.Application.Common.Interfaces
{
    public interface ITableService
    {
        Task<TableResponse> CreateTableAsync(CreateTableRequest request, CancellationToken cancellationToken = default);
        Task<IEnumerable<TableResponse>> GetTablesAsync(CancellationToken cancellationToken = default);
        Task<TableResponse> GetTableByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<TableResponse> UpdateTableAsync(Guid id, UpdateTableRequest request, CancellationToken cancellationToken = default);
        Task<TableResponse> ActivateTableAsync(Guid id, CancellationToken cancellationToken = default);
        Task<TableResponse> DeactivateTableAsync(Guid id, CancellationToken cancellationToken = default);
        Task DeleteTableAsync(Guid id, CancellationToken cancellationToken = default);
        Task<TableResponse> RegenerateQrTokenAsync(Guid id, CancellationToken cancellationToken = default);
        Task<QrResolutionResponse> ResolveQrTokenAsync(string qrToken, CancellationToken cancellationToken = default);
    }
}
