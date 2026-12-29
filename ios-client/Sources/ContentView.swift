import SwiftUI

struct ContentView: View {
    @StateObject private var receiver = StreamReceiver()
    @State private var pcIP: String = ""

    var body: some View {
        ZStack {
            Color.black.ignoresSafeArea()

            if let frame = receiver.currentFrame, receiver.isConnected {
                Image(uiImage: frame)
                    .resizable()
                    .scaledToFit()
                    .ignoresSafeArea()
                    .onTapGesture(count: 3) {
                        receiver.disconnect()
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
            receiver.startPlugAndPlay()
        }
    }
}
