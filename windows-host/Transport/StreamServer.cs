using System.Net;
using System.Net.Sockets;
using System.Text;
using MonitorHost.Capture;
using MonitorHost.Encoding;
using MonitorHost.Protocol;

namespace MonitorHost.Transport;

public sealed class StreamServer
{
    private readonly DxgiScreenCapture _capture;
    private readonly IFrameEncoder _encoder;
    private readonly byte[] _frameBuffer;

    public StreamServer(DxgiScreenCapture capture, IFrameEncoder encoder)
    {
        _capture = capture;
        _encoder = encoder;
        _frameBuffer = new byte[capture.Width * capture.Height * 4];
    }

    public async Task RunWifiAsync(int port, CancellationToken ct)
    {
        using var discoveryCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _ = BroadcastDiscoveryAsync(port, port + 1, discoveryCts.Token);

        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Console.WriteLine($"[Wi-Fi] Listening on port {port} (UDP discovery on {port + 1})...");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(ct);
                client.NoDelay = true;
                Console.WriteLine($"[Wi-Fi] Client connected: {client.Client.RemoteEndPoint}");
                await StreamToClientAsync(client, ct);
            }
        }
        finally
        {
            listener.Stop();
        }
    }

    public async Task RunUsbAsync(int port, CancellationToken ct)
    {
        Console.WriteLine($"[USB] Connecting to 127.0.0.1:{port} (ensure 'iproxy {port} {port}' is running)...");

        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var client = new TcpClient { NoDelay = true };
                await client.ConnectAsync(IPAddress.Loopback, port, ct);
                Console.WriteLine("[USB] Connected to iOS device via usbmuxd!");
                await StreamToClientAsync(client, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[USB] Waiting for device ({ex.Message})...");
                await Task.Delay(1500, ct);
            }
        }
    }

    private async Task StreamToClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        await using (var stream = client.GetStream())
        {
            var header = new byte[FramePacket.HeaderSize];
            byte[]? lastPayload = null;
            bool sentFirst = false;

            while (!ct.IsCancellationRequested && client.Connected)
            {
                byte[]? payload = null;
                if (_capture.TryCaptureFrame(_frameBuffer, out int rowPitch, timeoutMs: 33))
                {
                    payload = _encoder.Encode(_frameBuffer, _capture.Width, _capture.Height, rowPitch);
                    lastPayload = payload;
                }
                else if (lastPayload is not null && !sentFirst)
                {
                    payload = lastPayload;
                }

                if (payload is null)
                    continue;

                FramePacket.WriteHeader(header, PacketType.VideoFrame, (ushort)_capture.Width, (ushort)_capture.Height, payload.Length);

                try
                {
                    await stream.WriteAsync(header, ct);
                    await stream.WriteAsync(payload, ct);
                    if (!sentFirst)
                    {
                        sentFirst = true;
                        Console.WriteLine($"[Stream] Streaming {_capture.Width}x{_capture.Height} ({payload.Length} bytes)...");
                    }
                }
                catch (IOException)
                {
                    Console.WriteLine("[Stream] Client disconnected.");
                    break;
                }
            }
        }
    }

    private static async Task BroadcastDiscoveryAsync(int tcpPort, int udpPort, CancellationToken ct)
    {
        using var udp = new UdpClient { EnableBroadcast = true };
        byte[] message = System.Text.Encoding.UTF8.GetBytes($"MIOS_HOST:{Environment.MachineName}:{tcpPort}");
        var endpoint = new IPEndPoint(IPAddress.Broadcast, udpPort);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await udp.SendAsync(message, endpoint, ct);
                await Task.Delay(1500, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                await Task.Delay(2000, ct);
            }
        }
    }
}
