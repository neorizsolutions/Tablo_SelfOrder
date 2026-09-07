namespace Tablo.Application.Tables
{
    public record CreateTableRequest(
        string TableNumber,
        bool IsActive = true
    );
}
