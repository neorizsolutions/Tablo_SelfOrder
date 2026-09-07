namespace Tablo.Application.Menu
{
    public record CreateMenuCategoryRequest(
        string Name,
        string? Description = null,
        int DisplayOrder = 0,
        bool IsActive = true
    );
}
