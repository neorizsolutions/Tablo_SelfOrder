namespace Tablu.Application.Tables
{
    public record UpdateTableRequest(
        string TableNumber,
        bool IsActive
    );
}
