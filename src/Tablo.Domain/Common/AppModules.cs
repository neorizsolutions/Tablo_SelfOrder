using System;
using System.Collections.Generic;

namespace Tablo.Domain.Common
{
    public static class AppModules
    {
        public const string DigitalMenu = "DigitalMenu";
        public const string OnlineOrdering = "OnlineOrdering";
        public const string CollectionScanner = "CollectionScanner";
        public const string Reports = "Reports";
        public const string CounterBilling = "CounterBilling";

        /// <summary>
        /// Default modules preserved for legacy restaurants created on or before the cutoff date
        /// that have no explicit module entitlement records. Does not automatically include CounterBilling.
        /// </summary>
        public static readonly IReadOnlyList<string> LegacyDefaultModules = new[]
        {
            DigitalMenu,
            OnlineOrdering,
            CollectionScanner,
            Reports
        };

        public static readonly IReadOnlyList<string> All = new[]
        {
            DigitalMenu,
            OnlineOrdering,
            CollectionScanner,
            Reports,
            CounterBilling
        };

        /// <summary>
        /// Declares module dependencies. A restaurant must have all prerequisite modules enabled to use a dependent module.
        /// CollectionScanner strictly requires OnlineOrdering because orders and collection tokens only exist with online ordering.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Dependencies = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            { CollectionScanner, new[] { OnlineOrdering } }
        };

        /// <summary>
        /// Timestamp marking the introduction of the restaurant module entitlement system.
        /// Restaurants created on or before this timestamp without explicit module records are recognized as legacy restaurants.
        /// Restaurants created after this timestamp must have explicit module records; missing records defaults to DENY.
        /// </summary>
        public static readonly DateTime LegacyCutoffUtc = new DateTime(2026, 11, 4, 12, 0, 0, DateTimeKind.Utc);
    }
}
