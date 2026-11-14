using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.PlatformAdmin;
using Tablo.Domain.Common;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Infrastructure.Services
{
    public class RestaurantEntitlementService : IRestaurantEntitlementService
    {
        private readonly IApplicationDbContext _context;
        private readonly IAuditLogService _auditLogService;

        public RestaurantEntitlementService(
            IApplicationDbContext context,
            IAuditLogService auditLogService)
        {
            _context = context;
            _auditLogService = auditLogService;
        }

        public async Task<bool> HasModuleAsync(Guid restaurantId, string moduleKey, CancellationToken cancellationToken = default)
        {
            if (restaurantId == Guid.Empty || string.IsNullOrWhiteSpace(moduleKey))
            {
                return false;
            }

            var restaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(r => r.Plan)
                    .ThenInclude(p => p!.Modules)
                .FirstOrDefaultAsync(r => r.Id == restaurantId, cancellationToken);

            if (restaurant == null)
            {
                return false;
            }

            // Inactive or blocked restaurants have zero active modules
            if (!restaurant.IsActive || restaurant.AccessStatus != AccessStatus.Active)
            {
                return false;
            }

            // Case A: Restaurant has an assigned subscription plan
            if (restaurant.PlanId.HasValue && restaurant.Plan != null)
            {
                var modOverride = await _context.RestaurantModules
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(m => m.RestaurantId == restaurantId && m.ModuleKey == moduleKey, cancellationToken);

                bool isCandidateEnabled;
                if (modOverride != null && modOverride.OverrideState == ModuleOverrideState.Enabled)
                {
                    isCandidateEnabled = true;
                }
                else if (modOverride != null && modOverride.OverrideState == ModuleOverrideState.Disabled)
                {
                    isCandidateEnabled = false;
                }
                else if (modOverride != null)
                {
                    // Default override state preserves the snapshot captured on the restaurant record
                    // until explicit apply or reassignment
                    isCandidateEnabled = modOverride.IsEnabled;
                }
                else
                {
                    // Use plan default if no restaurant module record exists
                    isCandidateEnabled = restaurant.Plan.Modules.Any(m =>
                        m.ModuleKey.Equals(moduleKey, StringComparison.OrdinalIgnoreCase) && m.IsEnabled);
                }

                if (!isCandidateEnabled)
                {
                    return false;
                }

                // Verify prerequisite dependencies
                if (AppModules.Dependencies.TryGetValue(moduleKey, out var requiredDependencies))
                {
                    foreach (var dep in requiredDependencies)
                    {
                        if (!await HasModuleAsync(restaurantId, dep, cancellationToken))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            // Case B: Restaurant does not have a plan (legacy restaurant or unprovisioned)
            var moduleRecords = await _context.RestaurantModules
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(m => m.RestaurantId == restaurantId)
                .ToListAsync(cancellationToken);

            if (moduleRecords.Count == 0)
            {
                // Unprovisioned restaurants created after cutoff default to DENY
                if (restaurant.CreatedUtc > AppModules.LegacyCutoffUtc)
                {
                    return false;
                }

                // Legacy restaurants created on or before cutoff retain legacy defaults
                return AppModules.LegacyDefaultModules.Contains(moduleKey, StringComparer.OrdinalIgnoreCase);
            }

            var matchingRecord = moduleRecords.FirstOrDefault(m => m.ModuleKey.Equals(moduleKey, StringComparison.OrdinalIgnoreCase));
            if (matchingRecord == null || !matchingRecord.IsEnabled || matchingRecord.OverrideState == ModuleOverrideState.Disabled)
            {
                return false;
            }

            // Verify prerequisite dependencies
            if (AppModules.Dependencies.TryGetValue(moduleKey, out var legacyDeps))
            {
                foreach (var dep in legacyDeps)
                {
                    if (!await HasModuleAsync(restaurantId, dep, cancellationToken))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public async Task<IReadOnlyList<string>> GetEnabledModulesAsync(Guid restaurantId, CancellationToken cancellationToken = default)
        {
            if (restaurantId == Guid.Empty)
            {
                return Array.Empty<string>();
            }

            var result = new List<string>();
            foreach (var mod in AppModules.All)
            {
                if (await HasModuleAsync(restaurantId, mod, cancellationToken))
                {
                    result.Add(mod);
                }
            }

            return result;
        }

        public async Task SetRestaurantModulesAsync(Guid restaurantId, IEnumerable<string> moduleKeys, CancellationToken cancellationToken = default)
        {
            if (restaurantId == Guid.Empty)
            {
                return;
            }

            var desired = new HashSet<string>(moduleKeys ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);

            var existing = await _context.RestaurantModules
                .IgnoreQueryFilters()
                .Where(m => m.RestaurantId == restaurantId)
                .ToListAsync(cancellationToken);

            var existingMap = existing.ToDictionary(e => e.ModuleKey, StringComparer.OrdinalIgnoreCase);

            foreach (var modKey in AppModules.All)
            {
                var shouldEnable = desired.Contains(modKey);
                if (existingMap.TryGetValue(modKey, out var existingModule))
                {
                    existingModule.IsEnabled = shouldEnable;
                    existingModule.OverrideState = shouldEnable ? ModuleOverrideState.Enabled : ModuleOverrideState.Disabled;
                }
                else
                {
                    await _context.RestaurantModules.AddAsync(new RestaurantModule
                    {
                        RestaurantId = restaurantId,
                        ModuleKey = modKey,
                        IsEnabled = shouldEnable,
                        OverrideState = shouldEnable ? ModuleOverrideState.Enabled : ModuleOverrideState.Disabled
                    }, cancellationToken);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task AssignPlanAndOverridesAsync(
            Guid restaurantId,
            Guid? planId,
            DateTime? startUtc,
            DateTime? endUtc,
            IDictionary<string, ModuleOverrideState>? overrides,
            CancellationToken cancellationToken = default)
        {
            if (restaurantId == Guid.Empty)
            {
                throw new DomainException("Restaurant ID is required.");
            }

            var restaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .Include(r => r.Modules)
                .FirstOrDefaultAsync(r => r.Id == restaurantId, cancellationToken);

            if (restaurant == null)
            {
                throw new DomainException("Restaurant not found.");
            }

            SubscriptionPlan? plan = null;
            if (planId.HasValue)
            {
                plan = await _context.SubscriptionPlans
                    .IgnoreQueryFilters()
                    .Include(p => p.Modules)
                    .FirstOrDefaultAsync(p => p.Id == planId.Value, cancellationToken);

                if (plan == null)
                {
                    throw new DomainException("Specified subscription plan does not exist.");
                }
            }

            // Module dependency validation
            var planEnabledModules = new HashSet<string>(
                plan?.Modules.Where(m => m.IsEnabled).Select(m => m.ModuleKey) ?? Enumerable.Empty<string>(),
                StringComparer.OrdinalIgnoreCase
            );

            // Compute effective module state
            var effectiveCandidates = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (var mod in AppModules.All)
            {
                var state = ModuleOverrideState.Default;
                if (overrides != null && overrides.TryGetValue(mod, out var explicitState))
                {
                    state = explicitState;
                }

                bool isModEnabled = state switch
                {
                    ModuleOverrideState.Enabled => true,
                    ModuleOverrideState.Disabled => false,
                    _ => planEnabledModules.Contains(mod)
                };

                effectiveCandidates[mod] = isModEnabled;
            }

            // Check prerequisite dependency: CollectionScanner requires OnlineOrdering
            if (effectiveCandidates.TryGetValue(AppModules.CollectionScanner, out var scannerEnabled) && scannerEnabled)
            {
                if (!effectiveCandidates.TryGetValue(AppModules.OnlineOrdering, out var orderingEnabled) || !orderingEnabled)
                {
                    throw new DomainException("Invalid configuration: Collection Scanner requires Online Ordering to be enabled.");
                }
            }

            // Assign plan and subscription dates
            var previousPlanId = restaurant.PlanId;
            var previousStartUtc = restaurant.SubscriptionStartUtc;
            var previousEndUtc = restaurant.SubscriptionEndUtc;

            restaurant.PlanId = planId;
            restaurant.SubscriptionStartUtc = startUtc;
            restaurant.SubscriptionEndUtc = endUtc;

            // Track module diffs for audit history
            var existingMap = restaurant.Modules.ToDictionary(m => m.ModuleKey, StringComparer.OrdinalIgnoreCase);
            var moduleDiffs = new List<string>();

            foreach (var mod in AppModules.All)
            {
                var state = ModuleOverrideState.Default;
                if (overrides != null && overrides.TryGetValue(mod, out var explicitState))
                {
                    state = explicitState;
                }

                bool effectiveEnabled = effectiveCandidates[mod];
                var prevState = existingMap.TryGetValue(mod, out var prevRec) ? prevRec.OverrideState : ModuleOverrideState.Default;
                var prevEnabled = existingMap.TryGetValue(mod, out var prevRec2) && prevRec2.IsEnabled;

                if (prevState != state || prevEnabled != effectiveEnabled)
                {
                    moduleDiffs.Add($"{mod}: [Override: {prevState} -> {state}, Effective: {(prevEnabled ? "Enabled" : "Disabled")} -> {(effectiveEnabled ? "Enabled" : "Disabled")}]");
                }

                if (existingMap.TryGetValue(mod, out var existingRecord))
                {
                    existingRecord.OverrideState = state;
                    existingRecord.IsEnabled = effectiveEnabled;
                }
                else
                {
                    await _context.RestaurantModules.AddAsync(new RestaurantModule
                    {
                        RestaurantId = restaurantId,
                        ModuleKey = mod,
                        OverrideState = state,
                        IsEnabled = effectiveEnabled
                    }, cancellationToken);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            // Audit module override changes if any diff occurred
            if (moduleDiffs.Count > 0)
            {
                await _auditLogService.RecordEventAsync(
                    AuditAction.RestaurantModuleOverrideChanged,
                    restaurantId,
                    null,
                    $"Updated module entitlements for '{restaurant.Name}': {string.Join("; ", moduleDiffs)}",
                    cancellationToken
                );
            }

            // Audit plan assignment or subscription date changes
            if (previousPlanId != planId || previousStartUtc != startUtc || previousEndUtc != endUtc)
            {
                await _auditLogService.RecordEventAsync(
                    AuditAction.RestaurantPlanAssigned,
                    restaurantId,
                    null,
                    $"Assigned plan '{plan?.Name ?? "None"}' to restaurant '{restaurant.Name}'. (Previous Plan: '{previousPlanId ?? Guid.Empty}'). Start: {startUtc:yyyy-MM-dd} (Prev: {previousStartUtc:yyyy-MM-dd}), End: {endUtc:yyyy-MM-dd} (Prev: {previousEndUtc:yyyy-MM-dd})",
                    cancellationToken
                );
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<int> ApplyPlanChangesToAssignedRestaurantsAsync(Guid planId, CancellationToken cancellationToken = default)
        {
            var plan = await _context.SubscriptionPlans
                .IgnoreQueryFilters()
                .Include(p => p.Modules)
                .FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);

            if (plan == null)
            {
                throw new DomainException("Subscription plan not found.");
            }

            var planEnabledSet = new HashSet<string>(
                plan.Modules.Where(m => m.IsEnabled).Select(m => m.ModuleKey),
                StringComparer.OrdinalIgnoreCase
            );

            var restaurants = await _context.Restaurants
                .IgnoreQueryFilters()
                .Include(r => r.Modules)
                .Where(r => r.PlanId == planId)
                .ToListAsync(cancellationToken);

            int updatedCount = 0;

            foreach (var restaurant in restaurants)
            {
                bool restaurantChanged = false;
                var existingMap = restaurant.Modules.ToDictionary(m => m.ModuleKey, StringComparer.OrdinalIgnoreCase);

                foreach (var mod in AppModules.All)
                {
                    if (existingMap.TryGetValue(mod, out var moduleRecord))
                    {
                        // Only change modules configured as Default (inheriting from plan)
                        if (moduleRecord.OverrideState == ModuleOverrideState.Default)
                        {
                            bool newPlanValue = planEnabledSet.Contains(mod);
                            if (moduleRecord.IsEnabled != newPlanValue)
                            {
                                moduleRecord.IsEnabled = newPlanValue;
                                restaurantChanged = true;
                            }
                        }
                    }
                    else
                    {
                        bool newPlanValue = planEnabledSet.Contains(mod);
                        await _context.RestaurantModules.AddAsync(new RestaurantModule
                        {
                            RestaurantId = restaurant.Id,
                            ModuleKey = mod,
                            OverrideState = ModuleOverrideState.Default,
                            IsEnabled = newPlanValue
                        }, cancellationToken);
                        restaurantChanged = true;
                    }
                }

                if (restaurantChanged)
                {
                    updatedCount++;
                }
            }

            if (updatedCount > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
                await _auditLogService.RecordEventAsync(
                    AuditAction.PlanAppliedToRestaurants,
                    null,
                    null,
                    $"Plan '{plan.Name}' changes applied to {updatedCount} assigned restaurant(s).",
                    cancellationToken
                );
                await _context.SaveChangesAsync(cancellationToken);
            }

            return updatedCount;
        }

        public async Task<PlanImpactSummaryResponse> GetPlanImpactSummaryAsync(Guid planId, IEnumerable<string> proposedModules, CancellationToken cancellationToken = default)
        {
            var plan = await _context.SubscriptionPlans
                .IgnoreQueryFilters()
                .Include(p => p.Modules)
                .FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);

            if (plan == null)
            {
                throw new DomainException("Subscription plan not found.");
            }

            var proposedSet = new HashSet<string>(proposedModules ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);

            var restaurants = await _context.Restaurants
                .IgnoreQueryFilters()
                .Include(r => r.Modules)
                .Where(r => r.PlanId == planId)
                .ToListAsync(cancellationToken);

            var list = new List<RestaurantPlanImpactDto>();

            foreach (var r in restaurants)
            {
                var currentEffective = new List<string>();
                var proposedEffective = new List<string>();

                var existingMap = r.Modules.ToDictionary(m => m.ModuleKey, StringComparer.OrdinalIgnoreCase);

                foreach (var mod in AppModules.All)
                {
                    var overrideState = existingMap.TryGetValue(mod, out var rec)
                        ? rec.OverrideState
                        : ModuleOverrideState.Default;

                    // Current
                    bool curEnabled = overrideState switch
                    {
                        ModuleOverrideState.Enabled => true,
                        ModuleOverrideState.Disabled => false,
                        _ => existingMap.TryGetValue(mod, out var rRec) ? rRec.IsEnabled : plan.Modules.Any(m => m.ModuleKey.Equals(mod, StringComparison.OrdinalIgnoreCase) && m.IsEnabled)
                    };
                    if (curEnabled) currentEffective.Add(mod);

                    // Proposed
                    bool propEnabled = overrideState switch
                    {
                        ModuleOverrideState.Enabled => true,
                        ModuleOverrideState.Disabled => false,
                        _ => proposedSet.Contains(mod)
                    };
                    if (propEnabled) proposedEffective.Add(mod);
                }

                bool hasChanges = !currentEffective.SequenceEqual(proposedEffective);

                list.Add(new RestaurantPlanImpactDto(
                    r.Id,
                    r.Name,
                    currentEffective,
                    proposedEffective,
                    hasChanges
                ));
            }

            return new PlanImpactSummaryResponse(
                planId,
                plan.Name,
                restaurants.Count,
                list
            );
        }

        public async Task<RestaurantSubscriptionDetailsDto> GetRestaurantSubscriptionDetailsAsync(Guid restaurantId, CancellationToken cancellationToken = default)
        {
            var restaurant = await _context.Restaurants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(r => r.Plan)
                    .ThenInclude(p => p!.Modules)
                .Include(r => r.Modules)
                .FirstOrDefaultAsync(r => r.Id == restaurantId, cancellationToken);

            if (restaurant == null)
            {
                throw new DomainException("Restaurant not found.");
            }

            var plan = restaurant.Plan;
            var planEnabledModules = new HashSet<string>(
                plan?.Modules.Where(m => m.IsEnabled).Select(m => m.ModuleKey) ?? Enumerable.Empty<string>(),
                StringComparer.OrdinalIgnoreCase
            );

            string statusText = "No Plan (Custom / Legacy)";
            if (plan != null)
            {
                if (restaurant.SubscriptionEndUtc.HasValue && restaurant.SubscriptionEndUtc.Value < DateTime.UtcNow)
                {
                    statusText = "Expired (Review / Grace)";
                }
                else
                {
                    statusText = "Active";
                }
            }

            var friendlyNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { AppModules.DigitalMenu, "QR Digital Menu" },
                { AppModules.OnlineOrdering, "Online Ordering" },
                { AppModules.CounterBilling, "Counter Billing" },
                { AppModules.CollectionScanner, "Collection Scanner" },
                { AppModules.Reports, "Reports" }
            };

            var moduleRecords = restaurant.Modules.ToDictionary(m => m.ModuleKey, StringComparer.OrdinalIgnoreCase);

            var moduleDtos = new List<RestaurantModuleOverrideDto>();
            var effectiveList = new List<string>();

            foreach (var mod in AppModules.All)
            {
                var overrideState = moduleRecords.TryGetValue(mod, out var rec)
                    ? rec.OverrideState
                    : ModuleOverrideState.Default;

                bool isPlanDefault = planEnabledModules.Contains(mod);

                bool isEffective = await HasModuleAsync(restaurantId, mod, cancellationToken);
                if (isEffective)
                {
                    effectiveList.Add(mod);
                }

                string effectiveReason;
                if (!restaurant.IsActive)
                {
                    effectiveReason = "Restaurant is currently deactivated";
                }
                else if (restaurant.AccessStatus != AccessStatus.Active)
                {
                    effectiveReason = "Platform access is blocked";
                }
                else if (overrideState == ModuleOverrideState.Enabled)
                {
                    effectiveReason = "Super Admin override: Always enabled";
                }
                else if (overrideState == ModuleOverrideState.Disabled)
                {
                    effectiveReason = "Super Admin override: Always disabled";
                }
                else if (mod == AppModules.CollectionScanner && !effectiveList.Contains(AppModules.OnlineOrdering))
                {
                    effectiveReason = "Prerequisite missing: Online Ordering is disabled";
                }
                else if (plan != null)
                {
                    effectiveReason = isPlanDefault
                        ? $"Plan default: Inherited from '{plan.Name}' (Enabled)"
                        : $"Plan default: Not included in '{plan.Name}' (Disabled)";
                }
                else
                {
                    effectiveReason = isEffective
                        ? "Custom assignment: Enabled"
                        : "No plan assigned: Disabled by default";
                }

                moduleDtos.Add(new RestaurantModuleOverrideDto(
                    mod,
                    friendlyNames.GetValueOrDefault(mod, mod),
                    overrideState,
                    isPlanDefault,
                    isEffective,
                    effectiveReason
                ));
            }

            return new RestaurantSubscriptionDetailsDto(
                restaurant.PlanId,
                plan?.Name,
                restaurant.SubscriptionStartUtc,
                restaurant.SubscriptionEndUtc,
                statusText,
                moduleDtos,
                effectiveList
            );
        }
    }
}
