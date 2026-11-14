using System;
using System.Collections.Generic;
using Tablo.Domain.Enums;

namespace Tablo.Application.PlatformAdmin
{
    public record SubscriptionPlanResponse(
        Guid Id,
        string Name,
        string Slug,
        string? Description,
        decimal? AnnualPrice,
        string Currency,
        bool IsActive,
        bool IsPublic,
        bool IsRecommended,
        int DisplayOrder,
        IReadOnlyList<string> IncludedModules,
        int AssignedRestaurantsCount,
        DateTime CreatedAtUtc
    );

    public record CreateSubscriptionPlanRequest(
        string Name,
        string? Description,
        decimal? AnnualPrice,
        string? Currency,
        bool IsActive,
        bool IsPublic,
        bool IsRecommended,
        int DisplayOrder,
        List<string> IncludedModules
    );

    public record UpdateSubscriptionPlanRequest(
        string Name,
        string? Description,
        decimal? AnnualPrice,
        string? Currency,
        bool IsActive,
        bool IsPublic,
        bool IsRecommended,
        int DisplayOrder,
        List<string> IncludedModules
    );

    public record AssignRestaurantPlanRequest(
        Guid? PlanId,
        DateTime? SubscriptionStartUtc,
        DateTime? SubscriptionEndUtc,
        Dictionary<string, ModuleOverrideState>? ModuleOverrides
    );

    public record RestaurantModuleOverrideDto(
        string ModuleKey,
        string ModuleName,
        ModuleOverrideState OverrideState,
        bool PlanDefault,
        bool EffectiveEnabled,
        string EffectiveReason = ""
    );

    public record RestaurantSubscriptionDetailsDto(
        Guid? PlanId,
        string? PlanName,
        DateTime? StartUtc,
        DateTime? EndUtc,
        string Status,
        IReadOnlyList<RestaurantModuleOverrideDto> Modules,
        IReadOnlyList<string> EffectiveModules
    );

    public record PlanImpactSummaryResponse(
        Guid PlanId,
        string PlanName,
        int AssignedRestaurantsCount,
        IReadOnlyList<RestaurantPlanImpactDto> AffectedRestaurants
    );

    public record RestaurantPlanImpactDto(
        Guid RestaurantId,
        string RestaurantName,
        IReadOnlyList<string> CurrentModules,
        IReadOnlyList<string> ProposedModules,
        bool HasChanges
    );

    public record PublicPlanResponse(
        Guid Id,
        string Name,
        string Slug,
        string? Description,
        decimal? AnnualPrice,
        string Currency,
        bool IsRecommended,
        int DisplayOrder,
        IReadOnlyList<string> IncludedModules
    );
}

