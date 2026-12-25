namespace VisionHost.Core;

/// <summary>
/// 相机实例描述符，由配置层（JSON/数据库）映射而来，用于创建具体相机。
/// </summary>
public sealed class CameraDescriptor
{
    public int CameraId { get; init; }
    public string CameraName { get; init; } = string.Empty;
    public CameraBrand Brand { get; init; }
    public string SerialNumber { get; init; } = string.Empty;
}
