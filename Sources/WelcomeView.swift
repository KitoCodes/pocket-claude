import SwiftUI

/// Shown once, the first time Pocket Claude opens. Settings can open it again.
struct WelcomeView: View {
    var state: PanelState
    var claude: ClaudeCode
    var actions = PanelActions()
    var signIn: @MainActor () -> Void = {}
    /// Runs again every few seconds until Claude Code is ready, while its page is open.
    var checkClaude: @MainActor () async -> Void = {}
    var finish: @MainActor () -> Void = {}
    @State var step = 0
    static let steps = 5
    private static let claudeCodeGuide = URL(string: "https://code.claude.com/docs/en/setup")!

    var body: some View {
        WelcomeFrame(step: $step, count: Self.steps, continueIsMain: !needsSomething, lastButton: "Done", finish: finish) {
            VStack(spacing: 20) {
                switch step {
                case 0: hello
                case 1: claudeCode
                case 2: folder
                case 3: turnOn
                default: phone
                }
            }
        }
    }

    /// The page's own button comes before Continue until its job is done.
    private var needsSomething: Bool {
        switch step {
        case 1: claude == .missing || claude == .signedOut
        case 2: !state.hasFolder
        case 3: state.fix != nil
        default: false
        }
    }

    @ViewBuilder private var hello: some View {
        LaptopView(mood: .ready).scaleEffect(1.3).frame(height: 104).padding(.top, 48)
        WelcomeTitle(title: "Welcome to Pocket Claude", text: "Your Mac stays awake in your bag.\nClaude answers on your phone.")
        Text("Four small steps, and you're ready.").foregroundStyle(.secondary)
    }

    @ViewBuilder private var claudeCode: some View {
        WelcomeTitle(title: "First, Claude Code", text: "It's the helper that does the work on this Mac.")
        VStack(spacing: 16) {
            WelcomeRow(title: installed.title, text: installed.text) { mark(claude == .checking ? nil : claude != .missing) }
            WelcomeRow(title: signedIn.title, text: signedIn.text) { mark(claude == .checking ? nil : claude == .ready) }
        }
        .welcomeCard()
        switch claude {
        case .missing: BigButton("Get Claude Code") { NSWorkspace.shared.open(Self.claudeCodeGuide) }
        case .signedOut: BigButton("Sign In", action: signIn)
        case .checking, .ready: EmptyView()
        }
        if claude == .missing || claude == .signedOut {
            Text("I'll notice by myself when it's done.").font(.callout).foregroundStyle(.secondary)
        }
        Color.clear.frame(height: 0).task {
            while !Task.isCancelled {
                await checkClaude()
                try? await Task.sleep(for: .seconds(5))
            }
        }
    }

    private var installed: (title: String, text: String) {
        switch claude {
        case .checking: ("Claude Code", "Looking for it…")
        case .missing: ("Claude Code isn't here yet", "Get it from Claude's own page, then come back.")
        case .signedOut, .ready: ("Claude Code is installed", "Nothing to do here.")
        }
    }

    private var signedIn: (title: String, text: String) {
        switch claude {
        case .checking: ("Your Claude account", "Looking for it…")
        case .missing, .signedOut: ("Sign in to Claude", "Use the same account as on your phone. You need a paid Claude plan.")
        case .ready: ("You're signed in", "Nothing to do here.")
        }
    }

    /// The shape tells the answer as well as the colour. nil while it's still looking.
    private func mark(_ done: Bool?) -> some View {
        Image(systemName: done == nil ? "circle.dotted" : done == true ? "checkmark.circle.fill" : "exclamationmark.circle.fill")
            .font(.system(size: 26))
            .foregroundStyle(done == nil ? AnyShapeStyle(.secondary) : AnyShapeStyle(LaptopView.colors(for: done == true ? .ready : .needsHelp)[1]))
    }

    @ViewBuilder private var folder: some View {
        WelcomeTitle(title: "Pick a folder", text: "From your phone, Claude works in here.")
        VStack(spacing: 16) {
            WelcomeRow(title: state.hasFolder ? state.folderName : "No folder yet",
                       text: state.isOn ? "Turn the switch off to pick another one." : "You can change it later in Settings.") {
                Image(systemName: state.hasFolder ? "folder.fill" : "folder.badge.questionmark").font(.system(size: 26))
                    .foregroundStyle(LaptopView.colors(for: .waking)[1])
            }
            WelcomeRow(title: "Choose with care", text: "Claude can read and change what is inside. Pick one folder for your projects, not your whole Mac.") {
                Image(systemName: "hand.raised.fill").font(.system(size: 24))
                    .foregroundStyle(LaptopView.colors(for: .needsHelp)[1])
            }
        }
        .welcomeCard()
        Group {
            if state.hasFolder {
                Button("Pick Another Folder", action: actions.chooseFolder).controlSize(.large)
            } else {
                BigButton("Choose a Folder", action: actions.chooseFolder)
            }
        }
        .disabled(state.isOn || state.isBusy)
    }

    @ViewBuilder private var turnOn: some View {
        WelcomeTitle(title: "Flip the switch", text: "The first time, your Mac asks for its password.")
        VStack(spacing: 16) {
            WelcomeRow(title: "Why the password?", text: "macOS wants your OK before an app may switch sleep off and on. That is all it allows. I never see the password.") {
                Image(systemName: "lock.fill").font(.system(size: 24)).foregroundStyle(LaptopView.colors(for: .waking)[1])
            }
            WelcomeRow(title: "Claude may ask you something", text: "A button then shows up here. Press it and answer in the new window. When Claude is ready, press Control+C and close that window.") {
                Image(systemName: "questionmark.bubble.fill").font(.system(size: 24)).foregroundStyle(LaptopView.colors(for: .waking)[1])
            }
        }
        .welcomeCard()
        VStack(spacing: 12) {
            PhoneSwitch(state: state, setOn: actions.setOn)
            WelcomeRow(title: state.headline, text: state.notice ?? state.advice) {
                LaptopView(mood: state.mood).scaleEffect(0.36).frame(width: 52, height: 40)
            }
            FixButton(state: state, actions: actions)
        }
    }

    @ViewBuilder private var phone: some View {
        WelcomeTitle(title: "Now your phone", text: "Do this once. After that, just flip the switch.")
        VStack(spacing: 16) {
            WelcomeRow(title: "Get the Claude app", text: "Sign in with the same account as on this Mac.") { number(1) }
            WelcomeRow(title: "Open Code, then Pocket Claude", text: "It shows up when the switch is on.") { number(2) }
            WelcomeRow(title: "Wait for the green smile", text: "Then close the lid. Your Mac needs internet, so turn on your phone's hotspot when you leave Wi\u{2011}Fi.") { number(3) }
        }
        .welcomeCard()
        WelcomeRow(title: "Turning it off", text: "Flip the switch here. Or ask Claude on your phone to run open pocketclaude://off") {
            Image(systemName: "moon.zzz.fill").font(.system(size: 22)).foregroundStyle(LaptopView.colors(for: .asleep)[0])
        }
        .padding(.horizontal, 14)
    }

    private func number(_ number: Int) -> some View {
        Text("\(number)").font(.body.weight(.bold)).foregroundStyle(.white)
            .frame(width: 28, height: 28)
            .background(LaptopView.colors(for: .ready)[1], in: Circle())
    }
}
