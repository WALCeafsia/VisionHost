using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using VisionHost.Core;

namespace VisionHost.Service;

/// <summary>
/// 相机管理器：加载配置、创建相机、向所有已连接客户端广播帧。
/// </summary>
public sealed class CameraManager : IDisposable
{
    private readonly List<ICameraDevice> _cameras = new();
    private readonly ConcurrentDictionary<int, ICameraDevice> _byId = new();
    private readonly ConcurrentBag<WebSocket> _clients = new();

    public IReadOnlyList<ICameraDevice> Cameras => _cameras;

    /// <summary>初始化：从配置创建所有相机并启动采集。</summary>
    public void Initialize(IEnumerable<CameraDescriptor> descriptors)
    {
        foreach (var d in descriptors)
        {
            var cam = CameraFactory.Create(d);
            cam.OnFrameReceived += Broadcast;
            cam.OnError += (id, msg) => Console.Error.WriteLine($"[CAM{id}] {msg}");
            cam.Open();
            cam.StartGrabbing();
            _cameras.Add(cam);
            _byId[d.CameraId] = cam;
        }
    }

    public void AddClient(WebSocket ws) => _clients.Add(ws);

    public void RemoveClient(WebSocket ws)
    {
        // ConcurrentBag 不支持直接 Remove，重建
        var list = _clients.ToArray().Where(c => c != ws).ToArray();
        _clients.Clear();
        foreach (var c in list) _clients.Add(c);
    }

    private void Broadcast(int cameraId, CameraFrame frame)
    {
        var payload = FrameCodec.Encode(frame);
        foreach (var ws in _clients)
        {
            if (ws.State != WebSocketState.Open) continue;
            _ = ws.SendAsync(payload, WebSocketMessageType.Binary, true, CancellationToken.None);
        }
    }

    public bool Execute(ControlMessage msg)
    {
        if (msg.CameraId is not int id || !_byId.TryGetValue(id, out var cam))
            return false;

        return msg.Command switch
        {
            "start" => cam.StartGrabbing(),
            "stop" => Stop(cam),
            "set_exposure" when msg.ExposureUs is double e => cam.SetExposureTime(e),
            "set_gain" when msg.Gain is double g => cam.SetGain(g),
            "set_trigger" => cam.SetTriggerMode(ParseTrigger(msg.TriggerMode)),
            _ => false,
        };
    }

    private static bool Stop(ICameraDevice cam)
    {
        cam.StopGrabbing();
        return true;
    }

    private static CameraTriggerMode ParseTrigger(string? s) => s switch
    {
        "software" => CameraTriggerMode.Software,
        "hardware" => CameraTriggerMode.Hardware,
        _ => CameraTriggerMode.Off,
    };

    public void Dispose()
    {
        foreach (var cam in _cameras) cam.Dispose();
        _cameras.Clear();
        _byId.Clear();
    }
}
