namespace Tablo.Application.Orders
{
    public record PublicOrderItemResponse(
        string ItemName,
        decimal UnitPrice,
        int Quantity,
        decimal LineTotal
    );
}
