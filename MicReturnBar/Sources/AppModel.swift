import Combine
import Foundation

final class AppModel: ObservableObject {
    @Published var isEnabled: Bool = false {
        didSet { syncEngineState() }
    }

    @Published var thresholdDb: Double = -25 {
        didSet { audio.thresholdDb = thresholdDb }
    }

    @Published var cooldownMs: Double = 500 {
        didSet { audio.cooldownMs = cooldownMs }
    }

    @Published private(set) var currentPeakDb: Double = -100
    @Published private(set) var micAuthorized: Bool = false
    @Published private(set) var accessibilityTrusted: Bool = false

    private let audio: AudioTriggerEngine

    init() {
        audio = AudioTriggerEngine { [weak self] in
            self?.fireReturnIfAllowed()
        }
        audio.thresholdDb = thresholdDb
        audio.cooldownMs = cooldownMs

        audio.$currentPeakDb
            .receive(on: RunLoop.main)
            .assign(to: &$currentPeakDb)

        refreshPermissions()
    }

    var meterNormalized: Double {
        let minDb = -60.0
        let maxDb = -10.0
        let v = (currentPeakDb - minDb) / (maxDb - minDb)
        return max(0, min(1, v))
    }

    var micPermissionText: String {
        switch Permissions.microphoneAuthorizationStatus() {
        case .authorized:
            return "已允许"
        case .denied:
            return "已拒绝"
        case .restricted:
            return "受限制"
        case .notDetermined:
            return "未请求"
        @unknown default:
            return "未知"
        }
    }

    var accessibilityText: String {
        accessibilityTrusted ? "已允许" : "未允许"
    }

    func refreshPermissions() {
        micAuthorized = Permissions.microphoneAuthorizationStatus() == .authorized
        accessibilityTrusted = Permissions.isAccessibilityTrusted(prompt: false)
        syncEngineState()
    }

    func requestMicrophonePermission() {
        Permissions.requestMicrophoneAccess { [weak self] _ in
            DispatchQueue.main.async {
                self?.refreshPermissions()
            }
        }
    }

    func openAccessibilitySettings() {
        _ = Permissions.isAccessibilityTrusted(prompt: true)
        Permissions.openAccessibilitySettings()
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.6) { [weak self] in
            self?.refreshPermissions()
        }
    }

    private func syncEngineState() {
        audio.isEnabled = isEnabled && micAuthorized
        if audio.isEnabled {
            audio.startIfPossible()
        } else {
            audio.stop()
        }
    }

    private func fireReturnIfAllowed() {
        if !micAuthorized {
            refreshPermissions()
            return
        }

        if !accessibilityTrusted {
            accessibilityTrusted = Permissions.isAccessibilityTrusted(prompt: false)
            return
        }

        KeyInjector.sendReturn()
    }
}

