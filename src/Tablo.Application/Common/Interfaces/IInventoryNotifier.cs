using System;
using System.Threading.Tasks;

using System.Collections.Generic;
using Tablo.Application.Common.Models;

namespace Tablo.Application.Common.Interfaces
{
    public interface IInventoryNotifier
    {
        Task NotifyAvailabilityChangedAsync(Guid restaurantId, Guid menuItemId, int availableStock, IEnumerable<PendingReservation> pendingReservations);
    }
}
