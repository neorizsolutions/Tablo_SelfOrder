using System;
using System.Threading;
using System.Threading.Tasks;

namespace Tablo.Application.Common.Interfaces
{
    public interface IReceiptService
    {
        Task<byte[]> GenerateReceiptPdfAsync(Guid orderId, CancellationToken cancellationToken = default);
    }
}
