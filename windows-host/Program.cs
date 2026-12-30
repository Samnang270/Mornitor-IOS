using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using MonitorHost.Capture;
using MonitorHost.Encoding;
using MonitorHost.Transport;

Console.WriteLine("=== Mornitor IOS — Plug & Play Host ===");

var displays = DxgiScreenCapture.EnumerateDisplays();
if (displays.Count == 0)
{
    Console.WriteLine("No DXGI displays found.");
    return;
}

Console.WriteLine("Available Displays:");
for (int i = 0; i < displays.Count; i++)
    Console.WriteLine($"  [{i}] {displays[i].Name} ({displays[i].Width}x{displays[i].Height})");

// Auto-select virtual display (last non-primary display) if available, otherwise Display 0
int selectedIndex = displays.Count > 1 ? displays.Count - 1 : 0;
if (args.Length > 0 && int.TryParse(args[0], out int argIdx) && argIdx >= 0 && argIdx < displays.Count)
    selectedIndex = argIdx;

var selected = displays[selectedIndex];
Console.WriteLine($"Using Display [{selectedIndex}]: {selected.Name} ({selected.Width}x{selected.Height})");

const int wifiPort = 5555;
const int usbPort = 5557;
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
{
    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback)
        continue;
    foreach (var ip in ni.GetIPProperties().UnicastAddresses)
    {
        if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
            Console.WriteLine($"Local IP: {ip.Address}");
    }
}

Process? iproxyProcess = null;
try
{
    iproxyProcess = Process.Start(new ProcessStartInfo
    {
        FileName = "iproxy",
        Arguments = $"{usbPort} {wifiPort}",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    });
    Console.WriteLine("[USB] iproxy started automatically.");
}
catch
{
    Console.WriteLine("[USB] iproxy not found in PATH (Wi-Fi will still work).");
}

using var capture = DxgiScreenCapture.Create(selected.AdapterIndex, selected.OutputIndex);
using var encoder = new JpegFrameEncoder(quality: 75L);
var server = new StreamServer(capture, encoder);

Console.WriteLine("Ready! Open Mornitor IOS on your iPhone/iPad (Wi-Fi or USB)...");

try
{
    await Task.WhenAll(
        server.RunWifiAsync(wifiPort, cts.Token),
        server.RunUsbAsync(usbPort, cts.Token)
    );
}
finally
{
    try { iproxyProcess?.Kill(); } catch { }
}
