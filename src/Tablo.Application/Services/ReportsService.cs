using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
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
            
            var startUtc = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
            var endUtc   = DateTime.SpecifyKind(endDate.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

            var orders = await _context.Orders
                .Where(o => o.RestaurantId == tenantId && o.CreatedUtc >= startUtc && o.CreatedUtc <= endUtc && o.Status != OrderStatus.PendingPayment && o.Status != OrderStatus.PaymentFailed)
                .Select(o => new 
                {
                    o.Status,
                    o.PaymentStatus,
                    o.Channel,
                    o.Total,
                    o.CreatedUtc,
                    Items = o.Items.Select(i => new 
                    {
                        i.Quantity,
                        i.ItemName,
                        i.LineTotal,
                        CategoryName = i.MenuItem != null && i.MenuItem.Category != null ? i.MenuItem.Category.Name : null
                    }).ToList()
                })
                .ToListAsync(cancellationToken);

            var totalOrders = orders.Count;
            var completedOrders = orders.Count(o => o.Status == OrderStatus.Paid);
            var pendingOrders = orders.Count(o => o.Status == OrderStatus.PendingPayment);
            var cancelledOrders = orders.Count(o => o.Status == OrderStatus.Cancelled);
            
            var validOrders = orders.Where(o => o.PaymentStatus == PaymentStatus.Paid && o.Status != OrderStatus.Cancelled).ToList();
            
            var totalRevenue = validOrders.Sum(o => o.Total);
            var averageOrderValue = validOrders.Count > 0 ? totalRevenue / validOrders.Count : 0;

            // Order counts derive strictly from order channel
            var counterOrdersCount = validOrders.Count(o => o.Channel == Tablo.Domain.Enums.OrderChannel.Counter);
            var onlineOrdersCount = validOrders.Count(o => o.Channel != Tablo.Domain.Enums.OrderChannel.Counter);
            
            var allValidItems = validOrders.SelectMany(o => o.Items).ToList();
            var totalItemsSold = allValidItems.Sum(i => i.Quantity);

            // Popular Items
            var popularItems = allValidItems
                .GroupBy(i => i.ItemName)
                .Select(g => new PopularItemDto(
                    ItemName: g.Key,
                    Quantity: g.Sum(x => x.Quantity),
                    TotalSales: g.Sum(x => x.LineTotal)
                ))
                .OrderByDescending(i => i.Quantity)
                .Take(10)
                .ToList();

            // Category Sales
            var categorySales = allValidItems
                .Where(i => i.CategoryName != null)
                .GroupBy(i => i.CategoryName!)
                .Select(g => new CategorySalesDto(
                    CategoryName: g.Key,
                    QuantitySold: g.Sum(x => x.Quantity),
                    Revenue: g.Sum(x => x.LineTotal),
                    PercentageOfSales: totalRevenue > 0 ? (g.Sum(x => x.LineTotal) / totalRevenue) * 100 : 0
                ))
                .OrderByDescending(c => c.Revenue)
                .ToList();

            // Order Status Distribution
            var statusDistribution = orders
                .GroupBy(o => o.Status.ToString())
                .Select(g => new OrderStatusDistributionDto(
                    Status: g.Key,
                    Count: g.Count()
                ))
                .ToList();

            // Hourly Activity
            var hourlyActivity = orders
                .GroupBy(o => o.CreatedUtc.Hour)
                .Select(g => new HourlyActivityDto(
                    HourOfDay: g.Key,
                    OrdersCount: g.Count()
                ))
                .OrderBy(h => h.HourOfDay)
                .ToList();

            // Payment Summary: group by recorded successful payment gateway/method
            var paymentSummary = await _context.Payments
                .Where(p => p.RestaurantId == tenantId 
                    && p.CreatedUtc >= startUtc 
                    && p.CreatedUtc <= endUtc 
                    && p.Status == PaymentStatus.Paid
                    && (p.Order == null || (p.Order.Status != OrderStatus.Cancelled && p.Order.PaymentStatus != PaymentStatus.Refunded)))
                .GroupBy(p => string.IsNullOrWhiteSpace(p.Gateway) ? "Razorpay" : p.Gateway.Trim())
                .Select(g => new PaymentSummaryDto(
                    g.Key,
                    g.Sum(x => x.Amount),
                    g.Count()
                ))
                .ToListAsync(cancellationToken);

            // Cash vs Online revenue derives strictly from recorded successful payment method
            decimal cashRevenue;
            decimal onlineRevenue;
            if (paymentSummary.Any())
            {
                cashRevenue = paymentSummary
                    .Where(p => string.Equals(p.Gateway, "Cash", StringComparison.OrdinalIgnoreCase))
                    .Sum(p => p.TotalAmount);
                onlineRevenue = paymentSummary
                    .Where(p => !string.Equals(p.Gateway, "Cash", StringComparison.OrdinalIgnoreCase))
                    .Sum(p => p.TotalAmount);
            }
            else
            {
                // Fallback for mock environments / legacy records without Payment entities
                cashRevenue = validOrders.Where(o => o.Channel == Tablo.Domain.Enums.OrderChannel.Counter).Sum(o => o.Total);
                onlineRevenue = validOrders.Where(o => o.Channel != Tablo.Domain.Enums.OrderChannel.Counter).Sum(o => o.Total);
            }

            // Daily Sales
            var dailySales = validOrders
                .GroupBy(o => o.CreatedUtc.Date)
                .Select(g => new DailySaleDto(
                    Date: g.Key,
                    Sales: g.Sum(x => x.Total),
                    OrdersCount: g.Count()
                ))
                .OrderBy(s => s.Date)
                .ToList();

            // Inventory Analytics
            var menuItems = await _context.MenuItems
                .Where(m => m.RestaurantId == tenantId && m.IsActive)
                .ToListAsync(cancellationToken);

            var stockTrackedItems = menuItems.Where(m => m.StockTrackingEnabled).ToList();
            
            var inventorySummary = new InventorySummaryDto(
                TotalStockTrackedItems: stockTrackedItems.Count,
                AvailableItems: stockTrackedItems.Count(m => (m.StockQuantity ?? 0) > 0),
                LowStockItems: stockTrackedItems.Count(m => (m.StockQuantity ?? 0) > 0 && (m.StockQuantity ?? 0) <= (m.LowStockThreshold ?? 5)),
                OutOfStockItems: stockTrackedItems.Count(m => (m.StockQuantity ?? 0) <= 0)
            );

            var inventoryAlerts = stockTrackedItems
                .Where(m => (m.StockQuantity ?? 0) <= (m.LowStockThreshold ?? 5))
                .Select(m => new InventoryAlertDto(
                    ItemName: m.Name,
                    CurrentAvailableStock: m.StockQuantity ?? 0,
                    LowStockThreshold: m.LowStockThreshold ?? 5,
                    Status: (m.StockQuantity ?? 0) <= 0 ? "Out of Stock" : "Low Stock"
                ))
                .OrderBy(a => a.CurrentAvailableStock)
                .ToList();

            return new ReportsSummaryResponse(
                TotalRevenue: totalRevenue,
                TotalOrders: totalOrders,
                CompletedOrders: completedOrders,
                PendingOrders: pendingOrders,
                PopularItems: popularItems,
                PaymentSummary: paymentSummary,
                DailySales: dailySales,
                AverageOrderValue: averageOrderValue,
                CancelledOrders: cancelledOrders,
                TotalItemsSold: totalItemsSold,
                CategorySales: categorySales,
                OrderStatusDistribution: statusDistribution,
                InventorySummary: inventorySummary,
                InventoryAlerts: inventoryAlerts,
                HourlyActivity: hourlyActivity,
                CashRevenue: cashRevenue,
                OnlineRevenue: onlineRevenue,
                CounterOrdersCount: counterOrdersCount,
                OnlineOrdersCount: onlineOrdersCount
            );
        }
        public async Task<byte[]> ExportReportsExcelAsync(DateTime startDate, DateTime endDate, CancellationToken cancellationToken = default)
        {
            var tenantId = GetRequiredTenantId();
            
            var startUtc = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
            var endUtc   = DateTime.SpecifyKind(endDate.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);

            var orders = await _context.Orders
                .Where(o => o.RestaurantId == tenantId && o.CreatedUtc >= startUtc && o.CreatedUtc <= endUtc && o.Status != OrderStatus.PendingPayment && o.Status != OrderStatus.PaymentFailed)
                .OrderBy(o => o.CreatedUtc)
                .Select(o => new
                {
                    o.CreatedUtc,
                    o.OrderNumber,
                    o.Subtotal,
                    o.Tax,
                    o.Total,
                    o.PaymentStatus,
                    o.Channel,
                    o.Status,
                    Items = o.Items.Select(i => new { i.Quantity, i.ItemName }).ToList()
                })
                .ToListAsync(cancellationToken);

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Orders Report");

            // Add headers
            worksheet.Cell(1, 1).Value = "Order date (UTC)";
            worksheet.Cell(1, 2).Value = "Order Number";
            worksheet.Cell(1, 3).Value = "Items";
            worksheet.Cell(1, 4).Value = "Subtotal";
            worksheet.Cell(1, 5).Value = "Tax";
            worksheet.Cell(1, 6).Value = "Total";
            worksheet.Cell(1, 7).Value = "Payment Status";
            worksheet.Cell(1, 8).Value = "Collection Status";
            worksheet.Cell(1, 9).Value = "Channel";

            // Format headers
            var headerRow = worksheet.Row(1);
            headerRow.Style.Font.Bold = true;
            headerRow.Style.Fill.BackgroundColor = XLColor.LightGray;

            int row = 2;
            foreach (var order in orders)
            {
                var itemsDesc = string.Join(", ", order.Items.Select(i => $"{i.Quantity}x {i.ItemName}"));
                
                worksheet.Cell(row, 1).Value = order.CreatedUtc.ToString("yyyy-MM-dd HH:mm:ss");
                worksheet.Cell(row, 2).Value = order.OrderNumber ?? "N/A";
                worksheet.Cell(row, 3).Value = itemsDesc;
                worksheet.Cell(row, 4).Value = order.Subtotal;
                worksheet.Cell(row, 4).Style.NumberFormat.Format = "₹#,##0.00";
                worksheet.Cell(row, 5).Value = order.Tax;
                worksheet.Cell(row, 5).Style.NumberFormat.Format = "₹#,##0.00";
                worksheet.Cell(row, 6).Value = order.Total;
                worksheet.Cell(row, 6).Style.NumberFormat.Format = "₹#,##0.00";
                worksheet.Cell(row, 7).Value = order.PaymentStatus.ToString();
                worksheet.Cell(row, 8).Value = order.Status.ToString();
                worksheet.Cell(row, 9).Value = order.Channel.ToString();
                row++;
            }

            worksheet.Columns().AdjustToContents();

            using var stream = new System.IO.MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }
    }
}
