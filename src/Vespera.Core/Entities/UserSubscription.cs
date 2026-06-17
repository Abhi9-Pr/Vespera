using System;
using System.Collections.Generic;

namespace Vespera.Core.Entities
{
    public class UserSubscription
    {
        // Internal subscription entity link
        public Guid Id { get; set; }

        // Cascade reference to AppUser.Id
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }

        // Links to Application.Id
        public Guid ApplicationId { get; set; }
        public Application? Application { get; set; }

        // The explicit hook for incoming webhook lookup optimization
        public string StripeSubscriptionId { get; set; } = string.Empty;

        // System state tracker: Active, Past_Due, Active_Canceling, Canceled
        public string Status { get; set; } = string.Empty;

        // Baseline pricing denominator used to calculate real-time analytics
        public decimal MonthlyCost { get; set; }

        // Tracking expiration time windows
        public DateTime CurrentPeriodEnd { get; set; }

        // Navigation property for financial audits
        public ICollection<TransactionLedger> Transactions { get; set; } = new List<TransactionLedger>();
    }
}