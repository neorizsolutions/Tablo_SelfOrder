using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Tablu.Api.Common;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Employees.Commands.CreateEmployee;
using Tablu.Application.Employees.Queries.GetEmployee;

namespace Tablu.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [Authorize]
    public class EmployeesController : ApiControllerBase
    {
        private readonly IEmployeeService _employeeService;

        public EmployeesController(IEmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        [HttpGet]
        [RequirePermission("employee.view")]
        public async Task<ActionResult<ApiResponse<IEnumerable<EmployeeDto>>>> GetEmployees()
        {
            var response = await _employeeService.GetEmployeesAsync();
            return Ok(ApiResponse<IEnumerable<EmployeeDto>>.Success(response, "Employees retrieved successfully."));
        }

        [HttpGet("{id}")]
        [RequirePermission("employee.view")]
        public async Task<ActionResult<ApiResponse<EmployeeDto>>> GetEmployeeById(Guid id)
        {
            var response = await _employeeService.GetEmployeeByIdAsync(id);
            return Ok(ApiResponse<EmployeeDto>.Success(response, "Employee retrieved successfully."));
        }

        [HttpPost]
        [RequirePermission("employee.create")]
        public async Task<ActionResult<ApiResponse<EmployeeDto>>> CreateEmployee([FromBody] CreateEmployeeRequest request)
        {
            var response = await _employeeService.CreateEmployeeAsync(request);
            return Ok(ApiResponse<EmployeeDto>.Success(response, "Employee created successfully."));
        }
    }
}
