using System;

namespace Vespera.Core.Entities
{
    public class TransactionLedger
    {
        // Atomic invoice confirmation marker
        public Guid Id { get; set; }

        // Maps to the target plan record
        public Guid SubscriptionId { get; set; }
        public UserSubscription? Subscription { get; set; }

        // Net monetary flow value using decimal to prevent rounding discrepancies
        public decimal Amount { get; set; }

        // Exact instant of invoice processing
        public DateTime Timestamp { get; set; }
    }
}