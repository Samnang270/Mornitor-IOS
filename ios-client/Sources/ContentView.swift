import SwiftUI

struct ContentView: View {
    @StateObject private var receiver = StreamReceiver()
    @State private var pcIP: String = ""

    var body: some View {
        ZStack {
            Color.black.ignoresSafeArea()

            if let frame = receiver.currentFrame, receiver.isConnected {
                ZStack(alignment: .topTrailing) {
                    Image(uiImage: frame)
                        .resizable()
                        .scaledToFit()
                        .ignoresSafeArea()
                        .onTapGesture(count: 3) {
                            receiver.disconnect()
                        }

                    Button {
                        receiver.disconnect()
                    } label: {
                        Image(systemName: "xmark.circle.fill")
                            .font(.title2)
                            .foregroundColor(.white.opacity(0.8))
                            .padding(12)
                    }
                }
            } else {
                VStack(spacing: 20) {
                    Text("MornitorX")
                        .font(.largeTitle.bold())
                        .foregroundColor(.white)

                    ProgressView()
                        .tint(.white)

                    Text(receiver.statusText)
                        .font(.subheadline)
                        .foregroundColor(.gray)

                    HStack {
                        TextField("Manual PC IP (optional)", text: $pcIP)
                            .textFieldStyle(.roundedBorder)
                            .keyboardType(.decimalPad)
                            .frame(maxWidth: 220)

                        Button("Connect") {
                            receiver.connectWifi(host: pcIP)
                        }
                        .buttonStyle(.borderedProminent)
                        .disabled(pcIP.isEmpty)
                    }

                    Text("Plug in USB or stay on the same Wi-Fi — it connects automatically.\nTriple-tap screen to disconnect.")
                        .font(.caption)
                        .foregroundColor(.secondary)
                        .multilineTextAlignment(.center)

                    if let telegramURL = URL(string: "https://t.me/samnangem") {
                        Link(destination: telegramURL) {
                            Label("Contact on Telegram", systemImage: "paperplane.fill")
                                .font(.footnote.weight(.medium))
                        }
                        .buttonStyle(.bordered)
                        .tint(.blue)
                        .padding(.top, 8)
                    }
                }
                .padding()
            }
        }
        .onAppear {
            UIApplication.shared.isIdleTimerDisabled = true
            receiver.startPlugAndPlay()
        }
        .onDisappear {
            UIApplication.shared.isIdleTimerDisabled = false
        }
    }
}
