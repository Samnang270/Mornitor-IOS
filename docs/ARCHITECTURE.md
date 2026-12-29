# Architecture & Setup Guide

## 1. System Overview

```text
+-----------------------------------+          Wi-Fi (TCP :5555)          +-----------------------------------+
|           Windows 10/11           | ==================================> |            iPhone / iPad          |
|                                   |                                     |                                   |
| [Virtual Display Driver (IddCx)]  |          USB (usbmuxd :5555)        | [Network.framework TCP Listener]  |
|               |                   | ==================================> |               |                   |
|   [DXGI Desktop Duplication]      |                                     |   [AVSampleBufferDisplayLayer]    |
|               |                   |                                     |               |                   |
|     [Frame Packetizer / TCP]      |                                     |        [Metal / Display]          |
+-----------------------------------+                                     +-----------------------------------+
```

## 2. Wire Protocol (v1)

Every frame sent over TCP (Wi-Fi or USB) uses a simple length-prefixed binary packet:

| Field        | Size     | Endianness | Description |
|--------------|----------|------------|-------------|
| `Magic`      | 4 bytes  | Big-Endian | `0x4D494F53` (`"MIOS"`) |
| `PacketType` | 1 byte   | —          | `0x01` = Video Frame (BGRA/JPEG/H264), `0x02` = Config/Handshake, `0x03` = Ping |
| `Width`      | 2 bytes  | Big-Endian | Frame width in pixels |
| `Height`     | 2 bytes  | Big-Endian | Frame height in pixels |
| `PayloadLen` | 4 bytes  | Big-Endian | Length of `Payload` in bytes |
| `Payload`    | N bytes  | —          | Encoded frame bytes |

## 3. True Extended Monitor on Windows (IddCx)

To make Windows treat your iPhone/iPad as a **second extended monitor** (rather than mirroring your primary screen), Windows requires an **Indirect Display Driver (IddCx)**:

1. Download and install an open-source signed/test-signed IddCx driver such as **Virtual-Display-Driver (VDD)** (`itsmikethetech/Virtual-Display-Driver`).
2. Once installed, open **Windows Settings → System → Display**. You will see a second display (e.g., `Display 2`).
3. Set **Multiple displays** to **Extend these displays** and choose the resolution matching your iPhone/iPad.
4. In `windows-host`, select the output index corresponding to `Display 2`.

## 4. Connecting Over USB from Windows

On Windows, iOS devices communicate over USB through **Apple's `usbmuxd` service** (installed automatically with **iTunes** or **Apple Devices** from the Microsoft Store).

- `iproxy` (from `libimobiledevice`) forwards a local Windows TCP port to a TCP port listening on the iPhone:
  ```powershell
  iproxy 5555 5555
  ```
- The iOS app listens on port `5555` when in **USB Mode**, and the Windows host connects to `127.0.0.1:5555`.
- In **Wi-Fi Mode**, the Windows host listens on `0.0.0.0:5555` (and broadcasts its IP via UDP `:5556`), and the iOS app connects to the PC's LAN IP.

## 5. Building & Installing the iOS App Without a Mac

Because Apple requires Xcode on macOS to compile Swift/iOS apps:
1. Push this repository to GitHub.
2. Open the **Actions** tab and run **Build iOS IPA** (`.github/workflows/build-ios.yml`).
3. Download the unsigned `.ipa` artifact.
4. On Windows, use **Sideloadly** or **AltStore** with your Apple ID to sign and install the `.ipa` onto your iPhone/iPad via USB.
