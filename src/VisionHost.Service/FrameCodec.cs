using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using VisionHost.Core;

namespace VisionHost.Service;

/// <summary>
/// 帧编解码：WebSocket 二进制帧协议。
///
/// <para>帧布局（小端，便于 C++/Python 手工解析）：</para>
/// <code>
/// [4B CameraId][8B FrameId][8B TimestampUs][4B Width][4B Height]
/// [4B PixelFormatLen][PixelFormat UTF8][4B DataLen][Data]
/// </code>
/// </summary>
public static class FrameCodec
{
    public static byte[] Encode(CameraFrame frame)
    {
        var pf = Encoding.UTF8.GetBytes(frame.PixelFormat);
        var header = 4 + 8 + 8 + 4 + 4 + 4 + pf.Length + 4;
        var buf = new byte[header + frame.Data.Length];
        var span = buf.AsSpan();
        int o = 0;

        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(o, 4), frame.CameraId); o += 4;
        BinaryPrimitives.WriteInt64LittleEndian(span.Slice(o, 8), frame.FrameId); o += 8;
        BinaryPrimitives.WriteUInt64LittleEndian(span.Slice(o, 8), frame.TimestampUs); o += 8;
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(o, 4), frame.Width); o += 4;
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(o, 4), frame.Height); o += 4;
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(o, 4), pf.Length); o += 4;
        pf.CopyTo(span.Slice(o, pf.Length)); o += pf.Length;
        BinaryPrimitives.WriteInt32LittleEndian(span.Slice(o, 4), frame.Data.Length); o += 4;
        frame.Data.CopyTo(span.Slice(o, frame.Data.Length));

        return buf;
    }

    public static CameraFrame Decode(ReadOnlySpan<byte> span)
    {
        int o = 0;
        int cameraId = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(o, 4)); o += 4;
        long frameId = BinaryPrimitives.ReadInt64LittleEndian(span.Slice(o, 8)); o += 8;
        ulong ts = BinaryPrimitives.ReadUInt64LittleEndian(span.Slice(o, 8)); o += 8;
        int w = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(o, 4)); o += 4;
        int h = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(o, 4)); o += 4;
        int pfLen = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(o, 4)); o += 4;
        string pf = Encoding.UTF8.GetString(span.Slice(o, pfLen)); o += pfLen;
        int dataLen = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(o, 4)); o += 4;
        var data = span.Slice(o, dataLen).ToArray();

        return new CameraFrame
        {
            CameraId = cameraId,
            FrameId = frameId,
            TimestampUs = ts,
            Width = w,
            Height = h,
            PixelFormat = pf,
            Data = data,
        };
    }
}

/// <summary>JSON 控制消息（客户端 → 服务端）。</summary>
public sealed class ControlMessage
{
    public string? Command { get; set; }
    public int? CameraId { get; set; }
    public double? ExposureUs { get; set; }
    public double? Gain { get; set; }
    public string? TriggerMode { get; set; }
}

public static class JsonProtocol
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static string Serialize(object o) => JsonSerializer.Serialize(o, Options);
    public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
}
