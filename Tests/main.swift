import Foundation

var failures = 0
@MainActor func check(_ name: String, _ passed: Bool) {
    print(passed ? "ok    \(name)" : "FAIL  \(name)")
    if !passed { failures += 1 }
}

// Claude's messages
check("consent question", RemoteSignal.detect(in: "visit claude.ai/code in a browser\nEnable Remote Control? (y/n) \nRemote Control did not start") == .needsConsent)
check("untrusted folder", RemoteSignal.detect(in: "Error: Workspace not trusted.") == .needsTrust)
check("signed out", RemoteSignal.detect(in: "You must be logged in to use Remote Control.") == .needsLogin)
check("connected", RemoteSignal.detect(in: "Continue at https://claude.ai/code/session_1") == .connected)
let served = "Error: This folder is already served by the Claude app on this device. Turn Remote Control off for it there first."
check("Claude app already serving", RemoteSignal.detect(in: served) == .servedByClaudeApp)
check("another terminal serving is not the same", RemoteSignal.detect(in: "This folder is already served by another Claude Code on this device. Stop it first.") == nil)
check("unknown output", RemoteSignal.detect(in: "starting") == nil)

let tail = OutputTail()
tail.append(Data("https://claude.ai/co".utf8)); tail.append(Data("de?environment=1\n".utf8))
check("address split across reads", tail.signal == .connected)
tail.append(Data(String(repeating: "x", count: 20_000).utf8)); tail.append(Data("\n\u{1B}[31mlast words\u{1B}[0m\n\n".utf8))
check("stays connected after long output", tail.signal == .connected)
check("last line without colour codes", tail.lastLine == "last words")

// Safety
func power(_ percent: Int?, battery: Bool = true, lid: Bool = true, _ heat: ProcessInfo.ThermalState = .nominal) -> PowerReading {
    PowerReading(batteryPercent: percent, onBattery: battery, lidClosed: lid, thermal: heat)
}
check("runs at 16%", Safety.reasonToStop(power(16)) == nil)
check("stops at 15%", Safety.reasonToStop(power(15)) != nil)
check("your own battery limit", Safety.reasonToStop(power(30), minimumBattery: 30)?.contains("above 30%") == true && Safety.reasonToStop(power(31), minimumBattery: 30) == nil)
check("a broken saved limit can't switch it off", [0, -1, 99].allSatisfy { Safety.minimumBattery(saved: $0) == 15 } && Safety.minimumBattery(saved: 20) == 20)
check("low but plugged in is fine", Safety.reasonToStop(power(5, battery: false)) == nil)
check("no battery is fine", Safety.reasonToStop(power(nil, battery: false)) == nil)
check("stops when hot and closed", Safety.reasonToStop(power(80, .serious)) != nil && Safety.reasonToStop(power(80, .critical)) != nil)
check("hot but open is fine", Safety.reasonToStop(power(80, lid: false, .serious)) == nil)
check("warm and closed is fine", Safety.reasonToStop(power(80, .fair)) == nil)

let pieces = OutputTail()
for byte in "Ready ✓\n".utf8 { pieces.append(Data([byte])) }
check("letters split in two still read right", pieces.lastLine == "Ready ✓")

check("retry delays", [0, 1, 2, 3, 4, 5, 99].map(Retry.delay) == [5, 5, 10, 20, 40, 60, 60])

// What the panel promises
let ready = PanelState(isOn: true, remote: .connected, sleepDisabled: true)
check("says the lid can close when ready", ready.mood == .ready && ready.advice.contains("You can close the lid"))
let shared = PanelState(isOn: true, remote: .servedByClaudeApp, sleepDisabled: true)
check("ready when the Claude app serves", shared.mood == .ready && shared.fix == nil && shared.advice.contains("Claude app"))
let notReady: [PanelState] = [
    PanelState(), PanelState(sleepDisabled: true), PanelState(isOn: true, isBusy: true, remote: .connected, sleepDisabled: true),
    PanelState(isOn: true, remote: .connected), PanelState(isOn: true, remote: .starting, sleepDisabled: true),
    PanelState(isOn: true, remote: .retrying("x"), sleepDisabled: true), PanelState(isOn: true, remote: .needsSetup("x"), sleepDisabled: true),
]
check("never says so too early", notReady.allSatisfy { $0.mood != .ready && !$0.advice.contains("You can close") })
check("offers to fix a Mac that can't sleep", PanelState(sleepDisabled: true).fix == .restoreSleep && PanelState().fix == nil)
check("offers to finish setup", notReady[6].fix == .finishSetup)

// Turning off when nobody works
let now = Date(timeIntervalSince1970: 1_800_000_000)
let desk = FileManager.default.temporaryDirectory.appendingPathComponent("sessions-\(getpid())")
/// What the watch says about one agent, or about a file with this text. Process 7 started at noon and 8 is gone.
@MainActor func watch(_ status: String?, minutesAgo: Double = 0, pid: Int = 7, start: String = "Thu Jan 1 12:00:00 2026", text: String? = nil) throws -> Date? {
    try? FileManager.default.removeItem(at: desk)
    try FileManager.default.createDirectory(at: desk, withIntermediateDirectories: true)
    if let status {
        let file = text ?? #"{"pid":\#(pid),"status":"\#(status)","statusUpdatedAt":\#((now.timeIntervalSince1970 - minutesAgo * 60) * 1000),"procStart":"\#(start)"}"#
        try file.write(to: desk.appendingPathComponent("\(pid).json"), atomically: true, encoding: .utf8)
    }
    return WorkWatch.lastWork(in: desk, now: now) { $0 == 7 ? Date(timeIntervalSince1970: 1_767_268_800) : nil }
}
func ago(_ minutes: Double) -> Date { now.addingTimeInterval(-minutes * 60) }
check("a working agent counts, however long it takes", try watch("busy", minutesAgo: 500) == now)
check("a resting agent counts from when it stopped", try watch("idle", minutesAgo: 20) == ago(20))
check("a forgotten question or command doesn't count for ever", try ["waiting", "shell"].allSatisfy { try watch($0, minutesAgo: 90) == ago(90) })
check("an agent that is gone doesn't count", try watch("busy", pid: 8) == nil)
check("a leftover file can't speak for another program", try watch("busy", start: "Thu Jan 1 09:00:00 2026") == nil)
check("nobody running", try watch(nil) == nil)
check("stays on when it can't tell", try watch("new word", minutesAgo: 90) == now && watch("", text: "{") == now
      && watch("", text: #"{"pid":7,"status":"idle"}"#) == now && WorkWatch.lastWork(in: desk.appendingPathComponent("missing"), now: now) == now)
try? FileManager.default.removeItem(at: desk)
check("turns off after an hour, not before", WorkWatch.reasonToStop(lastWork: ago(59.9), now: now) == nil && WorkWatch.reasonToStop(lastWork: ago(60), now: now) != nil)
check("knows when a process started", WorkWatch.processStart(getpid()).map { abs($0.timeIntervalSinceNow) < 300 } == true && WorkWatch.processStart(-1) == nil)
check("only promises to turn off when idle if it will", PanelState().promise.contains("an hour") && !PanelState(turnsOffWhenIdle: false).promise.contains("an hour"))

// The password rule, checked by sudo's own validator
let rule = FileManager.default.temporaryDirectory.appendingPathComponent("pocket-rule-\(getpid())")
try (SleepRule.contents(uid: getuid()) + "\n").write(to: rule, atomically: true, encoding: .utf8)
try FileManager.default.setAttributes([.posixPermissions: 0o440], ofItemAtPath: rule.path)
check("sudo accepts the rule", await Mac.run("/usr/sbin/visudo", ["-cf", rule.path]))
try FileManager.default.removeItem(at: rule)

// Remote Control supervision, against a stand-in for claude
@MainActor func supervise(_ script: String, seconds: Double) async -> (states: [RemoteControl.State], runs: Int, pid: pid_t?, stopTime: Double) {
    let dir = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
    try! FileManager.default.createDirectory(at: dir, withIntermediateDirectories: true)
    defer { try? FileManager.default.removeItem(at: dir) }
    let fake = dir.appendingPathComponent("claude"), pidFile = dir.appendingPathComponent("pid")
    try! "#!/bin/sh\necho run >> runs\n\(script)\n".write(to: fake, atomically: true, encoding: .utf8)
    try! FileManager.default.setAttributes([.posixPermissions: 0o755], ofItemAtPath: fake.path)
    var states: [RemoteControl.State] = []
    let remote = RemoteControl(pidFile: pidFile, findClaude: { fake.path }) { states.append($0) }
    remote.start(in: dir)
    try? await Task.sleep(for: .seconds(seconds))
    let pid = (try? String(contentsOf: pidFile, encoding: .utf8)).flatMap { pid_t($0) }
    let began = Date()
    await remote.stop()
    let runs = ((try? String(contentsOf: dir.appendingPathComponent("runs"), encoding: .utf8)) ?? "").split(separator: "\n").count
    return (states, runs, pid, Date().timeIntervalSince(began))
}
async let steadyRun = supervise("echo https://claude.ai/code/x; exec sleep 30", seconds: 2)
async let droppedRun = supervise("echo https://claude.ai/code/x; sleep 1", seconds: 8)
async let consentRun = supervise("echo 'Enable Remote Control? (y/n)'; exit 1", seconds: 7)
async let stubbornRun = supervise("trap '' TERM; echo https://claude.ai/code/x; while :; do sleep 1; done", seconds: 2)
// The Claude app serves at first, then quits.
async let takeoverRun = supervise("if [ $(wc -l < runs) -lt 2 ]; then echo '\(served)'; sleep 1; exit 1; fi; echo https://claude.ai/code/x; exec sleep 30", seconds: 9)
let (steady, dropped, consent, stubborn, takeover) = await (steadyRun, droppedRun, consentRun, stubbornRun, takeoverRun)
check("connects, then stops", steady.states == [.starting, .connected, .stopped])
check("stopping ends the process", steady.pid.map { kill($0, 0) != 0 } == true)
check("reconnects after a drop", dropped.runs == 2 && dropped.states.contains(.retrying("Connection dropped.")))
check("takes over when the Claude app stops", takeover.states == [.starting, .servedByClaudeApp, .connected, .stopped])
check("asks for setup and keeps checking", consent.runs == 2 && consent.states.contains(.needsSetup("Press the button, then type y and press Enter.")))
check("force-stops a stuck process", stubborn.stopTime < 8 && stubborn.pid.map { kill($0, 0) != 0 } == true)

// What the welcome finds out about Claude Code
@MainActor func claudeCheck(exit code: Int) async throws -> ClaudeCode {
    let fake = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString)
    defer { try? FileManager.default.removeItem(at: fake) }
    try "#!/bin/sh\n[ \"$*\" = 'auth status' ] && exit \(code)\nexit 9\n".write(to: fake, atomically: true, encoding: .utf8)
    try FileManager.default.setAttributes([.posixPermissions: 0o755], ofItemAtPath: fake.path)
    return await ClaudeCode.check(claude: fake.path)
}
check("Claude Code is missing", await ClaudeCode.check(claude: nil) == .missing)
check("Claude Code is signed out", try await claudeCheck(exit: 1) == .signedOut)
check("Claude Code is ready", try await claudeCheck(exit: 0) == .ready)

// The setup window, against a stand-in for claude
let odd = FileManager.default.temporaryDirectory.appendingPathComponent("it's $HOME \(getpid())")
try FileManager.default.createDirectory(at: odd, withIntermediateDirectories: true)
let connect = SetupScript.connect(folder: odd.path).replacingOccurrences(of: "claude auth status", with: "true")
    .replacingOccurrences(of: "\nclaude remote-control", with: "\npwd > here")
check("setup opens the chosen folder, whatever its name", await Mac.run("/bin/zsh", ["-c", connect])
      && (try? String(contentsOf: odd.appendingPathComponent("here"), encoding: .utf8))?.contains("it's $HOME") == true)
try FileManager.default.removeItem(at: odd)
check("setup scripts start a login shell", [SetupScript.signIn, SetupScript.connect(folder: "/x")].allSatisfy { $0.hasPrefix("#!/bin/zsh -l\nexport PATH=") })

// The first time it opens
let settingsName = "pocket-claude-tests-\(getpid())"
let settings = UserDefaults(suiteName: settingsName)!
check("a new person gets the welcome", FirstOpen.needsWelcome(settings))
FirstOpen.welcomeSeen(settings)
check("the welcome shows only once", !FirstOpen.needsWelcome(settings))
settings.removePersistentDomain(forName: settingsName)
let app = URL(fileURLWithPath: "/Applications/Pocket Claude.app")
let homeCopy = URL(fileURLWithPath: "/Users/k/Applications/Pocket Claude.app")
check("starts when it is installed and alone", FirstOpen.problem(app: app, isReadOnly: false, openCopies: []) == nil)
check("asks to be installed when opened from the disk image", FirstOpen.problem(app: app, isReadOnly: true, openCopies: [homeCopy]) == .notInstalled)
check("the same copy twice closes quietly", FirstOpen.problem(app: app, isReadOnly: false, openCopies: [URL(fileURLWithPath: "/Applications/Pocket Claude.app/")]) == .alreadyOpen)
check("says where the other copy is", FirstOpen.problem(app: app, isReadOnly: false, openCopies: [homeCopy]) == .otherCopyOpen(homeCopy))

exit(failures == 0 ? 0 : 1)
