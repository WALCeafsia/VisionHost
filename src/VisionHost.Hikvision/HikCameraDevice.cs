using MvCameraControl;
using VisionHost.Core;

namespace VisionHost.Hikvision;

/// <summary>
/// 海康 MVS 相机适配器（新版 GenICam API，包 MvCameraControl.Net 1.1.0）。
/// 实现统一接口 <see cref="ICameraDevice"/>，回调内深拷贝图像数据。
/// </summary>
public sealed class HikCameraDevice : ICameraDevice
{
    private readonly CameraDescriptor _descriptor;
    private readonly IDevice _device;
    private long _frameId;
    private bool _isGrabbing;

    public int CameraId => _descriptor.CameraId;
    public string CameraName => _descriptor.CameraName;
    public string SerialNumber => _descriptor.SerialNumber;
    public bool IsGrabbing => _isGrabbing;
    public bool IsConnected { get; private set; }

    public event Action<int, CameraFrame>? OnFrameReceived;
    public event Action<int, string>? OnError;

    public HikCameraDevice(CameraDescriptor descriptor, IDeviceInfo deviceInfo)
    {
        _descriptor = descriptor;
        _device = DeviceFactory.CreateDevice(deviceInfo);
    }

    public bool Open()
    {
        try
        {
            int ret = _device.Open();
            if (ret != 0)
            {
                OnError?.Invoke(CameraId, $"打开失败: 0x{ret:X}");
                return false;
            }

            IsConnected = true;
            return true;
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
        try { _device.Close(); } catch { }
        IsConnected = false;
    }

    public bool StartGrabbing()
    {
        if (_isGrabbing) return true;

        try
        {
            _device.StreamGrabber.FrameGrabedEvent += OnFrameGrabed;
            int ret = _device.StreamGrabber.StartGrabbing();
            if (ret != 0)
            {
                _device.StreamGrabber.FrameGrabedEvent -= OnFrameGrabed;
                OnError?.Invoke(CameraId, $"开始采集失败: 0x{ret:X}");
                return false;
            }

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
        if (!_isGrabbing) return;
        try
        {
            _device.StreamGrabber.StopGrabbing();
            _device.StreamGrabber.FrameGrabedEvent -= OnFrameGrabed;
        }
        catch { }
        _isGrabbing = false;
    }

    public bool SetExposureTime(double microseconds) =>
        _device.Parameters.SetFloatValue("ExposureTime", (float)microseconds) == 0;

    public bool SetGain(double gain) =>
        _device.Parameters.SetFloatValue("Gain", (float)gain) == 0;

    public bool SetTriggerMode(CameraTriggerMode mode)
    {
        // 海康触发模式须在停流状态下修改
        bool wasGrabbing = _isGrabbing;
        if (wasGrabbing) StopGrabbing();

        int ret = _device.Parameters.SetEnumValueByString("TriggerMode",
            mode == CameraTriggerMode.Off ? "Off" : "On");

        if (ret == 0 && mode != CameraTriggerMode.Off)
        {
            string source = mode == CameraTriggerMode.Software ? "Software" : "Line1";
            ret = _device.Parameters.SetEnumValueByString("TriggerSource", source);
        }

        if (wasGrabbing) StartGrabbing();
        return ret == 0;
    }

    private void OnFrameGrabed(object? sender, FrameGrabbedEventArgs e)
    {
        try
        {
            var image = e.FrameOut.Image;
            // 深拷贝：FrameOut 回收后 PixelData 失效
            var data = image.PixelData;
            var buffer = new byte[data.Length];
            Array.Copy(data, buffer, data.Length);

            OnFrameReceived?.Invoke(CameraId, new CameraFrame
            {
                Data = buffer,
                Width = (int)image.Width,
                Height = (int)image.Height,
                PixelFormat = MapPixelFormat(image.PixelType),
                TimestampUs = e.FrameOut.DevTimeStamp,
                CameraId = CameraId,
                FrameId = _frameId++,
            });
        }
        catch (Exception ex)
        {
            OnError?.Invoke(CameraId, $"回调异常: {ex.Message}");
        }
    }

    private static string MapPixelFormat(MvGvspPixelType type) => type switch
    {
        MvGvspPixelType.PixelType_Gvsp_Mono8 => "Mono8",
        MvGvspPixelType.PixelType_Gvsp_RGB8_Packed => "RGB8",
        MvGvspPixelType.PixelType_Gvsp_BGR8_Packed => "BGR8",
        MvGvspPixelType.PixelType_Gvsp_BayerRG8 => "BayerRG8",
        MvGvspPixelType.PixelType_Gvsp_BayerGR8 => "BayerGR8",
        MvGvspPixelType.PixelType_Gvsp_BayerGB8 => "BayerGB8",
        MvGvspPixelType.PixelType_Gvsp_BayerBG8 => "BayerBG8",
        _ => type.ToString(),
    };

    public void Dispose() => Close();
}
