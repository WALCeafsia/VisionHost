namespace VisionHost.Core;

/// <summary>
/// Core 模块初始化：注册内置的 Mock 相机适配器。
/// 真实品牌（Hik/Basler/Baumer）的注册入口在各 SDK 适配器项目中。
/// </summary>
public static class CoreModule
{
    private static bool _initialized;

    public static void EnsureInitialized()
    {
        if (_initialized) return;
        CameraFactory.Register(CameraBrand.Mock, d => new MockCameraDevice(d));
        _initialized = true;
    }
}
