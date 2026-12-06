using System.Net.WebSockets;
using System.Text;

namespace ASResoniteRelay.Models.Application;

public class SocketClient(string clientId, WebSocket socket)
{
    public string ClientId { get; set; } = clientId;
    public WebSocket Socket { get; set; } = socket;

    public async void SendMessageAsync(string message, CancellationToken cancelationToken)
    {
        if (Socket.State == WebSocketState.Open)
        {
            byte[] data = Encoding.UTF8.GetBytes(message);
            await Socket.SendAsync(data, WebSocketMessageType.Text, true, cancelationToken);
        }
    }
}
