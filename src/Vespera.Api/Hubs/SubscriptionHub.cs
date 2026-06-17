using Microsoft.AspNetCore.SignalR;

namespace Vespera.Api.Hubs
{
    public class SubscriptionHub : Hub
    {
        // Users join a personalized room based on their Id to secure targeted messages
        public async Task JoinUserGroup(string userId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, userId);
        }

        public async Task LeaveUserGroup(string userId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, userId);
        }
    }
}