using System.Drawing;
using System.Drawing.Imaging;

namespace MonitorHost.Encoding;

public interface IFrameEncoder : IDisposable
{
    byte[] Encode(ReadOnlySpan<byte> bgraData, int width, int height, int stride);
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

    public unsafe byte[] Encode(ReadOnlySpan<byte> bgraData, int width, int height, int stride)
    {
        fixed (byte* ptr = bgraData)
        {
            using var bitmap = new Bitmap(width, height, stride, PixelFormat.Format32bppArgb, (nint)ptr);
            using var ms = new MemoryStream(width * height / 4);
            bitmap.Save(ms, _jpegCodec, _encoderParams);
            return ms.ToArray();
        }
    }

    public void Dispose()
    {
        _encoderParams.Dispose();
    }
}
