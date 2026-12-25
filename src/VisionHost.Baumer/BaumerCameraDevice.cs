using BGAPI2;
using VisionHost.Core;

namespace VisionHost.Baumer;

/// <summary>
/// 堡盟 BGAPI 相机适配器。使用条件编译（见 .csproj），
/// 需安装 GAPI SDK 并设置 BaumerGapiDir 后启用。
/// </summary>
public sealed class BaumerCameraDevice : ICameraDevice
{
    private readonly CameraDescriptor _descriptor;
    private BGAPI2.Camera? _camera;
    private bool _isGrabbing;
    private long _frameId;

    public int CameraId => _descriptor.CameraId;
    public string CameraName => _descriptor.CameraName;
    public string SerialNumber => _descriptor.SerialNumber;
    public bool IsGrabbing => _isGrabbing;
    public bool IsConnected { get; private set; }

    public event Action<int, CameraFrame>? OnFrameReceived;
    public event Action<int, string>? OnError;

    public BaumerCameraDevice(CameraDescriptor descriptor)
    {
        _descriptor = descriptor;
    }

    public bool Open()
    {
        try
        {
            var sysList = SystemList.Instance;
            sysList.Refresh();
            foreach (var system in sysList.Systems)
            {
                system.Open();
                foreach (var iface in system.Interfaces)
                {
                    iface.Open();
                    foreach (var dev in iface.Devices)
                    {
                        if (dev.SerialNumber != SerialNumber) continue;
                        _camera = dev;
                        _camera.Open();
                        IsConnected = true;
                        return true;
                    }
                    iface.Close();
                }
                system.Close();
            }

            OnError?.Invoke(CameraId, $"未找到堡盟相机: {SerialNumber}");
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
            _camera.OnNewBufferEvent += OnNewBuffer;
            _camera.Start();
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
            _camera.Stop();
            _camera.OnNewBufferEvent -= OnNewBuffer;
        }
        catch { }
        _isGrabbing = false;
    }

    public bool SetExposureTime(double microseconds)
    {
        try
        {
            _camera!.Parameters["ExposureTime"].Value = microseconds;
            return true;
        }
        catch { return false; }
    }

    public bool SetGain(double gain)
    {
        try
        {
            _camera!.Parameters["Gain"].Value = gain;
            return true;
        }
        catch { return false; }
    }

    public bool SetTriggerMode(CameraTriggerMode mode)
    {
        try
        {
            _camera!.Parameters["TriggerMode"].Value = mode == CameraTriggerMode.Off ? "Off" : "On";
            if (mode == CameraTriggerMode.Software)
                _camera.Parameters["TriggerSource"].Value = "Software";
            else if (mode == CameraTriggerMode.Hardware)
                _camera.Parameters["TriggerSource"].Value = "Line1";
            return true;
        }
        catch { return false; }
    }

    private void OnNewBuffer(object? sender, EventArgs e)
    {
        try
        {
            var buffer = _camera!.Buffers.GetNext();
            if (buffer == null) return;

            // 深拷贝：QueueBuffer 后 MemPtr 失效
            var data = new byte[buffer.SizeFilled];
            Array.Copy(buffer.MemPtr, data, buffer.SizeFilled);
            buffer.QueueBuffer();

            OnFrameReceived?.Invoke(CameraId, new CameraFrame
            {
                Data = data,
                Width = (int)buffer.Width,
                Height = (int)buffer.Height,
                PixelFormat = buffer.PixelFormat,
                TimestampUs = (ulong)buffer.Timestamp,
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
