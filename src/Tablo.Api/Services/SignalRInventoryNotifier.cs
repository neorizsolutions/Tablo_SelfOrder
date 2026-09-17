using Microsoft.AspNetCore.SignalR;
using System;
using System.Threading.Tasks;
using Tablo.Api.Hubs;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Models;

namespace Tablo.Api.Services
{
    public class SignalRInventoryNotifier : IInventoryNotifier
    {
        private readonly IHubContext<InventoryHub> _hubContext;

        public SignalRInventoryNotifier(IHubContext<InventoryHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task NotifyAvailabilityChangedAsync(Guid restaurantId, Guid menuItemId, int availableStock, System.Collections.Generic.IEnumerable<PendingReservation> pendingReservations)
        {
            var evt = new InventoryAvailabilityChangedEvent(restaurantId, menuItemId, availableStock, pendingReservations);
            var groupName = $"restaurant:{restaurantId}";
            await _hubContext.Clients.Group(groupName).SendAsync("InventoryAvailabilityChanged", evt);
        }
    }
}
