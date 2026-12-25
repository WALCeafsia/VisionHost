namespace VisionHost.Core;

/// <summary>
/// 相机触发模式。
/// </summary>
public enum CameraTriggerMode
{
    /// <summary>连续采集（自由运行）。</summary>
    Off,

    /// <summary>软触发（软件下发触发指令）。</summary>
    Software,

    /// <summary>硬触发（外部硬件信号，如光电/编码器）。</summary>
    Hardware,
}

/// <summary>
/// 相机品牌。工厂按此枚举分发到对应 SDK 适配器。
/// </summary>
public enum CameraBrand
{
    Hik,
    Basler,
    Baumer,
    Mock,
}
