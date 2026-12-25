using MvCameraControl;
using VisionHost.Core;

namespace VisionHost.Hikvision;

/// <summary>海康设备枚举与工厂注册（新版 GenICam API）。</summary>
public static class HikModule
{
    private static bool _initialized;

    /// <summary>注册海康相机构造器。上层初始化时调用一次。</summary>
    public static void EnsureInitialized()
    {
        if (_initialized) return;
        CameraFactory.Register(CameraBrand.Hik, CreateBySerial);
        _initialized = true;
    }

    /// <summary>枚举所有海康设备，返回 (序列号, 自定义名)。</summary>
    public static IReadOnlyList<(string Serial, string Name)> Enumerate()
    {
        var result = new List<(string, string)>();
        List<IDeviceInfo> list = new();
        int ret = DeviceEnumerator.EnumDevices(DeviceTLayerType.MvGigEDevice | DeviceTLayerType.MvUsbDevice, out list);
        if (ret != 0) return result;

        foreach (var info in list)
        {
            result.Add((info.SerialNumber ?? "", info.UserDefinedName ?? info.ModelName ?? ""));
        }

        return result;
    }

    private static ICameraDevice CreateBySerial(CameraDescriptor descriptor)
    {
        List<IDeviceInfo> list = new();
        int ret = DeviceEnumerator.EnumDevices(DeviceTLayerType.MvGigEDevice | DeviceTLayerType.MvUsbDevice, out list);
        if (ret != 0)
            throw new InvalidOperationException($"海康设备枚举失败: 0x{ret:X}");

        foreach (var info in list)
        {
            if (info.SerialNumber == descriptor.SerialNumber)
                return new HikCameraDevice(descriptor, info);
        }

        throw new InvalidOperationException($"未找到海康相机: {descriptor.SerialNumber}");
    }
}
