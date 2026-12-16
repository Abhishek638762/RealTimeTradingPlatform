using Microsoft.AspNetCore.SignalR;

namespace RealTimeTradingPlatform.Hubs
{
    public class PriceHub: Hub
    {
        public async Task SendPrice(object price)
        {
            await Clients.All.SendAsync("ReceivePrice", price);
        }


    }
}
