import SwiftUI

/// The laptop's colour when it is ready and when it is asleep. Blue always means "getting ready" and orange always
/// means "I need help", so no theme may look like those two: someone could close the lid too early.
enum Theme: String, CaseIterable {
    case mint, lime, lavender, rose

    var name: String { rawValue.capitalized }

    /// Top and bottom of the screen. Dark enough for the white face to show.
    var ready: [Color] {
        switch self {
        case .mint: [Color(red: 0.27, green: 0.76, blue: 0.55), Color(red: 0.10, green: 0.56, blue: 0.42)]
        case .lime: [Color(red: 0.58, green: 0.76, blue: 0.24), Color(red: 0.36, green: 0.55, blue: 0.10)]
        case .lavender: [Color(red: 0.70, green: 0.54, blue: 0.96), Color(red: 0.50, green: 0.33, blue: 0.80)]
        case .rose: [Color(red: 0.96, green: 0.52, blue: 0.70), Color(red: 0.80, green: 0.30, blue: 0.52)]
        }
    }

    var asleep: [Color] {
        switch self {
        case .mint: [Color(red: 0.42, green: 0.45, blue: 0.68), Color(red: 0.27, green: 0.29, blue: 0.50)]
        case .lime: [Color(red: 0.42, green: 0.47, blue: 0.35), Color(red: 0.27, green: 0.31, blue: 0.22)]
        case .lavender: [Color(red: 0.45, green: 0.40, blue: 0.54), Color(red: 0.30, green: 0.25, blue: 0.38)]
        case .rose: [Color(red: 0.52, green: 0.39, blue: 0.45), Color(red: 0.36, green: 0.25, blue: 0.30)]
        }
    }
}

extension EnvironmentValues {
    private struct ThemeKey: EnvironmentKey { static let defaultValue = Theme.mint }
    var theme: Theme {
        get { self[ThemeKey.self] }
        set { self[ThemeKey.self] = newValue }
    }
}

enum Appearance: String, CaseIterable {
    case automatic, light, dark

    var name: String { self == .automatic ? "Same as Mac" : rawValue.capitalized }

    /// nil follows the Mac.
    var native: NSAppearance? {
        switch self {
        case .automatic: nil
        case .light: NSAppearance(named: .aqua)
        case .dark: NSAppearance(named: .darkAqua)
        }
    }
}

/// Makes the surrounding window light or dark. Not `NSApp.appearance`: that could also reach the laptop in the
/// menu bar, which has to match the menu bar and not the window.
struct WindowAppearance: NSViewRepresentable {
    var appearance: Appearance

    func makeNSView(context: Context) -> Probe { Probe() }
    func updateNSView(_ view: Probe, context: Context) { view.wanted = appearance }

    final class Probe: NSView {
        var wanted = Appearance.automatic { didSet { apply() } }
        override func viewDidMoveToWindow() {
            super.viewDidMoveToWindow()
            apply()
        }
        private func apply() { window?.appearance = wanted.native }
    }
}
