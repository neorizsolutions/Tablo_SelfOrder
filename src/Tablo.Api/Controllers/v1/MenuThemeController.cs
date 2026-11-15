using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tablo.Api.Common;
using Tablo.Api.Filters;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.PlatformAdmin;
using Tablo.Domain.Common;
using Tablo.Domain.Enums;
using Tablo.Infrastructure.Persistence;

namespace Tablo.Api.Controllers.v1;

[ApiVersion("1.0")]
[Authorize]
public sealed class MenuThemeController(ApplicationDbContext db, ICurrentTenant tenant,
    IRestaurantEntitlementService entitlements, IAuditLogService audit) : ApiControllerBase
{
    public record ThemeResponse(bool Enabled, string PrimaryColor, string AccentColor);
    public record ColorsRequest(string PrimaryColor, string AccentColor);
    public record AccessRequest(bool Enabled);

    [HttpGet]
    [RequireActiveRestaurant]
    [RequirePermission("settings.manage")]
    public async Task<ActionResult<ApiResponse<ThemeResponse>>> Get(CancellationToken ct)
    {
        var restaurant = await db.Restaurants.AsNoTracking().SingleOrDefaultAsync(r => r.Id == tenant.Id, ct);
        if (restaurant is null) return NotFound();
        var enabled = restaurant.CustomMenuThemeEnabled &&
            (await entitlements.HasModuleAsync(restaurant.Id, AppModules.DigitalMenu, ct) ||
             await entitlements.HasModuleAsync(restaurant.Id, AppModules.OnlineOrdering, ct));
        return Ok(ApiResponse<ThemeResponse>.Success(
            new(enabled, restaurant.MenuPrimaryColor, restaurant.MenuAccentColor), "Menu theme retrieved."));
    }

    [HttpPut]
    [RequireActiveRestaurant]
    [RequirePermission("settings.manage")]
    public async Task<ActionResult<ApiResponse<bool>>> SetColors(ColorsRequest request, CancellationToken ct)
    {
        var restaurant = await db.Restaurants.SingleOrDefaultAsync(r => r.Id == tenant.Id, ct);
        if (restaurant is null) return NotFound();
        if (!restaurant.CustomMenuThemeEnabled ||
            !(await entitlements.HasModuleAsync(restaurant.Id, AppModules.DigitalMenu, ct) ||
              await entitlements.HasModuleAsync(restaurant.Id, AppModules.OnlineOrdering, ct)))
            return Forbid();
        if (!ValidColor(request.PrimaryColor) || !ValidColor(request.AccentColor))
            return BadRequest("Use six-digit hex colors such as #008a3b.");
        restaurant.MenuPrimaryColor = request.PrimaryColor.ToLowerInvariant();
        restaurant.MenuAccentColor = request.AccentColor.ToLowerInvariant();
        await audit.RecordEventAsync(AuditAction.RestaurantUpdated, restaurant.Id, null, "Customer menu colors updated.", ct);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<bool>.Success(true, "Menu colors saved."));
    }

    [HttpPut("restaurants/{id:guid}/access")]
    [Authorize(Roles = "PlatformAdmin")]
    public async Task<ActionResult<ApiResponse<bool>>> SetAccess(Guid id, AccessRequest request, CancellationToken ct)
    {
        var restaurant = await db.Restaurants.IgnoreQueryFilters()
            .SingleOrDefaultAsync(r => r.Id == id && r.AccessStatus != AccessStatus.Archived, ct);
        if (restaurant is null) return NotFound();
        restaurant.CustomMenuThemeEnabled = request.Enabled;
        await audit.RecordEventAsync(AuditAction.RestaurantUpdated, id, null,
            $"Customer menu theme customization {(request.Enabled ? "enabled" : "disabled")}.", ct);
        await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<bool>.Success(true, "Theme access saved."));
    }

    private static bool ValidColor(string? value) =>
        value is not null && Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$");
}
