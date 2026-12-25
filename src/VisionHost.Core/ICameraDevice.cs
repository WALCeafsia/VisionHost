namespace VisionHost.Core;

/// <summary>
/// 统一相机接口。上层只依赖此接口采集图像，不感知底层是哪家 SDK。
///
/// <para>设计约束（沿用统一封装的最佳实践）：</para>
/// <list type="bullet">
/// <item>帧数据统一用 <see cref="byte"/>[]，不绑定任何图像库（Mat/HImage 由上层自行转换）。</item>
/// <item>事件回调在 SDK 内部线程触发，订阅者必须快速返回或自行入队解耦。</item>
/// <item>实现类须保证 <see cref="CameraFrame.Data"/> 为深拷贝，不持有 SDK 内部缓冲。</item>
/// </list>
/// </summary>
public interface ICameraDevice : IDisposable
{
    int CameraId { get; }
    string CameraName { get; }
    string SerialNumber { get; }
    bool IsGrabbing { get; }
    bool IsConnected { get; }

    bool Open();
    void Close();
    bool StartGrabbing();
    void StopGrabbing();

    bool SetExposureTime(double microseconds);
    bool SetGain(double gain);
    bool SetTriggerMode(CameraTriggerMode mode);

    /// <summary>新帧到达（SDK 线程触发）。</summary>
    event Action<int, CameraFrame>? OnFrameReceived;

    /// <summary>错误上报。</summary>
    event Action<int, string>? OnError;
}
