namespace Tablu.Application.Tables
{
    public record CreateTableRequest(
        string TableNumber,
        bool IsActive = true
    );
}
