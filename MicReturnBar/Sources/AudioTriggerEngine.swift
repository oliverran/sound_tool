import AVFoundation
import Accelerate
import Foundation

final class AudioTriggerEngine: ObservableObject {
    @Published private(set) var currentPeakDb: Double = -100

    var thresholdDb: Double = -25
    var cooldownMs: Double = 500
    var isEnabled: Bool = false

    private var audioEngine: AVAudioEngine?
    private let analysisQueue = DispatchQueue(label: "micreturnbar.audio.analysis")
    private var lastFireUptime: TimeInterval = 0
    private let onTrigger: () -> Void

    init(onTrigger: @escaping () -> Void) {
        self.onTrigger = onTrigger
    }

    func startIfPossible() {
        guard isEnabled else { return }
        guard audioEngine == nil else { return }

        let engine = AVAudioEngine()
        let input = engine.inputNode
        let format = input.outputFormat(forBus: 0)

        input.installTap(onBus: 0, bufferSize: 1024, format: format) { [weak self] buffer, _ in
            self?.analyze(buffer: buffer)
        }

        do {
            try engine.start()
            audioEngine = engine
        } catch {
            stop()
        }
    }

    func stop() {
        audioEngine?.inputNode.removeTap(onBus: 0)
        audioEngine?.stop()
        audioEngine = nil
        DispatchQueue.main.async { [weak self] in
            self?.currentPeakDb = -100
        }
    }

    private func analyze(buffer: AVAudioPCMBuffer) {
        analysisQueue.async { [weak self] in
            guard let self else { return }
            guard self.isEnabled else { return }
            guard let channelData = buffer.floatChannelData else { return }
            let channel = channelData[0]
            let frameCount = vDSP_Length(buffer.frameLength)

            var peak: Float = 0
            vDSP_maxmgv(channel, 1, &peak, frameCount)

            let minAmp: Float = 0.000_001
            let clamped = max(peak, minAmp)
            let db = 20.0 * log10(Double(clamped))

            DispatchQueue.main.async { [weak self] in
                self?.currentPeakDb = max(-100, min(0, db))
            }

            let now = ProcessInfo.processInfo.systemUptime
            let cooldownSec = self.cooldownMs / 1000.0
            if db > self.thresholdDb, (now - self.lastFireUptime) >= cooldownSec {
                self.lastFireUptime = now
                DispatchQueue.main.async { [weak self] in
                    self?.onTrigger()
                }
            }
        }
    }
}

