import Foundation
import Network
import UIKit

@MainActor
final class StreamReceiver: ObservableObject {
    @Published var currentFrame: UIImage?
    @Published var statusText: String = "Searching for PC (Wi-Fi & USB)..."
    @Published var isConnected: Bool = false

    private var connection: NWConnection?
    private var listener: NWListener?
    private var discoverySocket: NWListener?
    private var receiveBuffer = Data()

    private let magic: UInt32 = 0x4D494F53 // "MIOS"
    private let headerSize = 13

    func startPlugAndPlay() {
        listenForUSB(port: 5555)
        startWifiDiscovery(udpPort: 5556)
    }

    func connectWifi(host: String, port: UInt16 = 5555) {
        connection?.cancel()
        statusText = "Connecting to \(host)..."
        let nwHost = NWEndpoint.Host(host)
        let nwPort = NWEndpoint.Port(rawValue: port)!
        let conn = NWConnection(host: nwHost, port: nwPort, using: .tcp)
        startConnection(conn)
    }

    func listenForUSB(port: UInt16 = 5555) {
        listener?.cancel()
        do {
            let nwPort = NWEndpoint.Port(rawValue: port)!
            let listener = try NWListener(using: .tcp, on: nwPort)
            listener.newConnectionHandler = { [weak self] newConn in
                Task { @MainActor in
                    self?.startConnection(newConn)
                }
            }
            listener.start(queue: .global(qos: .userInteractive))
            self.listener = listener
        } catch {
            statusText = "USB listener error: \(error.localizedDescription)"
        }
    }

    private func startWifiDiscovery(udpPort: UInt16) {
        discoverySocket?.cancel()
        do {
            let params = NWParameters.udp
            params.allowLocalEndpointReuse = true
            let udpListener = try NWListener(using: params, on: NWEndpoint.Port(rawValue: udpPort)!)
            udpListener.newConnectionHandler = { [weak self] conn in
                conn.start(queue: .global(qos: .utility))
                conn.receiveMessage { data, _, _, _ in
                    guard let data, let msg = String(data: data, encoding: .utf8),
                          msg.hasPrefix("MIOS_HOST:") else { return }
                    let parts = msg.split(separator: ":")
                    guard parts.count >= 3, let port = UInt16(parts[2]) else { return }
                    if case let .hostPort(host, _) = conn.endpoint {
                        let ip = "\(host)".components(separatedBy: "%").first ?? ""
                        Task { @MainActor in
                            guard let self, !self.isConnected else { return }
                            self.connectWifi(host: ip, port: port)
                        }
                    }
                }
            }
            udpListener.start(queue: .global(qos: .utility))
            self.discoverySocket = udpListener
        } catch {
            // Fallback to manual IP if UDP discovery fails
        }
    }

    func disconnect() {
        connection?.cancel()
        connection = nil
        receiveBuffer.removeAll()
        isConnected = false
        statusText = "Disconnected"
    }

    private func startConnection(_ conn: NWConnection) {
        connection?.cancel()
        connection = conn
        receiveBuffer.removeAll()

        conn.stateUpdateHandler = { [weak self] state in
            Task { @MainActor in
                switch state {
                case .ready:
                    self?.isConnected = true
                    self?.statusText = "Connected"
                    self?.receiveNextChunk(on: conn)
                case .failed(let err):
                    self?.isConnected = false
                    self?.statusText = "Connection failed: \(err.localizedDescription)"
                case .cancelled:
                    self?.isConnected = false
                    self?.statusText = "Disconnected"
                default:
                    break
                }
            }
        }
        conn.start(queue: .global(qos: .userInteractive))
    }

    private nonisolated func receiveNextChunk(on conn: NWConnection) {
        conn.receive(minimumIncompleteLength: 1, maximumLength: 65536) { [weak self] data, _, isComplete, error in
            guard let self else { return }
            if let data, !data.isEmpty {
                Task { @MainActor in
                    self.processIncomingData(data)
                }
            }
            if error == nil && !isComplete {
                self.receiveNextChunk(on: conn)
            }
        }
    }

    private func processIncomingData(_ data: Data) {
        receiveBuffer.append(data)

        while receiveBuffer.count >= headerSize {
            let magicVal = receiveBuffer.withUnsafeBytes { ptr in
                ptr.load(fromByteOffset: 0, as: UInt32.self).bigEndian
            }
            guard magicVal == magic else {
                receiveBuffer.removeFirst()
                continue
            }

            let payloadLen = receiveBuffer.withUnsafeBytes { ptr in
                Int(ptr.load(fromByteOffset: 9, as: Int32.self).bigEndian)
            }

            guard payloadLen > 0, receiveBuffer.count >= headerSize + payloadLen else {
                break
            }

            let payload = receiveBuffer.subdata(in: headerSize..<(headerSize + payloadLen))
            receiveBuffer.removeSubrange(0..<(headerSize + payloadLen))

            if let image = UIImage(data: payload) {
                currentFrame = image
            }
        }
    }
}
