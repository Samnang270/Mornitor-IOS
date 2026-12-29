# Mornitor IOS — Extended Display for Windows over Wi-Fi & USB

Turn an iPhone or iPad into a low-latency extended monitor for a Windows PC over **Wi-Fi** or **USB**.

## Project Structure

- `windows-host/` — C# (.NET 8) Windows host application:
  - Captures the extended virtual display via **DXGI Desktop Duplication** (`Vortice.Direct3D11` / `Vortice.DXGI`).
  - Encodes frames and streams them over TCP.
  - Supports **Wi-Fi** (direct TCP + UDP discovery) and **USB** (via `usbmuxd` / `iproxy`).
- `ios-client/` — Swift / SwiftUI iOS client:
  - Uses `Network.framework` for Wi-Fi and USB TCP connections.
  - Decodes H.264/video frames with `VideoToolbox` / `AVSampleBufferDisplayLayer`.
- `.github/workflows/build-ios.yml` — GitHub Actions workflow to build the iOS `.ipa` on a macOS runner (no Mac required locally).
- `docs/ARCHITECTURE.md` — Protocol specification, Virtual Display Driver setup, USB tunneling, and sideloading guide.

## Quick Start

1. **Virtual Display (Extended Monitor)**: Install a Windows Indirect Display Driver (IddCx) such as [Virtual-Display-Driver](https://github.com/itsmikethetech/Virtual-Display-Driver) so Windows sees a second monitor.
2. **Windows Host**:
   ```powershell
   cd windows-host
   dotnet run
   ```
3. **iOS Client (without a Mac)**:
   - Push this repo to GitHub and run the **Build iOS IPA** GitHub Action.
   - Download the `.ipa` artifact and install it on your iPhone/iPad from Windows using **Sideloadly** or **AltStore**.
