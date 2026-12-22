import Foundation
import IOKit
import IOKit.ps

/// Reads this Mac's power state and runs system commands.
enum Mac {
    private static func rootDomainFlag(_ key: String) -> Bool {
        let service = IOServiceGetMatchingService(kIOMainPortDefault, IOServiceMatching("IOPMrootDomain"))
        guard service != 0 else { return false }
        defer { IOObjectRelease(service) }
        let value = IORegistryEntryCreateCFProperty(service, key as CFString, kCFAllocatorDefault, 0)
        return value?.takeRetainedValue() as? Bool ?? false
    }

    static var sleepDisabled: Bool { rootDomainFlag("SleepDisabled") }
    static var lidClosed: Bool { rootDomainFlag("AppleClamshellState") }

    static func readPower() -> PowerReading {
        var reading = PowerReading(batteryPercent: nil, onBattery: false, lidClosed: lidClosed,
                                   thermal: ProcessInfo.processInfo.thermalState)
        guard let info = IOPSCopyPowerSourcesInfo()?.takeRetainedValue(),
              let sources = IOPSCopyPowerSourcesList(info)?.takeRetainedValue() as? [CFTypeRef]
        else { return reading }
        for source in sources {
            guard let details = IOPSGetPowerSourceDescription(info, source)?.takeUnretainedValue() as? [String: Any],
                  details[kIOPSTypeKey] as? String == kIOPSInternalBatteryType,
                  let current = details[kIOPSCurrentCapacityKey] as? Int,
                  let maximum = details[kIOPSMaxCapacityKey] as? Int, maximum > 0
            else { continue }
            reading.batteryPercent = current * 100 / maximum
            reading.onBattery = details[kIOPSPowerSourceStateKey] as? String == kIOPSBatteryPowerValue
        }
        return reading
    }

    /// Runs a command off the main thread. Returns whether it succeeded.
    static func run(_ path: String, _ arguments: [String], environment: [String: String]? = nil) async -> Bool {
        await withCheckedContinuation { continuation in
            let process = Process()
            process.executableURL = URL(fileURLWithPath: path)
            process.arguments = arguments
            if let environment { process.environment = environment }
            process.standardInput = FileHandle.nullDevice
            process.standardOutput = FileHandle.nullDevice
            process.standardError = FileHandle.nullDevice
            process.terminationHandler = { continuation.resume(returning: $0.terminationStatus == 0) }
            do { try process.run() } catch { continuation.resume(returning: false) }
        }
    }

    static func setSleepDisabled(_ disabled: Bool) async -> Bool {
        guard await run("/usr/bin/sudo", ["-n", "/usr/bin/pmset", "-a", "disablesleep", disabled ? "1" : "0"])
        else { return false }
        // The kernel flag can lag the command slightly.
        for _ in 0..<20 {
            if sleepDisabled == disabled { return true }
            try? await Task.sleep(for: .milliseconds(100))
        }
        return false
    }

    /// Shows the macOS password prompt. The password goes to macOS, never to this app.
    static func installSleepRule() async -> Bool {
        await run("/usr/bin/osascript", [
            "-e", "on run argv",
            "-e", "do shell script (item 1 of argv) with prompt \"Pocket Claude needs permission, once, to keep this Mac awake with the lid closed.\" with administrator privileges",
            "-e", "end run",
            SleepRule.installScript(uid: getuid()),
        ])
    }

    static var claudePath: String? {
        let home = NSHomeDirectory()
        return ["/opt/homebrew/bin/claude", "\(home)/.local/bin/claude", "/usr/local/bin/claude"]
            .first { FileManager.default.isExecutableFile(atPath: $0) }
    }

    /// Apps opened from Finder don't get the shell's PATH. API-key variables are dropped
    /// because Remote Control refuses to start when they override the claude.ai login.
    static var claudeEnvironment: [String: String] {
        var env = ProcessInfo.processInfo.environment
            .filter { !$0.key.hasPrefix("CLAUDE") && !$0.key.hasPrefix("ANTHROPIC") }
        env["PATH"] = "/opt/homebrew/bin:\(NSHomeDirectory())/.local/bin:/usr/local/bin:/usr/bin:/bin:/usr/sbin:/sbin"
        return env
    }
}

/// What the welcome needs to know about Claude Code on this Mac.
enum ClaudeCode: Equatable {
    case checking, missing, signedOut, ready

    static func check(claude: String? = Mac.claudePath) async -> ClaudeCode {
        guard let claude else { return .missing }
        return await Mac.run(claude, ["auth", "status"], environment: Mac.claudeEnvironment) ? .ready : .signedOut
    }
}
