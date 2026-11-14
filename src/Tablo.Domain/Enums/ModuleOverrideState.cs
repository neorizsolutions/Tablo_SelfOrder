namespace Tablo.Domain.Enums
{
    public enum ModuleOverrideState
    {
        Default = 0,   // Inherits from Plan
        Enabled = 1,   // Explicitly enabled override for this restaurant
        Disabled = 2   // Explicitly disabled override for this restaurant
    }
}

