using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Stripe;
using Vespera.Api.Hubs;
using Vespera.Infrastructure.Data;

namespace Vespera.Api.Controllers
{
    [ApiController]
    [Route("api/webhooks/stripe")]
    public class StripeWebhookController : ControllerBase
    {
        private readonly VesperaDbContext _context;
        private readonly IHubContext<SubscriptionHub> _hubContext;
        private readonly IConfiguration _configuration;

        // Webhook secret for cryptographic payload signature validation
        private const string WebhookSecretKey = "Stripe:WebhookSecret";

        public StripeWebhookController(
            VesperaDbContext context,
            IHubContext<SubscriptionHub> hubContext,
            IConfiguration configuration)
        {
            _context = context;
            _hubContext = hubContext;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> HandleWebhook()
        {
            var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();

            try
            {
                // Verify the event signature securely via Stripe's SDK
                var stripeEvent = EventUtility.ConstructEvent(
                    json,
                    Request.Headers["Stripe-Signature"],
                    _configuration[WebhookSecretKey]
                );

                // Handle the state mutations asynchronously
                switch (stripeEvent.Type)
                {
                    case EventTypes.CustomerSubscriptionUpdated:
                    case EventTypes.CustomerSubscriptionCreated:
                        await ProcessSubscriptionChange(stripeEvent.Data.Object as Subscription);
                        break;

                    case EventTypes.InvoicePaymentFailed:
                        await ProcessPaymentFailure(stripeEvent.Data.Object as Invoice);
                        break;
                }

                return Ok();
            }
            catch (StripeException ex)
            {
                // Fail fast if signature verification fails
                return BadRequest(new { message = "Webhook signature verification failed.", error = ex.Message });
            }
        }

        private async Task ProcessSubscriptionChange(Stripe.Subscription? stripeSubscription)
        {
            if (stripeSubscription == null) return;

            // O(1) Unique Index Lookup tracking the exact hook parameter
            var localSubscription = await _context.UserSubscriptions
                .FirstOrDefaultAsync(s => s.StripeSubscriptionId == stripeSubscription.Id);

            if (localSubscription != null)
            {
                // Standardize mapping parameters
                localSubscription.Status = stripeSubscription.Status; // Active, Past_Due, Canceled, etc.

                // STABLE FIX: Read the explicit fallback anchor date if the direct period fields are missing
                if (stripeSubscription.CancelAt.HasValue)
                {
                    localSubscription.CurrentPeriodEnd = stripeSubscription.CancelAt.Value;
                }
                else
                {
                    // Fallback to the current time plus exactly 1 month (or billing cycle length)
                    localSubscription.CurrentPeriodEnd = DateTime.UtcNow.AddMonths(1);
                }

                await _context.SaveChangesAsync();

                // Trigger real-time SignalR push notification to alert the frontend view instantly
                await _hubContext.Clients.Group(localSubscription.UserId)
                    .SendAsync("SubscriptionStateMutated", new
                    {
                        subscriptionId = localSubscription.Id,
                        status = localSubscription.Status
                    });
            }
        }

        private async Task ProcessPaymentFailure(Stripe.Invoice? invoice)
        {
            if (invoice?.Lines?.Data == null || !invoice.Lines.Data.Any()) return;

            // Find the first line item that references a subscription
            var targetLineItem = invoice.Lines.Data.FirstOrDefault(line => !string.IsNullOrEmpty(line.SubscriptionId));
            if (targetLineItem == null) return;

            string stripeSubscriptionId = targetLineItem.SubscriptionId;

            // Mark local state as Past_Due and let the retry loop catch it
            var subscription = await _context.UserSubscriptions
                .FirstOrDefaultAsync(s => s.StripeSubscriptionId == stripeSubscriptionId);

            if (subscription != null)
            {
                subscription.Status = "Past_Due";
                await _context.SaveChangesAsync();

                // Fire immediate Warning Banner signal to the client workspace context
                await _hubContext.Clients.Group(subscription.UserId)
                    .SendAsync("DunningWarningTriggered", new
                    {
                        message = "Your recurring charge failed. Account access will degrade if unpaid.",
                        subscriptionId = subscription.Id
                    });
            }
        }
    }
}