using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablu.Application.Common.Interfaces;
using Tablu.Application.Employees.Commands.CreateEmployee;
using Tablu.Application.Employees.Queries.GetEmployee;
using Tablu.Domain.Entities;
using Tablu.Domain.Exceptions;

namespace Tablu.Application.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly IApplicationDbContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly ICurrentTenant _currentTenant;

        public EmployeeService(
            IApplicationDbContext context,
            IPasswordHasher passwordHasher,
            ICurrentTenant currentTenant)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _currentTenant = currentTenant;
        }

        public async Task<IEnumerable<EmployeeDto>> GetEmployeesAsync(CancellationToken cancellationToken = default)
        {
            // Note: EF global query filter automatically scopes this query!
            var employees = await _context.Employees
                .Include(e => e.Role)
                .ToListAsync(cancellationToken);

            return employees.Select(e => new EmployeeDto(e.Id, e.Username, e.Email, e.Role.Name, e.RestaurantId));
        }

        public async Task<EmployeeDto> GetEmployeeByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var employee = await _context.Employees
                .Include(e => e.Role)
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

            if (employee == null)
            {
                throw new KeyNotFoundException("Employee not found.");
            }

            return new EmployeeDto(employee.Id, employee.Username, employee.Email, employee.Role.Name, employee.RestaurantId);
        }

        public async Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default)
        {
            if (!_currentTenant.Id.HasValue)
            {
                throw new DomainException("Tenant context is required to create an employee.");
            }

            // Find the role (either system-wide RoleId=null or specific to this tenant)
            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.Name == request.RoleName && (r.RestaurantId == null || r.RestaurantId == _currentTenant.Id), cancellationToken);

            if (role == null)
            {
                throw new DomainException($"Role '{request.RoleName}' not found.");
            }

            // Check if username/email already exists (across database)
            var exists = await _context.Employees.AnyAsync(e => e.Username == request.Username || e.Email == request.Email, cancellationToken);
            if (exists)
            {
                throw new DomainException("Username or Email is already taken.");
            }

            var employee = new Employee
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = _passwordHasher.HashPassword(request.Password),
                RestaurantId = _currentTenant.Id,
                RoleId = role.Id
            };

            await _context.Employees.AddAsync(employee, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new EmployeeDto(employee.Id, employee.Username, employee.Email, role.Name, employee.RestaurantId);
        }
    }
}
