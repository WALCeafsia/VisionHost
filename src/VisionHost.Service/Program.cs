using System.Net.WebSockets;
using System.Text;
using VisionHost.Core;
using VisionHost.Hikvision;
using VisionHost.Service;

// 注册已安装的 SDK 适配器；Basler/Baumer 需装 SDK 后在此按需加入
CoreModule.EnsureInitialized();
HikModule.EnsureInitialized();

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://0.0.0.0:5000");

var app = builder.Build();

app.UseWebSockets();

// 相机配置：MVP 默认给一个 Mock 相机，便于无硬件直接联调；
// 真实相机配置见 README「配置」一节（可由 appsettings.json 驱动）。
var descriptors = new List<CameraDescriptor>
{
    new() { CameraId = 0, CameraName = "MockCam", Brand = CameraBrand.Mock, SerialNumber = "MOCK-001" },
};

var manager = new CameraManager();
manager.Initialize(descriptors);

app.MapGet("/health", () => Results.Ok(new { status = "ok", cameras = manager.Cameras.Count }));

app.Map("/ws", async (HttpContext ctx) =>
{
    if (!ctx.WebSockets.IsWebSocketRequest)
    {
        ctx.Response.StatusCode = 400;
        return;
    }

    using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
    manager.AddClient(ws);
    Console.WriteLine("client connected");

    var buffer = new byte[1024 * 16];
    try
    {
        while (ws.State == WebSocketState.Open)
        {
            var result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close) break;
            if (result.MessageType != WebSocketMessageType.Text) continue;

            var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
            var msg = JsonProtocol.Deserialize<ControlMessage>(json);
            if (msg != null)
            {
                bool ok = manager.Execute(msg);
                var resp = Encoding.UTF8.GetBytes(JsonProtocol.Serialize(new { ok, msg.Command }));
                await ws.SendAsync(resp, WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
    }
    finally
    {
        manager.RemoveClient(ws);
        Console.WriteLine("client disconnected");
    }
});

app.Run();
