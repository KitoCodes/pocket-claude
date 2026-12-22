import AppKit

/// The menu bar version of the logo. The shape tells the state, because macOS picks the colour:
/// tucked into the pocket when off, peeking out when on, an exclamation mark when it needs help.
enum MenuBarGlyph {
    enum Look: CaseIterable { case tuckedIn, peeking, needsHelp }

    static func look(for mood: PanelState.Mood) -> Look {
        switch mood {
        case .asleep: .tuckedIn
        case .waking, .ready: .peeking
        case .needsHelp: .needsHelp
        }
    }

    static func image(_ look: Look) -> NSImage {
        let image = NSImage(size: NSSize(width: 18, height: 18), flipped: true) { _ in
            draw(look)
            return true
        }
        image.isTemplate = true
        return image
    }

    private static func draw(_ look: Look) {
        guard let context = NSGraphicsContext.current else { return }
        NSColor.black.setFill()
        NSColor.black.setStroke()

        let laptop = NSRect(x: 2.5, y: look == .tuckedIn ? 5 : 1, width: 13, height: 10)
        NSBezierPath(roundedRect: laptop, xRadius: 2.2, yRadius: 2.2).fill()

        // Everything from here to the pocket is cut out of the laptop.
        context.compositingOperation = .destinationOut
        switch look {
        case .tuckedIn: break
        case .peeking:
            for x in [5.4, 10.8] { capsule(x: x, y: 3.2, width: 1.8, height: 3.4) }
        case .needsHelp:
            capsule(x: 8, y: 2.3, width: 2, height: 3.4)
            capsule(x: 8, y: 6.4, width: 2, height: 2)
        }
        let pocket = pocketPath()
        pocket.lineWidth = 2.4 // half falls outside: a gap that keeps laptop and pocket apart
        pocket.stroke()
        context.compositingOperation = .sourceOver
        pocket.fill()
    }

    private static func capsule(x: Double, y: Double, width: Double, height: Double) {
        NSBezierPath(roundedRect: NSRect(x: x, y: y, width: width, height: height), xRadius: width / 2, yRadius: width / 2).fill()
    }

    private static func pocketPath() -> NSBezierPath {
        let path = NSBezierPath()
        path.move(to: NSPoint(x: 1.5, y: 9.5))
        path.curve(to: NSPoint(x: 16.5, y: 9.5), controlPoint1: NSPoint(x: 6, y: 11), controlPoint2: NSPoint(x: 12, y: 11))
        path.line(to: NSPoint(x: 16.1, y: 14))
        path.curve(to: NSPoint(x: 9, y: 17.5), controlPoint1: NSPoint(x: 15.9, y: 15.8), controlPoint2: NSPoint(x: 12, y: 16.6))
        path.curve(to: NSPoint(x: 1.9, y: 14), controlPoint1: NSPoint(x: 6, y: 16.6), controlPoint2: NSPoint(x: 2.1, y: 15.8))
        path.close()
        return path
    }
}
