using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Common.Models;

namespace Tablo.Application.PlatformAdmin
{
    public interface IExceptionLogService
    {
        Task<PagedResponse<ExceptionLogResponse>> GetExceptionLogsAsync(GetExceptionLogsQuery query, CancellationToken cancellationToken = default);
    }
}
