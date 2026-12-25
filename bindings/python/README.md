# Python 跨语言接入

通过 WebSocket 消费 `VisionHost.Service` 的帧流，帧协议见 `docs/websocket-protocol.md`。

## 依赖

```bash
pip install websockets
# 如需显示/处理图像
pip install numpy opencv-python
```

## 最小示例

```python
import asyncio, struct, numpy as np, cv2
import websockets

async def main():
    async with websockets.connect("ws://localhost:5000/ws") as ws:
        # 请求启动采集（服务端默认已启动 Mock 相机，可跳过）
        await ws.send('{"command":"start","cameraId":0}')
        while True:
            data = await ws.recv()
            if isinstance(data, str):
                print("控制确认:", data)
                continue
            frame = decode_frame(data)
            # Mono8 灰度图 → OpenCV
            img = np.frombuffer(frame["data"], dtype=np.uint8).reshape(
                frame["height"], frame["width"])
            cv2.imshow("VisionHost", img)
            if cv2.waitKey(1) & 0xFF == ord("q"):
                break
    cv2.destroyAllWindows()

def decode_frame(buf):
    o = 0
    camera_id = struct.unpack_from("<i", buf, o)[0]; o += 4
    frame_id  = struct.unpack_from("<q", buf, o)[0]; o += 8
    ts        = struct.unpack_from("<Q", buf, o)[0]; o += 8
    w         = struct.unpack_from("<i", buf, o)[0]; o += 4
    h         = struct.unpack_from("<i", buf, o)[0]; o += 4
    pf_len    = struct.unpack_from("<i", buf, o)[0]; o += 4
    pf        = buf[o:o+pf_len].decode(); o += pf_len
    data_len  = struct.unpack_from("<i", buf, o)[0]; o += 4
    data      = buf[o:o+data_len]
    return dict(camera_id=camera_id, frame_id=frame_id, ts=ts,
                width=w, height=h, pixel_format=pf, data=data)

asyncio.run(main())
```

> YOLO 集成：拿到 `img` 后直接送入模型推理即可，采集层与算法层完全解耦。
