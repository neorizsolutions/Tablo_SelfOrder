using System;

namespace Tablo.Application.Employees.Queries.GetEmployee
{
    public record EmployeeDto(Guid Id, string Username, string Email, string RoleName, Guid? RestaurantId);
}
