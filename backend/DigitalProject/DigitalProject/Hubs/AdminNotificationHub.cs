using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DigitalProject.Hubs
{
    [Authorize(policy:"CanViewOrders")]
    public class AdminNotificationHub : Hub
    {
        // 推播群組名稱：Hub 加入群組和 Service 推播都要用這個常數，不要手打字串
        public const string AdminGroup = "Admin";

        public override async Task OnConnectedAsync()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminGroup);
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, AdminGroup);
            await base.OnDisconnectedAsync(exception);
        }

    }
}
