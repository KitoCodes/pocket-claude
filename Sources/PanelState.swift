/// Everything the panel shows, worked out from plain values so it can be tested.
struct PanelState: Equatable {
    var isOn = false
    var isBusy = false
    var remote: RemoteControl.State = .stopped
    var sleepDisabled = false
    var batteryPercent: Int?
    var onBattery = false
    var minimumBattery = Safety.defaultMinimumBattery
    var turnsOffWhenIdle = true
    var folderName = ""
    var hasFolder = true
    var notice: String?

    enum Mood: Equatable { case asleep, waking, ready, needsHelp }
    enum Fix: Equatable { case finishSetup, restoreSleep }

    var mood: Mood {
        if isBusy { return .waking }
        guard isOn else { return sleepDisabled ? .needsHelp : .asleep }
        guard sleepDisabled else { return .needsHelp }
        switch remote {
        case .connected, .servedByClaudeApp: return .ready
        case .needsSetup: return .needsHelp
        case .stopped, .starting, .retrying: return .waking
        }
    }

    var headline: String {
        if isBusy { return "One moment…" }
        guard isOn else { return sleepDisabled ? "I can't fall asleep" : "Fast asleep" }
        guard sleepDisabled else { return "I might doze off" }
        switch remote {
        case .connected, .servedByClaudeApp: return "Ready for your bag"
        case .needsSetup: return "I need your help"
        case .stopped, .starting: return "Getting ready…"
        case .retrying: return "Trying again…"
        }
    }

    var advice: String {
        if isBusy { return "This takes a few seconds." }
        guard isOn else {
            return sleepDisabled
                ? "Something told your Mac to never sleep. It would stay awake in your bag."
                : "Flip the switch to use Claude from your phone."
        }
        guard sleepDisabled else { return "Something let your Mac sleep again. Turn me off and on." }
        switch remote {
        case .connected: return "You can close the lid. On your phone, open Claude, then Code."
        case .servedByClaudeApp: return "You can close the lid. The Claude app on this Mac is answering your phone. Keep it open."
        case .needsSetup(let step): return step
        case .stopped, .starting: return "Keep the lid open until I say I'm ready."
        case .retrying(let reason): return "\(reason) I'll keep trying."
        }
    }

    var fix: Fix? {
        if isBusy { return nil }
        if !isOn, sleepDisabled { return .restoreSleep }
        if isOn, case .needsSetup = remote { return .finishSetup }
        return nil
    }

    var promise: String {
        turnsOffWhenIdle
            ? "I turn off by myself at \(minimumBattery)% battery, after an hour without work, or if I get too hot in your bag."
            : "I turn off by myself at \(minimumBattery)% battery, or if I get too hot in your bag."
    }

    var batteryText: String? {
        batteryPercent.map { "\($0)%\(onBattery ? "" : ", plugged in")" }
    }
}
