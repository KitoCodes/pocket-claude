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

struct IconView: View {
    var body: some View {
        RoundedRectangle(cornerRadius: 186, style: .continuous)
            .fill(LinearGradient(colors: [Color(white: 1), Color(red: 0.86, green: 0.93, blue: 0.90)], startPoint: .top, endPoint: .bottom))
            .frame(width: 824, height: 824)
            .overlay { LaptopView(mood: .ready).scaleEffect(4.9).offset(y: 18) }
            .frame(width: 1024, height: 1024)
    }
}

let base = PanelState(sleepDisabled: true, batteryPercent: 87, onBattery: true, folderName: "OS")
func on(_ remote: RemoteControl.State) -> PanelState { var s = base; s.isOn = true; s.remote = remote; return s }
var off = base; off.sleepDisabled = false
var stopped = off; stopped.batteryPercent = 15
stopped.notice = "Turned off automatically. Battery is at 15%. Charge above 15% or plug in."
let states = [("off", off), ("connecting", on(.starting)), ("ready", on(.connected)),
              ("setup", on(.needsSetup("Press the button, then type y and press Enter."))),
              ("retrying", on(.retrying("Connection dropped."))), ("cant-sleep", base), ("low-battery", stopped)]

_ = NSApplication.shared
for (name, state) in states {
    for dark in [false, true] {
        let view = PanelView(state: state).background(Color(nsColor: .windowBackgroundColor))
        try png(view, scale: 2, dark: dark, to: folder.appendingPathComponent("\(name)-\(dark ? "dark" : "light").png"))
    }
}
let iconset = folder.appendingPathComponent("AppIcon.iconset")
try FileManager.default.createDirectory(at: iconset, withIntermediateDirectories: true)
for points in [16, 32, 128, 256, 512] {
    for scale in [1, 2] {
        let name = "icon_\(points)x\(points)\(scale == 2 ? "@2x" : "").png"
        try png(IconView(), scale: CGFloat(points * scale) / 1024, to: iconset.appendingPathComponent(name))
    }
}
