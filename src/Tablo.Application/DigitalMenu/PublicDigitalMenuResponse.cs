using System;
using System.Collections.Generic;

namespace Tablo.Application.DigitalMenu
{
    public record PublicDigitalMenuResponse(
        Guid RestaurantId,
        string RestaurantName,
        string? Address,
        string? Phone,
        string? LogoUrl,
        string Currency,
        IReadOnlyList<PublicDigitalMenuCategoryResponse> Categories,
        Tablo.Application.Menu.MenuThemeResponse? Theme = null
    );

    public record PublicDigitalMenuCategoryResponse(
        Guid Id,
        string Name,
        string? Description,
        int DisplayOrder,
        IReadOnlyList<PublicDigitalMenuItemResponse> Items
    );

    public record PublicDigitalMenuItemResponse(
        Guid Id,
        string Name,
        string? Description,
        decimal Price,
        string? ImageUrl,
        bool IsAvailable,
        int DisplayOrder
    );
}

