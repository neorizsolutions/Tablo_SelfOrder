namespace Tablo.Application.Employees.Commands.CreateEmployee
{
    public record CreateEmployeeRequest(string Username, string Email, string Password, string RoleName);
}
