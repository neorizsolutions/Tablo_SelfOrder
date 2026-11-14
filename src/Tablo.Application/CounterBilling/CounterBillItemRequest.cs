using System;
using System.Collections.Generic;

namespace Tablo.Application.CounterBilling
{
    public class CounterBillItemRequest
    {
        public Guid MenuItemId { get; set; }
        public int Quantity { get; set; }
        public List<Guid>? ModifierIds { get; set; }
    }
}

