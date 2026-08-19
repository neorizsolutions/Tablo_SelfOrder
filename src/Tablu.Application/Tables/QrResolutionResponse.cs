namespace Tablu.Application.Tables
{
    public record QrResolutionResponse(
        string RestaurantName,
        string TableNumber,
        bool IsOrderingEnabled
    );
}
