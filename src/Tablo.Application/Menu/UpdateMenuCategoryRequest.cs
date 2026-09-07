namespace Tablo.Application.Menu
{
    public record UpdateMenuCategoryRequest(
        string Name,
        string? Description,
        int DisplayOrder,
        bool IsActive
    );
}
