// Draws the app icon and a picture of every panel state, light and dark.
import AppKit
import SwiftUI

let folder = URL(fileURLWithPath: CommandLine.arguments[1])

@MainActor func png(_ view: some View, scale: CGFloat, dark: Bool = false, to url: URL) throws {
    let host = NSHostingView(rootView: view)
    // Controls only draw their real look inside a window.
    let window = NSWindow(contentRect: .zero, styleMask: .borderless, backing: .buffered, defer: false)
    window.appearance = NSAppearance(named: dark ? .darkAqua : .aqua)
    window.backgroundColor = .clear
    window.contentView = host
    let size = host.fittingSize
    window.setContentSize(size)
    host.layoutSubtreeIfNeeded()
    RunLoop.main.run(until: .now + 0.1)
    let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: Int(size.width * scale), pixelsHigh: Int(size.height * scale),
                                  bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
                                  colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    bitmap.size = size
    host.cacheDisplay(in: host.bounds, to: bitmap)
    try bitmap.representation(using: .png, properties: [:])!.write(to: url)
}

/// The menu bar icon in every state, on light and dark menu bars.
struct GlyphSheet: View {
    var body: some View {
        VStack(spacing: 0) {
            ForEach([Color.white, Color.black], id: \.self) { bar in
                HStack(spacing: 18) {
                    ForEach(MenuBarGlyph.Look.allCases, id: \.self) { Image(nsImage: MenuBarGlyph.image($0)) }
                }
                .foregroundStyle(bar == .white ? .black : .white)
                .padding(8)
                .background(bar)
            }
        }
    }
}

let base = PanelState(sleepDisabled: true, batteryPercent: 87, onBattery: true, folderName: "Projects")
func on(_ remote: RemoteControl.State) -> PanelState { var s = base; s.isOn = true; s.remote = remote; return s }
var off = base; off.sleepDisabled = false
var stopped = off; stopped.batteryPercent = 15
var idle = off; idle.notice = "Turned off automatically. No Claude agent worked for an hour."
stopped.notice = "Turned off automatically. Battery is at 15%. Charge above 15% or plug in."
let states = [("off", off), ("connecting", on(.starting)), ("ready", on(.connected)), ("ready-claude-app", on(.servedByClaudeApp)),
              ("setup", on(.needsSetup("Press the button, then type y and press Enter."))),
              ("retrying", on(.retrying("Connection dropped."))), ("cant-sleep", base), ("low-battery", stopped), ("idle", idle)]

_ = NSApplication.shared
for (name, state) in states {
    for dark in [false, true] {
        let view = PanelView(state: state)
            .background(Color(nsColor: .windowBackgroundColor))
            .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))
        try png(view, scale: 2, dark: dark, to: folder.appendingPathComponent("\(name)-\(dark ? "dark" : "light").png"))
    }
}
for dark in [false, true] {
    let settings = SettingsView(theme: .constant(.mint), appearance: .constant(.automatic), minimumBattery: .constant(15), turnsOffWhenIdle: .constant(true), showsWindowAtStart: .constant(true), folderName: "Projects", opensAtLogin: false)
        .background(Color(nsColor: .windowBackgroundColor))
        .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))
    try png(settings, scale: 2, dark: dark, to: folder.appendingPathComponent("settings-\(dark ? "dark" : "light").png"))
}
for theme in Theme.allCases {
    for (name, state) in [("off", off), ("connecting", on(.starting)), ("ready", on(.connected))] {
        for dark in [false, true] {
            let view = PanelView(state: state).environment(\.theme, theme)
                .background(Color(nsColor: .windowBackgroundColor))
                .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))
            try png(view, scale: 2, dark: dark, to: folder.appendingPathComponent("theme-\(theme.rawValue)-\(name)-\(dark ? "dark" : "light").png"))
        }
    }
}
try png(BannerView(), scale: 2, to: folder.appendingPathComponent("banner.png"))
for step in OpenStep.Step.allCases {
    for dark in [false, true] {
        try png(OpenStep(step: step, app: "Pocket Claude"), scale: 2, dark: dark,
                to: folder.appendingPathComponent("open-\(step.rawValue)-\(dark ? "dark" : "light").png"))
    }
}
for scale in [1, 2] { try png(DiskImageView(), scale: CGFloat(scale), to: folder.appendingPathComponent("disk-image@\(scale)x.png")) }
try png(GlyphSheet(), scale: 6, to: folder.appendingPathComponent("menu-bar.png"))
var new = off; new.hasFolder = false; new.folderName = "Choose…"
let welcomes: [(String, Int, PanelState, ClaudeCode)] = [
    ("1", 0, new, .checking), ("2-checking", 1, new, .checking), ("2-missing", 1, new, .missing), ("2-signed-out", 1, new, .signedOut),
    ("2", 1, new, .ready), ("3-no-folder", 2, new, .ready), ("3", 2, off, .ready), ("4", 3, off, .ready), ("4-ready", 3, on(.connected), .ready),
    ("4-setup", 3, on(.needsSetup("Press the button, then type y and press Enter.")), .ready), ("4-low-battery", 3, stopped, .ready), ("5", 4, off, .ready),
]
for (name, step, state, claude) in welcomes {
    for dark in [false, true] {
        let welcome = WelcomeView(state: state, claude: claude, step: step)
            .background(Color(nsColor: .windowBackgroundColor))
            .clipShape(RoundedRectangle(cornerRadius: 14, style: .continuous))
        try png(welcome, scale: 2, dark: dark, to: folder.appendingPathComponent("welcome-\(name)-\(dark ? "dark" : "light").png"))
    }
}
let iconset = folder.appendingPathComponent("AppIcon.iconset")
try FileManager.default.createDirectory(at: iconset, withIntermediateDirectories: true)
for points in [16, 32, 128, 256, 512] {
    for scale in [1, 2] {
        let name = "icon_\(points)x\(points)\(scale == 2 ? "@2x" : "").png"
        try png(AppIconView(small: points * scale <= 64), scale: CGFloat(points * scale) / 1024, to: iconset.appendingPathComponent(name))
    }
}
