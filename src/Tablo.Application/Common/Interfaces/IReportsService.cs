using System;
using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Reports;

namespace Tablo.Application.Common.Interfaces
{
    public interface IReportsService
    {
        Task<ReportsSummaryResponse> GetReportsSummaryAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
        Task<byte[]> ExportReportsExcelAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default);
    }
}
