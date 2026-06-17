using System;
using System.Collections.Generic;
using System.Text;

namespace Vespera.Core.Entities
{
    public class AppUser
    {
        // Handled via ASP.NET Core Identity GUID maps
        public string Id { get; set; } = string.Empty;

        // Primary contact parameter
        public string Email { get; set; } = string.Empty;

        // Maps directly to the Stripe customer object node
        public string StripeCustomerId { get; set; } = string.Empty;

        // Navigation property for clean architecture tracking
        public ICollection<UserSubscription> Subscriptions { get; set; } = new List<UserSubscription>();
    }
}