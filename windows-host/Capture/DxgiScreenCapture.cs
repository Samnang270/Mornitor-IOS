using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using MapFlags = Vortice.Direct3D11.MapFlags;

namespace MonitorHost.Capture;

public sealed record DisplayInfo(int AdapterIndex, int OutputIndex, string Name, int Width, int Height);

public sealed class DxgiScreenCapture : IDisposable
{
    private readonly ID3D11Device _device;
    private readonly ID3D11DeviceContext _context;
    private readonly IDXGIOutputDuplication _duplication;
    private readonly ID3D11Texture2D _stagingTexture;

    public int Width { get; }
    public int Height { get; }
    public int Left { get; }
    public int Top { get; }

    private DxgiScreenCapture(
        ID3D11Device device,
        ID3D11DeviceContext context,
        IDXGIOutputDuplication duplication,
        ID3D11Texture2D stagingTexture,
        int width,
        int height,
        int left,
        int top)
    {
        _device = device;
        _context = context;
        _duplication = duplication;
        _stagingTexture = stagingTexture;
        Width = width;
        Height = height;
        Left = left;
        Top = top;
    }

    public static List<DisplayInfo> EnumerateDisplays()
    {
        var list = new List<DisplayInfo>();
        using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();

        for (int a = 0; factory.EnumAdapters1(a, out var adapter).Success; a++)
        {
            using (adapter)
            {
                for (int o = 0; adapter.EnumOutputs(o, out var output).Success; o++)
                {
                    using (output)
                    {
                        var desc = output.Description;
                        int w = desc.DesktopCoordinates.Right - desc.DesktopCoordinates.Left;
                        int h = desc.DesktopCoordinates.Bottom - desc.DesktopCoordinates.Top;
                        list.Add(new DisplayInfo(a, o, desc.DeviceName.TrimEnd('\0'), w, h));
                    }
                }
            }
        }

        return list;
    }

    public static DxgiScreenCapture Create(int adapterIndex, int outputIndex)
    {
        using var factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
        factory.EnumAdapters1(adapterIndex, out var adapter).CheckError();
        using (adapter)
        {
            D3D11.D3D11CreateDevice(
                adapter,
                DriverType.Unknown,
                DeviceCreationFlags.BgraSupport,
                [FeatureLevel.Level_11_0, FeatureLevel.Level_10_0],
                out ID3D11Device device,
                out ID3D11DeviceContext context).CheckError();

            adapter.EnumOutputs(outputIndex, out var output).CheckError();
            using (output)
            {
                using var output1 = output.QueryInterface<IDXGIOutput1>();
                var desc = output.Description;
                int width = desc.DesktopCoordinates.Right - desc.DesktopCoordinates.Left;
                int height = desc.DesktopCoordinates.Bottom - desc.DesktopCoordinates.Top;

                var duplication = output1.DuplicateOutput(device);

                var texDesc = new Texture2DDescription
                {
                    Width = width,
                    Height = height,
                    MipLevels = 1,
                    ArraySize = 1,
                    Format = Format.B8G8R8A8_UNorm,
                    SampleDescription = new SampleDescription(1, 0),
                    Usage = ResourceUsage.Staging,
                    CPUAccessFlags = CpuAccessFlags.Read
                };

                var staging = device.CreateTexture2D(texDesc);
                return new DxgiScreenCapture(
                    device, context, duplication, staging,
                    width, height,
                    desc.DesktopCoordinates.Left, desc.DesktopCoordinates.Top);
            }
        }
    }

    public bool TryCaptureFrame(byte[] destinationBuffer, out int rowPitch, int timeoutMs = 16)
    {
        rowPitch = 0;
        var result = _duplication.AcquireNextFrame(timeoutMs, out _, out var resource);
        if (result.Failure || resource is null)
            return false;

        try
        {
            using var texture = resource.QueryInterface<ID3D11Texture2D>();
            _context.CopyResource(_stagingTexture, texture);

            var mapped = _context.Map(_stagingTexture, 0, MapMode.Read, MapFlags.None);
            try
            {
                rowPitch = mapped.RowPitch;
                int copyBytes = Math.Min(destinationBuffer.Length, mapped.RowPitch * Height);
                unsafe
                {
                    Buffer.MemoryCopy((void*)mapped.DataPointer, System.Runtime.CompilerServices.Unsafe.AsPointer(ref destinationBuffer[0]), destinationBuffer.Length, copyBytes);
                }
                return true;
            }
            finally
            {
                _context.Unmap(_stagingTexture, 0);
            }
        }
        finally
        {
            resource.Dispose();
            _duplication.ReleaseFrame();
        }
    }

    public void Dispose()
    {
        _stagingTexture.Dispose();
        _duplication.Dispose();
        _context.Dispose();
        _device.Dispose();
    }
}
