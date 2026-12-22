import Foundation

/// What Claude's Remote Control output tells us about its state.
enum RemoteSignal: Equatable {
    case connected, servedByClaudeApp, needsConsent, needsTrust, needsLogin

    static func detect(in output: String) -> RemoteSignal? {
        if output.contains("Enable Remote Control?") { return .needsConsent }
        if output.localizedCaseInsensitiveContains("workspace not trusted") { return .needsTrust }
        if output.contains("must be logged in") || output.contains("requires a claude.ai subscription")
            || output.contains("requires a full-scope login") {
            return .needsLogin
        }
        if output.contains("already served by the Claude app") { return .servedByClaudeApp }
        if output.contains("https://claude.ai/code") { return .connected }
        return nil
    }
}

struct PowerReading: Equatable {
    /// nil when the Mac has no battery or it can't be read.
    var batteryPercent: Int?
    var onBattery: Bool
    var lidClosed: Bool
    var thermal: ProcessInfo.ThermalState
}

enum Safety {
    static let defaultMinimumBattery = 15
    static let batteryChoices = [10, 15, 20, 30, 50]

    /// A saved value that isn't one of the choices could switch the protection off, so ignore it.
    static func minimumBattery(saved: Int) -> Int { batteryChoices.contains(saved) ? saved : defaultMinimumBattery }

    /// Why Pocket Claude must not keep the Mac awake right now, or nil if it is safe.
    /// Heat only counts with the lid closed: an open Mac on a desk can cool itself.
    static func reasonToStop(_ power: PowerReading, minimumBattery: Int = defaultMinimumBattery) -> String? {
        if power.onBattery, let percent = power.batteryPercent, percent <= minimumBattery {
            return "Battery is at \(percent)%. Charge above \(minimumBattery)% or plug in."
        }
        if power.lidClosed, power.thermal == .serious || power.thermal == .critical {
            return "Your Mac got too hot with the lid closed."
        }
        return nil
    }
}

enum Retry {
    /// 5, 10, 20, 40, then every 60 seconds.
    static func delay(afterFailures failures: Int) -> Double {
        min(60, 5 * pow(2, Double(min(max(failures - 1, 0), 5))))
    }
}

enum SleepRule {
    static let path = "/etc/sudoers.d/pocket-claude"

    /// Lets this user run exactly these two commands without a password, and nothing else.
    static func contents(uid: uid_t) -> String {
        "#\(uid) ALL=(root) NOPASSWD: /usr/bin/pmset -a disablesleep 1, /usr/bin/pmset -a disablesleep 0"
    }

    /// Checks the rule before it goes live. sudo ignores names containing a dot, so the
    /// staged file has no effect until the final move.
    static func installScript(uid: uid_t) -> String {
        """
        f=$(/usr/bin/mktemp /etc/sudoers.d/.pocket.XXXXXX) || exit 1
        /usr/bin/printf '%s\\n' '\(contents(uid: uid))' > "$f" && /bin/chmod 440 "$f" \
        && /usr/sbin/visudo -cf "$f" >/dev/null && /bin/mv "$f" \(path) && exit 0
        /bin/rm -f "$f"; exit 1
        """
    }
}

/// What Terminal runs when Claude has to ask you something itself.
enum SetupScript {
    private static let start = """
        #!/bin/zsh -l
        export PATH="/opt/homebrew/bin:$HOME/.local/bin:/usr/local/bin:$PATH"

        """

    static let signIn = start + """
        claude auth login && echo "You are signed in. Close this window and go back to Pocket Claude."

        """

    /// Signs in if needed, then lets Claude ask about this folder and your phone.
    static func connect(folder: String) -> String {
        let quotedFolder = "'" + folder.replacingOccurrences(of: "'", with: "'\\''") + "'"
        return start + """
            cd \(quotedFolder) || exit 1
            claude auth status >/dev/null 2>&1 || claude auth login
            echo "Answer y to the questions below. When Claude says it is ready, press Ctrl+C and close this window."
            claude remote-control

            """
    }
}

/// Keeps the last part of a process's output. Safe to use from any thread.
final class OutputTail: @unchecked Sendable {
    private let lock = NSLock()
    private var bytes = Data() // not text yet, because a letter can arrive in two pieces
    private var text: String { String(decoding: bytes, as: UTF8.self) }
    private var latestSignal: RemoteSignal?

    func append(_ data: Data) {
        lock.lock(); defer { lock.unlock() }
        bytes = Data((bytes + data).suffix(8_000))
        latestSignal = RemoteSignal.detect(in: text) ?? latestSignal
    }

    var signal: RemoteSignal? {
        lock.lock(); defer { lock.unlock() }
        return latestSignal
    }

    var lastLine: String? {
        lock.lock(); defer { lock.unlock() }
        return text
            .replacingOccurrences(of: "\u{1B}\\[[0-9;?]*[A-Za-z]", with: "", options: .regularExpression)
            .split(whereSeparator: \.isNewline)
            .map { $0.trimmingCharacters(in: .whitespaces) }
            .last { !$0.isEmpty }
    }
}
