using System.Diagnostics;

namespace VisionHost.Core;

/// <summary>
/// 模拟相机：生成随帧号移动的灰度测试图，用于无硬件环境下跑通整条
/// 采集→回调→处理流水线，以及 CI 验证。行为对齐 <see cref="ICameraDevice"/>。
/// </summary>
public sealed class MockCameraDevice : ICameraDevice
{
    private readonly CameraDescriptor _descriptor;
    private readonly int _fps;
    private CancellationTokenSource? _cts;
    private Task? _loopTask;
    private long _frameId;
    private bool _isGrabbing;

    public int CameraId => _descriptor.CameraId;
    public string CameraName => _descriptor.CameraName;
    public string SerialNumber => _descriptor.SerialNumber;
    public bool IsGrabbing => _isGrabbing;
    public bool IsConnected { get; private set; }

    public event Action<int, CameraFrame>? OnFrameReceived;
    public event Action<int, string>? OnError;

    public MockCameraDevice(CameraDescriptor descriptor, int fps = 30)
    {
        _descriptor = descriptor;
        _fps = fps;
    }

    public bool Open()
    {
        IsConnected = true;
        return true;
    }

    public void Close()
    {
        StopGrabbing();
        IsConnected = false;
    }

    public bool StartGrabbing()
    {
        if (_isGrabbing) return true;
        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => GrabLoop(_cts.Token));
        _isGrabbing = true;
        return true;
    }

    public void StopGrabbing()
    {
        if (!_isGrabbing) return;
        _cts?.Cancel();
        try { _loopTask?.Wait(TimeSpan.FromSeconds(2)); } catch { /* 忽略等待异常 */ }
        _isGrabbing = false;
    }

    public bool SetExposureTime(double microseconds) => true;

    public bool SetGain(double gain) => true;

    public bool SetTriggerMode(CameraTriggerMode mode) => true;

    private void GrabLoop(CancellationToken token)
    {
        const int width = 640, height = 480;
        var period = TimeSpan.FromSeconds(1.0 / _fps);
        var sw = Stopwatch.StartNew();
        long nextTick = 0;

        while (!token.IsCancellationRequested)
        {
            if (sw.ElapsedTicks < nextTick)
            {
                Thread.SpinWait(50);
                continue;
            }

            nextTick = sw.ElapsedTicks + (long)(period.TotalSeconds * Stopwatch.Frequency);
            var frame = BuildFrame(width, height, CameraId, _frameId++);
            OnFrameReceived?.Invoke(CameraId, frame);
        }
    }

    /// <summary>生成一张 8bit 灰度测试图：一个随帧号移动的亮条 + 均匀背景。</summary>
    private static CameraFrame BuildFrame(int width, int height, int cameraId, long frameId)
    {
        var data = new byte[width * height];
        int barX = (int)(frameId % width);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // 背景灰 40，移动亮条白 220，边缘留渐变便于肉眼观察运动
                int v = 40;
                int d = x - barX;
                if (d >= 0 && d < 24)
                    v = 220;
                else if (d >= -8 && d < 0)
                    v = 120;
                data[y * width + x] = (byte)v;
            }
        }

        return new CameraFrame
        {
            Data = data,
            Width = width,
            Height = height,
            PixelFormat = "Mono8",
            TimestampUs = (ulong)(Stopwatch.GetTimestamp() * 1_000_000L / Stopwatch.Frequency),
            CameraId = cameraId,
            FrameId = frameId,
        };
    }

    public void Dispose() => Close();
}
