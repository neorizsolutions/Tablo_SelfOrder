namespace Tablo.Domain.Enums
{
    public enum AuditAction
    {
        RestaurantCreated = 1,
        RestaurantUpdated = 2,
        RestaurantActivated = 3,
        RestaurantDeactivated = 4,
        RestaurantAccessBlocked = 5,
        RestaurantAccessRestored = 6,
        PlanCreated = 7,
        PlanUpdated = 8,
        PlanStatusChanged = 9,
        RestaurantPlanAssigned = 10,
        RestaurantModuleOverrideChanged = 11,
        PlanAppliedToRestaurants = 12,
        InventoryAdjusted = 13
    }
}
