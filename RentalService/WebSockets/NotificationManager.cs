using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace RentalService.WebSockets;

public class NotificationManager
{
    private readonly ConcurrentDictionary<
        string,
        ConcurrentDictionary<Guid, WebSocket>
    > _subscribers = new();

    public void Subscribe(
        string resourceId,
        Guid clientId,
        WebSocket socket)
    {
        var clients = _subscribers.GetOrAdd(
            resourceId,
            _ => new ConcurrentDictionary<Guid, WebSocket>());

        clients[clientId] = socket;
    }

    public async Task NotifyAsync(
        int transactionId,
        string resourceId,
        string eventType,
        int remainingCapacity)
    {
        if (!_subscribers.TryGetValue(
            resourceId, out var clients))
            return;

        var message = JsonSerializer.Serialize(new
        {
            transactionId,
            resourceId,
            eventType,
            remainingCapacity
        });

        var bytes = Encoding.UTF8.GetBytes(message);

        foreach (var client in clients)
        {
            if (client.Value.State == WebSocketState.Open)
            {
                await client.Value.SendAsync(
                    new ArraySegment<byte>(bytes),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }
    }

    public void Remove(Guid clientId)
    {
        foreach (var clients in _subscribers.Values)
            clients.TryRemove(clientId, out _);
    }
}