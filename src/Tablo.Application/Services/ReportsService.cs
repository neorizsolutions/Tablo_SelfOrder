using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Reports;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.Services
{
    public class ReportsService : IReportsService
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentTenant _currentTenant;

        public ReportsService(IApplicationDbContext context, ICurrentTenant currentTenant)
        {
            _context = context;
            _currentTenant = currentTenant;
        }

        private Guid GetRequiredTenantId()
        {
            if (!_currentTenant.Id.HasValue)
            {
                throw new DomainException("Tenant context is required.");
            }
            return _currentTenant.Id.Value;
        }

        public async Task<ReportsSummaryResponse> GetReportsSummaryAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            
            // Npgsql 8 requires DateTimeKind.Utc for 'timestamp with time zone' columns.
            // DateTime.Today / .Date produces Kind=Unspecified which Npgsql rejects → HTTP 500.
            // We normalise to full-day UTC bounds here regardless of how the value arrived.
            var startUtc = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
            var endUtc   = DateTime.SpecifyKind(endDate.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

            // Fetch filtered orders for this restaurant in memory for efficient group mappings
            var orders = await _context.Orders
                .Include(o => o.Items)
                .Where(o => o.RestaurantId == tenantId && o.CreatedUtc >= startUtc && o.CreatedUtc <= endUtc)
                .ToListAsync(cancellationToken);

            var totalOrders = orders.Count;
            var completedOrders = orders.Count(o => o.Status == OrderStatus.Paid);
            var pendingOrders = orders.Count(o => o.Status == OrderStatus.PendingPayment);
            
            var totalRevenue = orders
                .Where(o => o.PaymentStatus == PaymentStatus.Paid && o.Status != OrderStatus.Cancelled)
                .Sum(o => o.Total);

            // Popular Items
            var popularItems = orders
                .Where(o => o.PaymentStatus == PaymentStatus.Paid && o.Status != OrderStatus.Cancelled)
                .SelectMany(o => o.Items)
                .GroupBy(i => i.ItemName)
                .Select(g => new PopularItemDto(
                    ItemName: g.Key,
                    Quantity: g.Sum(x => x.Quantity),
                    TotalSales: g.Sum(x => x.LineTotal)
                ))
                .OrderByDescending(i => i.Quantity)
                .Take(10)
                .ToList();

            // Payment Summary
            var payments = await _context.Payments
                .Where(p => p.RestaurantId == tenantId && p.CreatedUtc >= startUtc && p.CreatedUtc <= endUtc && p.Status == PaymentStatus.Paid)
                .ToListAsync(cancellationToken);

            var paymentSummary = payments
                .GroupBy(p => !string.IsNullOrWhiteSpace(p.Gateway) ? p.Gateway : "Stripe")
                .Select(g => new PaymentSummaryDto(
                    Gateway: g.Key,
                    TotalAmount: g.Sum(x => x.Amount),
                    Count: g.Count()
                ))
                .ToList();

            // Daily Sales
            var dailySales = orders
                .Where(o => o.PaymentStatus == PaymentStatus.Paid && o.Status != OrderStatus.Cancelled)
                .GroupBy(o => o.CreatedUtc.Date)
                .Select(g => new DailySaleDto(
                    Date: g.Key,
                    Sales: g.Sum(x => x.Total),
                    OrdersCount: g.Count()
                ))
                .OrderBy(s => s.Date)
                .ToList();

            return new ReportsSummaryResponse(
                TotalRevenue: totalRevenue,
                TotalOrders: totalOrders,
                CompletedOrders: completedOrders,
                PendingOrders: pendingOrders,
                PopularItems: popularItems,
                PaymentSummary: paymentSummary,
                DailySales: dailySales
            );
        }
    }
}
