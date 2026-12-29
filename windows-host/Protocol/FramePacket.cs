using System.Buffers.Binary;

namespace MonitorHost.Protocol;

public enum PacketType : byte
{
    VideoFrame = 0x01,
    Config = 0x02,
    Ping = 0x03
}

public static class FramePacket
{
    public const uint Magic = 0x4D494F53; // "MIOS"
    public const int HeaderSize = 13;

    public static void WriteHeader(Span<byte> header, PacketType type, ushort width, ushort height, int payloadLength)
    {
        BinaryPrimitives.WriteUInt32BigEndian(header[0..4], Magic);
        header[4] = (byte)type;
        BinaryPrimitives.WriteUInt16BigEndian(header[5..7], width);
        BinaryPrimitives.WriteUInt16BigEndian(header[7..9], height);
        BinaryPrimitives.WriteInt32BigEndian(header[9..13], payloadLength);
    }
}
