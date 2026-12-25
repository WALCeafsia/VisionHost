# C++ 跨语言接入

通过 WebSocket 消费 `VisionHost.Service` 的帧流。

## 依赖

推荐 [libwebsockets](https://libwebsockets.org/) 或 [websocketpp](https://github.com/zaphoyd/websocketpp)，帧按小端二进制手动解析。

## 帧解析要点（对应 docs/websocket-protocol.md）

```cpp
// 收到二进制消息 payload 后：
//  int32  camera_id   (offset 0)
//  int64  frame_id    (offset 4)
//  uint64 timestamp   (offset 12)
//  int32  width       (offset 20)
//  int32  height      (offset 24)
//  int32  pf_len      (offset 28)
//  char   pixel_format[pf_len]
//  int32  data_len
//  char   data[data_len]
```

拿到 `data` 后可直接送入 OpenCV（`cv::Mat(height, width, CV_8UC1, data)`）或 TensorRT 推理引擎。

> C++ 侧建议把采集进程与推理进程分离：采集走 C# 服务，C++ 只负责高性能推理，避免在 C++ 里重写一遍相机适配器。
