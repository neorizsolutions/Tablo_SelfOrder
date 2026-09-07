using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Tablo.Application.Common.Interfaces;
using Tablo.Domain.Exceptions;

namespace Tablo.Infrastructure.Services
{
    public class PdfReceiptService : IReceiptService
    {
        private readonly IApplicationDbContext _context;

        public PdfReceiptService(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<byte[]> GenerateReceiptPdfAsync(Guid orderId, CancellationToken cancellationToken = default)
        {
            QuestPDF.Settings.License = LicenseType.Community; // Required for QuestPDF 2022.12.x and later

            var order = await _context.Orders
                .Include(o => o.Items)
                .Include(o => o.Restaurant)
                .Include(o => o.Table)
                .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

            if (order == null)
            {
                throw new KeyNotFoundException("Order not found.");
            }

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Element(compose => ComposeHeader(compose, order));
                    page.Content().Element(compose => ComposeContent(compose, order));
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        private void ComposeHeader(IContainer container, Domain.Entities.Order order)
        {
            container.Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text(order.Restaurant.Name).FontSize(20).SemiBold();
                    
                    if (!string.IsNullOrWhiteSpace(order.Restaurant.Address))
                    {
                        column.Item().Text(order.Restaurant.Address).FontSize(10).FontColor(Colors.Grey.Darken2);
                    }
                    if (!string.IsNullOrWhiteSpace(order.Restaurant.Phone))
                    {
                        column.Item().Text($"Phone: {order.Restaurant.Phone}").FontSize(10).FontColor(Colors.Grey.Darken2);
                    }

                    column.Item().PaddingTop(5).Text($"Order #{order.OrderNumber}");
                    if (order.Table != null)
                    {
                        column.Item().Text($"Table: {order.Table.TableNumber}");
                    }
                });

                row.ConstantItem(100).AlignRight().Column(column =>
                {
                    column.Item().Text(order.CreatedUtc.ToLocalTime().ToString("g"));
                });
            });
        }

        private void ComposeContent(IContainer container, Domain.Entities.Order order)
        {
            container.PaddingVertical(1, Unit.Centimetre).Column(column => 
            {
                column.Spacing(5);

                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(30);
                        columns.RelativeColumn();
                        columns.ConstantColumn(80);
                        columns.ConstantColumn(80);
                    });

                    table.Header(header =>
                    {
                        header.Cell().Text("Qty").SemiBold();
                        header.Cell().Text("Item").SemiBold();
                        header.Cell().AlignRight().Text("Unit Price").SemiBold();
                        header.Cell().AlignRight().Text("Total").SemiBold();
                        
                        header.Cell().ColumnSpan(4)
                            .PaddingTop(5).BorderBottom(1).BorderColor(Colors.Black);
                    });

                    foreach (var item in order.Items)
                    {
                        table.Cell().Text(item.Quantity.ToString());
                        table.Cell().Text(item.ItemName);
                        table.Cell().AlignRight().Text($"{item.UnitPrice:C}");
                        table.Cell().AlignRight().Text($"{item.LineTotal:C}");
                    }
                });

                column.Item().PaddingTop(25).AlignRight().Column(totalColumn =>
                {
                    totalColumn.Item().Text($"Subtotal: {order.Subtotal:C}");
                    if (order.Tax > 0)
                        totalColumn.Item().Text($"Tax: {order.Tax:C}");
                    if (order.ServiceCharge > 0)
                        totalColumn.Item().Text($"Service Charge: {order.ServiceCharge:C}");
                    if (order.Discount > 0)
                        totalColumn.Item().Text($"Discount: -{order.Discount:C}");
                    
                    totalColumn.Item().PaddingTop(5).Text($"Total: {order.Total:C}").FontSize(14).SemiBold();
                });
            });
        }
    }
}
