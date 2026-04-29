import SwiftUI

struct ContentView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            Toggle(isOn: $model.isEnabled) {
                Text("开启监听")
            }

            VStack(alignment: .leading, spacing: 6) {
                HStack {
                    Text("灵敏度")
                    Spacer()
                    Text("\(Int(model.thresholdDb)) dB")
                        .foregroundStyle(.secondary)
                }
                Slider(value: $model.thresholdDb, in: -60 ... -10, step: 1)
                Text("阈值越低越灵敏；阈值越高越不容易触发")
                    .font(.caption)
                    .foregroundStyle(.secondary)
            }

            VStack(alignment: .leading, spacing: 6) {
                HStack {
                    Text("冷却时间")
                    Spacer()
                    Text("\(Int(model.cooldownMs)) ms")
                        .foregroundStyle(.secondary)
                }
                Slider(value: $model.cooldownMs, in: 100 ... 1500, step: 50)
            }

            VStack(alignment: .leading, spacing: 6) {
                HStack {
                    Text("当前音量")
                    Spacer()
                    Text("\(Int(model.currentPeakDb)) dB")
                        .foregroundStyle(.secondary)
                }
                ProgressView(value: model.meterNormalized)
                    .progressViewStyle(.linear)
            }

            Divider()

            VStack(alignment: .leading, spacing: 8) {
                HStack {
                    Text("麦克风权限")
                    Spacer()
                    Text(model.micPermissionText)
                        .foregroundStyle(.secondary)
                }
                Button("请求麦克风权限") {
                    model.requestMicrophonePermission()
                }

                HStack {
                    Text("辅助功能权限")
                    Spacer()
                    Text(model.accessibilityText)
                        .foregroundStyle(.secondary)
                }
                Button("打开辅助功能设置") {
                    model.openAccessibilitySettings()
                }
            }

            Divider()

            HStack {
                Button("退出") {
                    NSApplication.shared.terminate(nil)
                }
                Spacer()
            }
        }
        .padding(14)
        .frame(width: 320)
        .onAppear {
            model.refreshPermissions()
        }
    }
}

