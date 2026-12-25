using Basler.Pylon;
using VisionHost.Core;

namespace VisionHost.Basler;

/// <summary>
/// Basler pylon 相机适配器。使用条件编译（见 .csproj），
/// 需安装 pylon SDK 并设置 BaslerPylonDir 后启用。
/// </summary>
public sealed class BaslerCameraDevice : ICameraDevice
{
    private readonly CameraDescriptor _descriptor;
    private Camera? _camera;
    private bool _isGrabbing;
    private long _frameId;

    public int CameraId => _descriptor.CameraId;
    public string CameraName => _descriptor.CameraName;
    public string SerialNumber => _descriptor.SerialNumber;
    public bool IsGrabbing => _isGrabbing;
    public bool IsConnected { get; private set; }

    public event Action<int, CameraFrame>? OnFrameReceived;
    public event Action<int, string>? OnError;

    public BaslerCameraDevice(CameraDescriptor descriptor)
    {
        _descriptor = descriptor;
    }

    public bool Open()
    {
        try
        {
            var finder = new CameraFinder();
            foreach (var info in finder.Enumerate())
            {
                if (info[CameraInfoKey.SerialNumber] != SerialNumber) continue;
                _camera = new Camera(info);
                _camera.Open();
                IsConnected = _camera.IsOpen;
                return IsConnected;
            }

            OnError?.Invoke(CameraId, $"未找到 Basler 相机: {SerialNumber}");
            return false;
        }
        catch (Exception ex)
        {
            OnError?.Invoke(CameraId, ex.Message);
            return false;
        }
    }

    public void Close()
    {
        StopGrabbing();
        try { _camera?.Close(); } catch { }
        IsConnected = false;
    }

    public bool StartGrabbing()
    {
        if (_isGrabbing || _camera == null) return _isGrabbing;
        try
        {
            _camera.StreamGrabber.ImageGrabbed += OnImageGrabbed;
            _camera.StreamGrabber.Start(GrabStrategy.OneByOne);
            _isGrabbing = true;
            return true;
        }
        catch (Exception ex)
        {
            OnError?.Invoke(CameraId, ex.Message);
            return false;
        }
    }

    public void StopGrabbing()
    {
        if (!_isGrabbing || _camera == null) return;
        try
        {
            _camera.StreamGrabber.Stop();
            _camera.StreamGrabber.ImageGrabbed -= OnImageGrabbed;
        }
        catch { }
        _isGrabbing = false;
    }

    public bool SetExposureTime(double microseconds)
    {
        try
        {
            _camera!.Parameters[PLCamera.ExposureTimeAbs].SetValue(microseconds);
            return true;
        }
        catch { return false; }
    }

    public bool SetGain(double gain)
    {
        try
        {
            _camera!.Parameters[PLCamera.GainAbs].SetValue(gain);
            return true;
        }
        catch { return false; }
    }

    public bool SetTriggerMode(CameraTriggerMode mode)
    {
        try
        {
            _camera!.Parameters[PLCamera.TriggerMode].SetValue(
                mode == CameraTriggerMode.Off ? PLCamera.TriggerMode.Off : PLCamera.TriggerMode.On);

            if (mode == CameraTriggerMode.Software)
                _camera.Parameters[PLCamera.TriggerSource].SetValue(PLCamera.TriggerSource.Software);
            else if (mode == CameraTriggerMode.Hardware)
                _camera.Parameters[PLCamera.TriggerSource].SetValue(PLCamera.TriggerSource.Line1);

            return true;
        }
        catch { return false; }
    }

    private void OnImageGrabbed(object? sender, ImageGrabbedEventArgs e)
    {
        try
        {
            using IGrabResult result = e.GrabResult;
            if (!result.GrabSucceeded) return;

            // 深拷贝：GrabResult 释放后 PixelData 失效
            var buffer = new byte[result.PayloadSize];
            Array.Copy((byte[])result.PixelData, buffer, buffer.Length);

            OnFrameReceived?.Invoke(CameraId, new CameraFrame
            {
                Data = buffer,
                Width = result.Width,
                Height = result.Height,
                PixelFormat = result.PixelTypeValue.ToString(),
                TimestampUs = result.TimeStamp,
                CameraId = CameraId,
                FrameId = _frameId++,
            });
        }
        catch (Exception ex)
        {
            OnError?.Invoke(CameraId, $"回调异常: {ex.Message}");
        }
    }

    public void Dispose() => Close();
}
