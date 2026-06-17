using System;
using System.Collections.Generic;

namespace Vespera.Core.Entities
{
    public class Application
    {
        // System application identifier
        public Guid Id { get; set; }

        // App name displayed to users (e.g., DevMetrics, CloudStore)
        public string Name { get; set; } = string.Empty;

        // For charting/reporting (e.g., DevTools, AI Tools)
        public string Category { get; set; } = string.Empty;

        // Navigation property
        public ICollection<UserSubscription> Subscriptions { get; set; } = new List<UserSubscription>();
    }
}