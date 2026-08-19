using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tablu.Application.Employees.Commands.CreateEmployee;
using Tablu.Application.Employees.Queries.GetEmployee;

namespace Tablu.Application.Common.Interfaces
{
    public interface IEmployeeService
    {
        Task<IEnumerable<EmployeeDto>> GetEmployeesAsync(CancellationToken cancellationToken = default);
        Task<EmployeeDto> GetEmployeeByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default);
    }
}
