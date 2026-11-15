using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tablo.Api.Common;
using Tablo.Application.PlatformAdmin;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Infrastructure.Persistence;

namespace Tablo.Api.Controllers.v1;

[ApiVersion("1.0")]
[Authorize(Roles = "PlatformAdmin")]
public sealed class PlatformBusinessController(ApplicationDbContext db, IAuditLogService auditLog) : ApiControllerBase
{
    public record Entry(Guid Id, Guid RestaurantId, string RestaurantName, string Kind, string Title,
        DateOnly Date, string? Assignee, string? Priority, string? Notes, string? Reference, decimal? Amount,
        DateOnly? RenewalDate, Guid? LinkedCaseId, Guid? ExceptionLogId, bool Closed);

    public record CreateRequest(Guid RestaurantId, string Kind, string Title, DateOnly Date,
        string? Assignee, string? Priority, string? Notes, string? Reference, decimal? Amount,
        DateOnly? RenewalDate, Guid? LinkedCaseId, Guid? ExceptionLogId);

    public record UpdateRequest(bool Closed, string? Assignee, string? Priority, string? Notes, DateOnly Date);
    public record AnnualFeeRequest(decimal Amount);
    public record Signup(Guid Id, string Name, DateTime CreatedUtc);

    [HttpPut("restaurants/{id:guid}/annual-fee")]
    public async Task<ActionResult<ApiResponse<bool>>> SetAnnualFee(Guid id, AnnualFeeRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0 || request.Amount > 9999999999.99m || decimal.Round(request.Amount, 2) != request.Amount)
            return BadRequest("Enter a valid annual subscription amount.");
        var restaurant = await db.Restaurants.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.Id == id && x.AccessStatus != AccessStatus.Archived, ct);
        if (restaurant is null) return NotFound();
        var previous = restaurant.AnnualSubscriptionAmount;
        restaurant.AnnualSubscriptionAmount = request.Amount;
        await auditLog.RecordEventAsync(AuditAction.RestaurantUpdated, id, null,
            $"Annual subscription fee changed from {previous?.ToString("F2") ?? "unset"} to {request.Amount:F2} INR.", ct);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<bool>.Success(true, "Annual subscription amount updated."));
    }

    [HttpGet("records")]
    public async Task<ApiResponse<Entry[]>> GetRecords(CancellationToken ct)
    {
        var records = await db.Set<PlatformBusinessRecord>().IgnoreQueryFilters()
            .Where(x => x.Kind == "payment").OrderByDescending(x => x.Date).ThenBy(x => x.Id)
            .Select(x => new Entry(x.Id, x.RestaurantId, x.Restaurant.Name, x.Kind, x.Title, x.Date,
                x.Assignee, x.Priority, x.Notes, x.Reference, x.Amount, x.RenewalDate,
                x.LinkedCaseId, x.ExceptionLogId, x.Closed)).ToArrayAsync(ct);
        return ApiResponse<Entry[]>.Success(records, "Records retrieved.");
    }

    [HttpGet("signups")]
    public async Task<ApiResponse<Signup[]>> GetSignups(CancellationToken ct)
    {
        var signups = await db.Restaurants.IgnoreQueryFilters().OrderBy(x => x.CreatedUtc)
            .Select(x => new Signup(x.Id, x.Name, x.CreatedUtc)).ToArrayAsync(ct);
        return ApiResponse<Signup[]>.Success(signups, "Signups retrieved.");
    }

    [HttpPost("records")]
    public async Task<ActionResult<ApiResponse<bool>>> Create(CreateRequest request, CancellationToken ct)
    {
        if (request.Kind != "payment") return NotFound();
        var restaurant = await db.Restaurants.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.Id == request.RestaurantId && x.AccessStatus != AccessStatus.Archived, ct);
        if (restaurant is null) return NotFound();
        if (request.Kind is not ("payment" or "case" or "follow-up") ||
            string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 160 ||
            request.Date == default || !ValidDetails(request.Assignee, request.Priority, request.Notes))
            return BadRequest("Check the required fields and their lengths.");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.Kind == "payment")
        {
            if (restaurant.AnnualSubscriptionAmount is decimal annualFee && request.Amount != annualFee)
                return BadRequest("The payment must match the restaurant's annual fee. Update the fee first if it changed.");

            if (request.Title is not ("Bank transfer" or "UPI" or "Card" or "Cash") ||
                request.Date > today || request.Amount is not (> 0 and <= 9999999999.99m) ||
                decimal.Round(request.Amount.Value, 2) != request.Amount.Value ||
                string.IsNullOrWhiteSpace(request.Reference) || request.Reference.Length > 120 ||
                request.RenewalDate is null || request.RenewalDate <= today)
                return BadRequest("Enter a received payment, its reference, and a future renewal date.");

            var reference = request.Reference.Trim();
            if (await db.Set<PlatformBusinessRecord>().AnyAsync(x =>
                    x.Kind == "payment" && x.RestaurantId == restaurant.Id && x.Reference == reference, ct))
                return Conflict("This payment reference was already recorded for the restaurant.");
            restaurant.SubscriptionEndUtc = request.RenewalDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            await auditLog.RecordEventAsync(AuditAction.RestaurantUpdated, restaurant.Id, null,
                $"Tablo payment recorded and renewal date set to {request.RenewalDate:yyyy-MM-dd}.", ct);
        }

        if (request.LinkedCaseId is { } caseId && (request.Kind != "follow-up" ||
            !await db.Set<PlatformBusinessRecord>().AnyAsync(x =>
                x.Id == caseId && x.Kind == "case" && x.RestaurantId == restaurant.Id, ct)))
            return BadRequest("Select a case from the same restaurant.");

        db.Add(new PlatformBusinessRecord
        {
            Id = Guid.NewGuid(), RestaurantId = restaurant.Id, Kind = request.Kind, Title = request.Title.Trim(),
            Date = request.Date, Assignee = request.Assignee?.Trim(), Priority = request.Priority,
            Notes = request.Notes, Reference = request.Kind == "payment" ? request.Reference?.Trim() : null,
            Amount = request.Kind == "payment" ? request.Amount : null,
            RenewalDate = request.Kind == "payment" ? request.RenewalDate : null,
            LinkedCaseId = request.LinkedCaseId, ExceptionLogId = request.Kind == "case" ? request.ExceptionLogId : null
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (request.Kind == "payment" &&
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("This payment reference was already recorded for the restaurant.");
        }
        return Ok(ApiResponse<bool>.Success(true, "Record saved."));
    }

    [NonAction]
    public async Task<ActionResult<ApiResponse<bool>>> Update(Guid id, UpdateRequest request, CancellationToken ct)
    {
        var record = await db.Set<PlatformBusinessRecord>().FindAsync(new object[] { id }, ct);
        if (record is null || record.Kind == "payment") return NotFound();
        if (request.Date == default || !ValidDetails(request.Assignee, request.Priority, request.Notes))
            return BadRequest("Check the record details.");
        record.Closed = request.Closed;
        record.Assignee = request.Assignee?.Trim();
        record.Priority = request.Priority;
        record.Notes = request.Notes;
        record.Date = request.Date;
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<bool>.Success(true, "Record updated."));
    }

    private static bool ValidDetails(string? assignee, string? priority, string? notes) =>
        assignee?.Length is null or <= 160 && notes?.Length is null or <= 4000 &&
        priority is null or "Low" or "Normal" or "High";
}
