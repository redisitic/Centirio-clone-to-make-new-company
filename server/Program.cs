using ShipmentAPI.Services;
using System.Net.WebSockets;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddSingleton<IShipmentService, ShipmentService>();
builder.Services.AddSingleton<IShipmentWebSocketManager, ShipmentWebSocketManager>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

var app = builder.Build();

app.UseCors("AllowAll");
app.UseWebSockets();
app.UseAuthorization();
app.MapControllers();

// WebSocket endpoint for real-time updates
app.Map("/ws", async (HttpContext context) =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        var webSocketManager = context.RequestServices.GetRequiredService<IShipmentWebSocketManager>();
        var shipmentService = context.RequestServices.GetRequiredService<IShipmentService>();
        await HandleWebSocketAsync(webSocket, webSocketManager, shipmentService);
    }
    else
    {
        context.Response.StatusCode = 400;
    }
});

async Task HandleWebSocketAsync(WebSocket webSocket, IShipmentWebSocketManager webSocketManager, IShipmentService shipmentService)
{
    webSocketManager.AddWebSocket(webSocket);

    var buffer = new byte[1024 * 4];

    try
    {
        // Send initial data
        var shipments = shipmentService.GetAllShipments();
        var message = System.Text.Json.JsonSerializer.Serialize(new { type = "shipments", data = shipments });
        var messageBytes = System.Text.Encoding.UTF8.GetBytes(message);
        await webSocket.SendAsync(new ArraySegment<byte>(messageBytes), WebSocketMessageType.Text, true, CancellationToken.None);

        while (webSocket.State == WebSocketState.Open)
        {
            try
            {
                var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }
            }
            catch (WebSocketException)
            {
                // Connection closed abruptly
                break;
            }
        }
    }
    catch (Exception)
    {
        // Handle any other exceptions
    }
    finally
    {
        webSocketManager.RemoveWebSocket(webSocket);
        if (webSocket.State == WebSocketState.Open)
        {
            await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
        }
    }
}

Console.WriteLine("API is running on:");
Console.WriteLine("http://localhost:5000");
Console.WriteLine("WebSocket endpoint: ws://localhost:5000/ws");
Console.WriteLine("Press Ctrl+C to stop");

app.Run();