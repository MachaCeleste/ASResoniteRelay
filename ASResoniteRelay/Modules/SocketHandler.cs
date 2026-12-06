using System.Net;
using System.Net.WebSockets;
using ASResoniteRelay.Models.Application;

namespace ASResoniteRelay.Modules;

internal class SocketHandler
{
    public static SocketHandler Singleton;

    private HttpListener _listener = new();
    private CancellationTokenSource _cts = new();

    private List<SocketClient> _clients = [];
    private object _clientLock = new();

    private int _port = 23399;

    public SocketHandler(int listenPort = 23399)
    {
        _port = listenPort;
        _listener.Prefixes.Add($"http://localhost:{_port}/");
        _listener.Start();
        Task.Run(StartListeningAsync);
        Console.WriteLine("Starting socket listener");

        Singleton = this;
    }

    private async Task StartListeningAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            var context = await _listener.GetContextAsync();
            if (!context.Request.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                context.Response.Close();
                Console.WriteLine("Bad request received");
                continue;
            }

            _ = HandleWebSocketAsync(context);
        }
    }

    private async Task HandleWebSocketAsync(HttpListenerContext context)
    {
        WebSocketContext wsContext = await context.AcceptWebSocketAsync(null);
        WebSocket socket = wsContext.WebSocket;

        string clientId = string.Empty;
        do
        {
            clientId = Guid.NewGuid().ToString();
        }
        while (string.IsNullOrEmpty(clientId) || _clients.FirstOrDefault(x => x.ClientId == clientId) != null);

        Console.WriteLine($"Client connected: {clientId}");

        var client = new SocketClient(clientId, socket);
        lock (_clientLock) _clients.Add(client);
        var buffer = new byte[10000];

        try
        {
            while (socket.State == WebSocketState.Open && !_cts.IsCancellationRequested)
            {
                using MemoryStream message = new();
                WebSocketReceiveResult result;

                do
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", _cts.Token);
                        break;
                    }

                    message.Write(buffer, 0, result.Count);
                }
                while (!result.EndOfMessage);

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    // TODO handle incoming messages from clients
                }
            }
        }
        finally
        {
            lock (_clientLock) _clients.Remove(client);
            socket.Dispose();
            Console.WriteLine($"Client disconnected: {clientId}");
        }
    }

    public async Task SendClientMessageAsync(string clientId, string message)
    {
        SocketClient? client = _clients.FirstOrDefault(x => x.ClientId == clientId);
        if (client == null)
        {
            Console.WriteLine($"Client not found: {clientId}");
            return;
        }

        Console.WriteLine($"Sending message to client {clientId}");
        client.SendMessageAsync(message, _cts.Token);
    }

    public async Task SendClientsMessageAsync(string message)
    {
        Console.WriteLine($"Sending message to {_clients.Count} clients");
        foreach (var client in _clients)
            client.SendMessageAsync(message, _cts.Token);
    }

    public void Dispose()
    {
        _cts.Cancel();
        _listener.Stop();
        foreach (var client in _clients)
        {
            client.Socket.Dispose();
        }
        _clients.Clear();
    }
}
