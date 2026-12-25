# 前端接入规范

前端不直接调相机 SDK，而是通过 `VisionHost.Service` 的 WebSocket 消费帧流。这样 Qt / WinForms / Web / Electron / React 共用同一套接入契约。

## 统一约定

| 项 | 约定 |
|----|------|
| 帧流 | WebSocket 二进制，格式见 `docs/websocket-protocol.md` |
| 控制 | WebSocket 文本 JSON |
| 图像显示 | Mono8 灰度 → 前端渲染器自行上色/缩放 |

## 各前端接入要点

### Qt (C++ / PySide)
- 用 `QWebSocket` 连接 `/ws`，`binaryMessageReceived` 里解析帧，`QImage(width,height,QImage::Format_Grayscale8)` 显示。

### WinForms (C#)
- 直接 `ProjectReference` 到 `VisionHost.Core` + 适配器，无需走 WebSocket（同进程）。或 `ClientWebSocket` 连服务。

### Web / Electron / React
- 浏览器原生 `WebSocket` 连 `/ws`；`ArrayBuffer` 解析帧；`canvas` 用 `putImageData` 渲染 Mono8。
- React 封装一个 `useVisionHost(wsUrl)` hook，维护连接与帧队列。

> 目录规划：本目录为接入规范与示例骨架预留，MVP 阶段先保证 WPF 全链路跑通。
