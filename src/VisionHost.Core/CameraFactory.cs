using System.Collections.Concurrent;

namespace VisionHost.Core;

/// <summary>
/// 相机工厂。采用「注册表」模式而非硬编码 switch：
/// 各 SDK 适配器程序集在加载时调用 <see cref="Register"/> 注册自己的构造器，
/// 这样 Core 不依赖任何具体 SDK，缺少某家 SDK 时其余品牌仍可正常编译与运行。
/// </summary>
public static class CameraFactory
{
    private static readonly ConcurrentDictionary<CameraBrand, Func<CameraDescriptor, ICameraDevice>>
        Creators = new();

    /// <summary>注册一个品牌的相机构造器（幂等，重复注册会覆盖）。</summary>
    public static void Register(CameraBrand brand, Func<CameraDescriptor, ICameraDevice> creator)
    {
        Creators[brand] = creator ?? throw new ArgumentNullException(nameof(creator));
    }

    /// <summary>按描述符创建相机实例。</summary>
    public static ICameraDevice Create(CameraDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        if (!Creators.TryGetValue(descriptor.Brand, out var creator))
        {
            throw new InvalidOperationException(
                $"未注册品牌 {descriptor.Brand} 的适配器。请确认已引用对应 SDK 项目并调用 CameraFactory.Register。");
        }

        return creator(descriptor);
    }

    /// <summary>查询某品牌是否已注册。</summary>
    public static bool IsRegistered(CameraBrand brand) => Creators.ContainsKey(brand);
}
