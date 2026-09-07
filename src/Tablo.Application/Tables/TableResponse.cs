using System;

namespace Tablo.Application.Tables
{
    public record TableResponse(
        Guid Id,
        Guid RestaurantId,
        string TableNumber,
        bool IsActive,
        string QrToken
    );
}
