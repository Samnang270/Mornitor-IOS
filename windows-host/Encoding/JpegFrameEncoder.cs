using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MonitorHost.Encoding;

public interface IFrameEncoder : IDisposable
{
    byte[] Encode(ReadOnlySpan<byte> bgraData, int width, int height, int stride, int displayLeft = 0, int displayTop = 0);
}

public sealed class JpegFrameEncoder : IFrameEncoder
{
    private readonly ImageCodecInfo _jpegCodec;
    private readonly EncoderParameters _encoderParams;

    public JpegFrameEncoder(long quality = 75L)
    {
        _jpegCodec = ImageCodecInfo.GetImageEncoders()
            .First(c => c.FormatID == ImageFormat.Jpeg.Guid);

        _encoderParams = new EncoderParameters(1);
        _encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, quality);
    }

    public unsafe byte[] Encode(ReadOnlySpan<byte> bgraData, int width, int height, int stride, int displayLeft = 0, int displayTop = 0)
    {
        fixed (byte* ptr = bgraData)
        {
            using var bitmap = new Bitmap(width, height, stride, PixelFormat.Format32bppArgb, (nint)ptr);
            DrawCursorIfVisible(bitmap, displayLeft, displayTop, width, height);
            using var ms = new MemoryStream(width * height / 4);
            bitmap.Save(ms, _jpegCodec, _encoderParams);
            return ms.ToArray();
        }
    }

    private static void DrawCursorIfVisible(Bitmap bitmap, int displayLeft, int displayTop, int width, int height)
    {
        var ci = new CURSORINFO { cbSize = Marshal.SizeOf<CURSORINFO>() };
        if (!GetCursorInfo(ref ci) || (ci.flags & 0x00000001) == 0)
            return;

        int x = ci.ptScreenPos.X - displayLeft;
        int y = ci.ptScreenPos.Y - displayTop;
        if (x < -32 || y < -32 || x >= width + 32 || y >= height + 32)
            return;

        using var g = Graphics.FromImage(bitmap);
        nint hdc = g.GetHdc();
        try
        {
            DrawIconEx(hdc, x, y, ci.hCursor, 0, 0, 0, nint.Zero, 0x0003);
        }
        finally
        {
            g.ReleaseHdc(hdc);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct CURSORINFO
    {
        public int cbSize;
        public int flags;
        public nint hCursor;
        public POINT ptScreenPos;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorInfo(ref CURSORINFO pci);

    [DllImport("user32.dll")]
    private static extern bool DrawIconEx(nint hdc, int xLeft, int yTop, nint hIcon, int cxWidth, int cyWidth, int istepIfAniCur, nint hbrFlickerFreeDraw, int diFlags);

    public void Dispose()
    {
        _encoderParams.Dispose();
    }
}
