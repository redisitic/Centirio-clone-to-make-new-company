using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace ShipmentAPI.Services
{
    public interface IShipmentWebSocketManager
    {
        void AddWebSocket(WebSocket webSocket);
        void RemoveWebSocket(WebSocket webSocket);
        Task BroadcastAsync(object data, string type);
    }

    public class ShipmentWebSocketManager : IShipmentWebSocketManager
    {
        private readonly List<WebSocket> _webSockets = new();
        private readonly object _lock = new();

        public void AddWebSocket(WebSocket webSocket)
        {
            lock (_lock)
            {
                _webSockets.Add(webSocket);
            }
        }

        public void RemoveWebSocket(WebSocket webSocket)
        {
            lock (_lock)
            {
                _webSockets.Remove(webSocket);
            }
        }

        public async Task BroadcastAsync(object data, string type)
        {
            var message = JsonSerializer.Serialize(new { type, data });
            var messageBytes = Encoding.UTF8.GetBytes(message);
            var segment = new ArraySegment<byte>(messageBytes);

            List<WebSocket> toRemove = new();

            lock (_lock)
            {
                foreach (var ws in _webSockets)
                {
                    if (ws.State == WebSocketState.Open)
                    {
                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                await ws.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
                            }
                            catch
                            {
                                toRemove.Add(ws);
                            }
                        });
                    }
                    else
                    {
                        toRemove.Add(ws);
                    }
                }

                foreach (var ws in toRemove)
                {
                    _webSockets.Remove(ws);
                }
            }
        }
    }
}