# VisionHost

跨品牌工业相机的**通用视觉上位机模组**——把「采集层」从「品牌 SDK 差异」中解放出来。

> 灵感与接口设计源自《C# 实现多品牌工业相机统一接口封装》。本项目把其中的思想工程化：接口抽象 → 品牌适配器 → 工厂创建，并扩展为**跨语言（C#/C++/Python）+ 多前端（WPF/Qt/WinForms/Web/Electron）可复用**的采集核心。

## 核心思想

上层业务只关心「采集一帧图」，不关心底层是海康、Basler 还是堡盟。

```
┌─────────────────────────────────────────────────┐
│  上层业务 / 算法（YOLO、测量、检测…）             │
├─────────────────────────────────────────────────┤
│  统一接口  ICameraDevice                         │
│  帧数据    CameraFrame (byte[])  ← 不绑定图像库   │
├──────────────┬──────────────┬───────────────────┤
│ HikCameraDevice│BaslerCameraDevice│BaumerCameraDevice│
│  (MVS SDK)    │  (pylon SDK)    │  (BGAPI SDK)     │
└──────────────┴──────────────┴───────────────────┘
```

## 架构分层

| 层 | 项目 | 说明 |
|----|------|------|
| **采集核心** | `VisionHost.Core` | `ICameraDevice` 接口、`CameraFrame`、`CameraFactory` 注册表、Mock 相机 |
| **品牌适配器** | `VisionHost.Hikvision` | 海康 MVS（NuGet `MvCameraControl.Net`，**开箱可编译**） |
| | `VisionHost.Basler` | Basler pylon（条件编译，需装 pylon SDK） |
| | `VisionHost.Baumer` | 堡盟 BGAPI（条件编译，需装 GAPI SDK） |
| **Headless 服务** | `VisionHost.Service` | WebSocket 服务，向 C++/Python/Web 暴露帧流与控制 |
| **参考上位机** | `VisionHost.App.Wpf` | WPF 实时显示 + 参数设置（Mock 相机即可跑） |

## 快速开始

### 环境要求
- .NET 8 SDK
- （可选）海康 MVS 运行时，用于真实相机

### 跑 WPF 上位机（无需硬件）

```bash
cd src/VisionHost.App.Wpf
dotnet run
```

默认挂载一个 **Mock 相机**，生成移动的灰度测试图，直接看实时画面。

### 跑 Headless 服务（跨语言接入）

```bash
cd src/VisionHost.Service
dotnet run
# 监听 http://0.0.0.0:5000，健康检查：
curl http://localhost:5000/health
```

WebSocket 端点 `/ws`，帧为二进制协议，控制为 JSON，详见 [docs/websocket-protocol.md](docs/websocket-protocol.md)。

### 接入真实相机

```csharp
using VisionHost.Core;
using VisionHost.Hikvision;

CoreModule.EnsureInitialized();
HikModule.EnsureInitialized();

var cam = CameraFactory.Create(new CameraDescriptor
{
    CameraId = 0,
    CameraName = "CAM01",
    Brand = CameraBrand.Hik,
    SerialNumber = "你的序列号",
});
cam.OnFrameReceived += (id, frame) => Console.WriteLine($"{frame.Width}x{frame.Height}");
cam.Open();
cam.StartGrabbing();
```

## 统一接口速览

```csharp
public interface ICameraDevice : IDisposable
{
    bool Open();
    void Close();
    bool StartGrabbing();
    void StopGrabbing();
    bool SetExposureTime(double us);
    bool SetGain(double gain);
    bool SetTriggerMode(CameraTriggerMode mode);
    event Action<int, CameraFrame> OnFrameReceived;
    event Action<int, string> OnError;
}
```

`CameraFrame` 携带 `byte[] Data` + 宽高 + `PixelFormat` + 时间戳 + 帧号，**不绑定 Mat/HImage**，上层自行转换。

## 避坑要点（已在代码中落实）

1. **序列号精确匹配**——多台同品牌相机枚举顺序会变，绝不按索引取。
2. **回调线程解耦**——`OnFrameReceived` 在 SDK 线程触发，上层须入队或快速返回。
3. **帧数据深拷贝**——三家 SDK 底层缓冲生命周期不同，适配器内统一 `byte[]` 拷贝。
4. **触发模式枚举映射**——海康 `1` / Basler `On` / 堡盟 `"On"` 各自映射。
5. **Dispose 顺序**——`StopGrabbing → Close`，每步 try/catch 防中间异常跳过。
6. **SetTriggerMode 先停流再启流**——三家 SDK 都要求停流改参数。

## 目录结构

```
VisionHost/
├── src/
│   ├── VisionHost.Core/          # 采集核心（接口+工厂+Mock）
│   ├── VisionHost.Hikvision/     # 海康适配器
│   ├── VisionHost.Basler/        # Basler 适配器（条件编译）
│   ├── VisionHost.Baumer/        # 堡盟适配器（条件编译）
│   ├── VisionHost.Service/       # Headless WebSocket 服务
│   └── VisionHost.App.Wpf/       # WPF 参考上位机
├── frontends/                    # 多前端接入规范（qt/winforms/web）
├── bindings/                     # C++/Python 跨语言接入示例
└── docs/                         # 架构与协议文档
```

## License

MIT
