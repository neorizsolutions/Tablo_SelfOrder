using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Tablo.Infrastructure.Persistence;

namespace Tablo.Api.Hubs
{
    public class InventoryHub : Hub
    {
        private readonly ApplicationDbContext _context;

        public InventoryHub(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task JoinRestaurantGroup(string qrToken)
        {
            if (string.IsNullOrWhiteSpace(qrToken))
            {
                throw new HubException("Invalid QR token.");
            }

            // Check if it's a restaurant token directly
            var restaurantId = await _context.Restaurants
                .Where(r => r.QrToken == qrToken && r.IsActive)
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            if (restaurantId == Guid.Empty)
            {
                // Fallback: check if it's a table token
                restaurantId = await _context.RestaurantTables
                    .Where(t => t.QrToken == qrToken && t.Restaurant.IsActive)
                    .Select(t => t.RestaurantId)
                    .FirstOrDefaultAsync();
            }

            if (restaurantId == Guid.Empty)
            {
                throw new HubException("Invalid or inactive restaurant context.");
            }

            var groupName = $"restaurant:{restaurantId}";
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        }
    }
}
