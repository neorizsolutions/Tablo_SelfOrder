using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Tablo.Application.Common.Interfaces;

namespace Tablo.Infrastructure.Services
{
    public class ReservationCleanupService : BackgroundService
    {
        private readonly ILogger<ReservationCleanupService> _logger;
        private readonly IServiceProvider _serviceProvider;

        public ReservationCleanupService(
            ILogger<ReservationCleanupService> logger,
            IServiceProvider serviceProvider)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("ReservationCleanupService is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CleanupExpiredReservationsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred executing ReservationCleanupService.");
                }

                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }

            _logger.LogInformation("ReservationCleanupService is stopping.");
        }

        private async Task CleanupExpiredReservationsAsync(CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

            var expiredReservations = await dbContext.StockReservations
                .Where(r => r.ExpiresAtUtc <= DateTime.UtcNow.AddHours(-24))
                .ToListAsync(cancellationToken);

            if (expiredReservations.Any())
            {
                dbContext.StockReservations.RemoveRange(expiredReservations);
                await dbContext.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Cleaned up {Count} expired stock reservations.", expiredReservations.Count);
            }
        }
    }
}
