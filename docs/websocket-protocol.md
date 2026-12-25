# WebSocket 帧与控制协议

Headless 服务 `VisionHost.Service` 通过 WebSocket 向任意语言客户端（C++/Python/Web/Electron）暴露采集能力。

## 端点

| 端点 | 协议 | 说明 |
|------|------|------|
| `/health` | HTTP GET | 健康检查，返回 `{"status":"ok","cameras":N}` |
| `/ws` | WebSocket | 帧流（下行二进制）+ 控制（上行文本 JSON） |

## 二进制帧协议（服务端 → 客户端，小端）

```
偏移  类型      字段
0     int32     CameraId
4     int64     FrameId（单调递增，用于丢帧检测）
12    uint64    TimestampUs
20    int32     Width
24    int32     Height
28    int32     PixelFormatLen
32    bytes     PixelFormat（UTF8，如 "Mono8"）
32+N  int32     DataLen
36+N  bytes     Data（原始像素，Mono8 为 1 字节/像素）
```

## JSON 控制协议（客户端 → 服务端）

```json
{ "command": "set_exposure", "cameraId": 0, "exposureUs": 5000 }
{ "command": "set_gain",     "cameraId": 0, "gain": 5.0 }
{ "command": "set_trigger",  "cameraId": 0, "triggerMode": "software" }
{ "command": "start",        "cameraId": 0 }
{ "command": "stop",         "cameraId": 0 }
```

`triggerMode` 取值：`off` / `software` / `hardware`。

服务端对每条控制消息回一条文本确认：`{"ok":true,"command":"set_exposure"}`。

## 客户端接入示例

- Python：见 `bindings/python/`
- C++：见 `bindings/cpp/`
- Web：见 `frontends/web/`
