using System.Net.WebSockets;
using System.Text;

var token = Environment.GetEnvironmentVariable("JWT_TOKEN")
    ?? throw new Exception("JWT_TOKEN is required");

using var ws = new ClientWebSocket();

await ws.ConnectAsync(
    new Uri($"ws://localhost:5161/ws?token={token}"),
    CancellationToken.None);

Console.WriteLine("WebSocket Connected!");

var message = "{\"resourceId\":\"4269-R1\"}";

var bytes = Encoding.UTF8.GetBytes(message);

await ws.SendAsync(
    new ArraySegment<byte>(bytes),
    WebSocketMessageType.Text,
    true,
    CancellationToken.None);

var buffer = new byte[4096];

while (ws.State == WebSocketState.Open)
{
    var result = await ws.ReceiveAsync(
        new ArraySegment<byte>(buffer),
        CancellationToken.None);

    if (result.MessageType == WebSocketMessageType.Close)
        break;

    Console.WriteLine(
        Encoding.UTF8.GetString(buffer, 0, result.Count));
}
