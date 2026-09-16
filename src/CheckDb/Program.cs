using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Orders;
using Tablo.Application.Services;
using Tablo.Infrastructure.Data;
using Tablo.Infrastructure.Persistence;

namespace CheckDb
{
    class Program
    {
        static async System.Threading.Tasks.Task Main(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseNpgsql("Host=localhost;Database=tablo_db;Username=postgres;Password=postgres");

            using var context = new ApplicationDbContext(optionsBuilder.Options, new FakeTenant(), new FakeEncryption());
            var orderService = new OrderService(context, new FakeTenant());

            var menuItem = await context.MenuItems.FirstAsync(m => m.Name == "Pazham Pori");
            var table = await context.RestaurantTables.FirstAsync(t => t.RestaurantId == menuItem.RestaurantId);

            Console.WriteLine($"Starting test. Pazham Pori Stock: {menuItem.StockQuantity}");

            var req1 = new CreateOrderRequest(new List<CreateOrderItemRequest> { new CreateOrderItemRequest(menuItem.Id, 5, new List<Guid>()) }, null, null, null);
            var req2 = new CreateOrderRequest(new List<CreateOrderItemRequest> { new CreateOrderItemRequest(menuItem.Id, 6, new List<Guid>()) }, null, null, null);

            var res1 = await orderService.CreateOrderAsync(req1);
            Console.WriteLine($"Order 1 Status: {res1.Status}, ReservationExpires: {res1.ReservationExpiresAtUtc}");

            try {
                var res2 = await orderService.CreateOrderAsync(req2);
                Console.WriteLine($"Order 2 Status: {res2.Status}, ReservationExpires: {res2.ReservationExpiresAtUtc}");
            } catch(Exception e) {
                Console.WriteLine($"Order 2 Failed: {e.Message}");
            }
        }
    }
    class FakeTenant : Tablo.Application.Common.Interfaces.ICurrentTenant {
        public Guid? Id => Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"); // Needs valid tenant
        public bool IsTenantSet => true;
    }
    class FakeEncryption : Tablo.Application.Common.Interfaces.IEncryptionService {
        public string Encrypt(string data) => data;
        public string Decrypt(string data) => data;
    }
}
