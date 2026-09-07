using System;
using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Tables;

namespace Tablo.Application.Common.Interfaces
{
    public interface ITableService
    {
        Task<QrResolutionResponse> ResolveQrTokenAsync(string qrToken, CancellationToken cancellationToken = default);
    }
}
