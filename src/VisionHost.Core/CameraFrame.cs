namespace VisionHost.Core;

/// <summary>
/// 统一的图像帧。适配器在回调中深拷贝底层内存后填充，
/// 上层拿到的 <see cref="Data"/> 是独立数组，不依赖任何 SDK 内部缓冲区。
/// </summary>
public sealed class CameraFrame
{
    /// <summary>图像数据（已在适配器内深拷贝）。</summary>
    public byte[] Data { get; init; } = Array.Empty<byte>();

    /// <summary>图像宽度（像素）。</summary>
    public int Width { get; init; }

    /// <summary>图像高度（像素）。</summary>
    public int Height { get; init; }

    /// <summary>
    /// 像素格式标识，如 "Mono8"、"BayerRG8"、"RGB8"。
    /// 由适配器从 SDK 映射为通用字符串，上层据此决定如何转 Mat/HImage。
    /// </summary>
    public string PixelFormat { get; init; } = "Mono8";

    /// <summary>帧时间戳（微秒）。</summary>
    public ulong TimestampUs { get; init; }

    /// <summary>来源相机 ID（与 <see cref="ICameraDevice.CameraId"/> 一致）。</summary>
    public int CameraId { get; init; }

    /// <summary>单调递增的帧序号，用于上层检测丢帧。</summary>
    public long FrameId { get; init; }
}
