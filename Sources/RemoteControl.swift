import Foundation

/// Runs `claude remote-control` and restarts it whenever it stops, until told to stop.
/// Claude itself gives up after about 10 minutes offline, so restarting is what brings
/// the phone connection back after a gap in signal.
@MainActor
final class RemoteControl {
    enum State: Equatable {
        case stopped, starting, connected
        /// The Claude desktop app already answers the phone for this folder. We keep
        /// checking, so we take over if it stops.
        case servedByClaudeApp
        case needsSetup(String)
        case retrying(String)
    }

    private(set) var state: State = .stopped { didSet { if state != oldValue { onChange(state) } } }
    private let onChange: (State) -> Void
    private let pidFile: URL
    private let findClaude: () -> String?
    private var process: Process?
    private var supervisor: Task<Void, Never>?

    init(pidFile: URL, findClaude: @escaping () -> String? = { Mac.claudePath },
         onChange: @escaping (State) -> Void) {
        self.pidFile = pidFile
        self.findClaude = findClaude
        self.onChange = onChange
    }

    func start(in folder: URL) {
        guard supervisor == nil else { return }
        state = .starting
        supervisor = Task { [weak self] in
            var failures = 0
            while !Task.isCancelled {
                guard let self else { return }
                let connected = await self.runOnce(in: folder)
                if Task.isCancelled { return }
                failures = connected ? 1 : failures + 1
                var delay = Retry.delay(afterFailures: failures)
                if case .needsSetup = self.state { delay = 5 } // notice quickly once it's done
                try? await Task.sleep(for: .seconds(delay))
            }
        }
    }

    func stop() async {
        let running = supervisor
        supervisor = nil
        running?.cancel()
        if let process, process.isRunning {
            process.terminate()
            for _ in 0..<50 where process.isRunning { try? await Task.sleep(for: .milliseconds(100)) }
            if process.isRunning { kill(process.processIdentifier, SIGKILL) }
        }
        await running?.value
        try? FileManager.default.removeItem(at: pidFile)
        state = .stopped
    }

    /// Returns once Claude exits. The result says whether the phone had a connection.
    private func runOnce(in folder: URL) async -> Bool {
        guard let claude = findClaude() else {
            state = .retrying("Claude Code isn't installed, or is updating.")
            return false
        }
        let process = Process()
        let pipe = Pipe()
        let output = OutputTail()
        process.executableURL = URL(fileURLWithPath: claude)
        process.arguments = ["remote-control", "--name", "Pocket Claude"]
        process.currentDirectoryURL = folder
        process.environment = Mac.claudeEnvironment
        process.standardInput = FileHandle.nullDevice
        process.standardOutput = pipe
        process.standardError = pipe
        pipe.fileHandleForReading.readabilityHandler = { handle in
            let data = handle.availableData
            if data.isEmpty { handle.readabilityHandler = nil } else { output.append(data) }
        }
        defer { pipe.fileHandleForReading.readabilityHandler = nil }
        do {
            try process.run()
        } catch {
            state = .retrying("Couldn't start Claude: \(error.localizedDescription)")
            return false
        }
        self.process = process
        try? "\(process.processIdentifier)".write(to: pidFile, atomically: true, encoding: .utf8)

        while process.isRunning {
            if output.signal == .connected { state = .connected }
            if output.signal == .servedByClaudeApp { state = .servedByClaudeApp }
            // Not Task.sleep: that returns at once after cancellation and would spin here.
            await withCheckedContinuation { done in
                DispatchQueue.main.asyncAfter(deadline: .now() + 0.3) { done.resume() }
            }
        }
        self.process = nil
        if Task.isCancelled { return false }
        switch output.signal {
        case .needsConsent: state = .needsSetup("Press the button, then type y and press Enter.")
        case .needsTrust: state = .needsSetup("Press the button, then type y to trust this folder.")
        case .needsLogin: state = .needsSetup("Press the button, then sign in to Claude.")
        case .connected: state = .retrying("Connection dropped.")
        case .servedByClaudeApp: state = .servedByClaudeApp
        case nil: state = .retrying(output.lastLine ?? "Claude stopped without a message.")
        }
        return output.signal == .connected || output.signal == .servedByClaudeApp
    }
}
