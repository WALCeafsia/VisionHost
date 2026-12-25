# 架构设计

## 设计目标

1. **品牌无关**：上层算法/业务只依赖 `ICameraDevice`，换品牌只改配置。
2. **跨语言复用**：采集逻辑用 C# 写一遍（跑在官方 native SDK 上，速度 = C++），通过 Headless 服务 + IPC 让 C++/Python/Web 消费，不重复造适配器。
3. **多线程可维护**：采集层用 C# 的 GC + `Task`/`Channel` 生态，规避 C++ 手动内存与 Python GIL 的坑。
4. **可验证**：Mock 相机让无硬件环境也能跑通全链路与 CI。

## 关键决策记录

### 1. 为什么采集核心用 C# 而不是 C++/Python

| 维度 | C++ | C# | Python |
|------|-----|-----|--------|
| 采集吞吐/延迟 | 最快 | ≈C++（官方 SDK 本就是 native 库上的薄封装） | GIL 拖累多相机 |
| 多线程维护 | 手动内存/生命周期 | GC + Task/Channel 最好 | GIL，需多进程 |
| SDK 官方 .NET 封装 | 有 | 有（海康/Basler/堡盟都提供） | 参差 |

海康 `MvCameraControl.Net`、Basler pylon.NET、堡盟 GAPI .NET 都是官方 C++ SDK 之上的托管薄封装，因此 C# 采集性能与 C++ 持平，同时多线程维护性最佳。

### 2. 为什么工厂用「注册表」而不是硬编码 switch

文章里的 `switch (brand)` 会强制 Core 引用所有三家 SDK。一旦本机缺某家 SDK，整个 Core 都编译不过。

改用注册表：各适配器项目自己 `CameraFactory.Register(...)`，Core 不依赖任何 SDK。缺 Basler 时，海康照常编译运行——这也是「可复用」的前提。

### 3. 跨语言复用的边界

```
C# 采集核心（唯一实现）
      │  Headless 服务 (WebSocket)
      ├──→ C++ 消费（TensorRT 推理）
      ├──→ Python 消费（YOLO / 训练）
      └──→ Web/Electron 消费（浏览器显示）
```

复用靠 **IPC 契约**（二进制帧 + JSON 控制），而不是把适配器重写三遍。

### 4. 帧数据不绑定图像库

`CameraFrame.Data` 是 `byte[]`，携带 `PixelFormat` 字符串。上层用 OpenCV/EmguCV/Halcon 时自行转换，采集层保持零图像库依赖。
