import SwiftUI

/// The laptop character: eyes closed when asleep, open when awake.
struct LaptopView: View {
    var mood: PanelState.Mood
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var arrivals = 0 // how many times it has become ready

    static func colors(for mood: PanelState.Mood) -> [Color] {
        switch mood {
        case .asleep: [Color(red: 0.42, green: 0.45, blue: 0.68), Color(red: 0.27, green: 0.29, blue: 0.50)]
        case .waking: [Color(red: 0.36, green: 0.62, blue: 0.95), Color(red: 0.20, green: 0.42, blue: 0.82)]
        case .ready: [Color(red: 0.27, green: 0.76, blue: 0.55), Color(red: 0.10, green: 0.56, blue: 0.42)]
        case .needsHelp: [Color(red: 0.98, green: 0.67, blue: 0.30), Color(red: 0.88, green: 0.45, blue: 0.16)]
        }
    }

    var body: some View {
        VStack(spacing: 0) {
            ZStack {
                RoundedRectangle(cornerRadius: 12, style: .continuous)
                    .fill(LinearGradient(colors: Self.colors(for: mood), startPoint: .top, endPoint: .bottom))
                face
            }
            .frame(width: 104, height: 68)
            UnevenRoundedRectangle(bottomLeadingRadius: 7, bottomTrailingRadius: 7, style: .continuous)
                .fill(Color(white: 0.72))
                .overlay(alignment: .top) {
                    Capsule().fill(Color(white: 0.55)).frame(width: 24, height: 3)
                }
                .frame(width: 132, height: 9)
        }
        .overlay(alignment: .topTrailing) { badge.offset(x: 4, y: -12) }
        // One small hop when it's safe to close the lid.
        .keyframeAnimator(initialValue: 1.0, trigger: arrivals) { laptop, scale in
            laptop.scaleEffect(scale, anchor: .bottom)
        } keyframes: { _ in
            CubicKeyframe(1.05, duration: 0.12)
            SpringKeyframe(1, duration: 0.45, spring: Spring(response: 0.35, dampingRatio: 0.7))
        }
        .onChange(of: mood) { _, new in
            if new == .ready, !reduceMotion { arrivals += 1 }
        }
        .accessibilityHidden(true) // the headline says the same thing in words
    }

    private var face: some View {
        VStack(spacing: 7) {
            HStack(spacing: 22) { eye; eye }
            Group {
                switch mood {
                case .asleep: Capsule().frame(width: 9, height: 3)
                case .waking: Circle().frame(width: 8, height: 8)
                case .ready: Curve(up: false).stroke(style: line).frame(width: 22, height: 8)
                case .needsHelp: Curve(up: true).stroke(style: line).frame(width: 16, height: 5)
                }
            }
            .frame(height: 9)
        }
        .foregroundStyle(.white)
    }

    @ViewBuilder private var eye: some View {
        if mood == .asleep {
            Curve(up: false).stroke(style: line).frame(width: 13, height: 5).frame(width: 13, height: 13)
                .transition(.opacity.animation(.easeOut(duration: 0.1)))
        } else {
            Capsule().frame(width: 9, height: 13).frame(width: 13)
                .transition(EyeOpening(reduceMotion: reduceMotion).animation(.easeOut(duration: 0.2)))
        }
    }

    @ViewBuilder private var badge: some View {
        switch mood {
        case .asleep: badge(Image(systemName: "zzz"))
        case .waking: badge(WaitingDots())
        case .ready: badge(Image(systemName: "antenna.radiowaves.left.and.right"))
        case .needsHelp: badge(Image(systemName: "exclamationmark"))
        }
    }

    private func badge(_ content: some View) -> some View {
        content
            .font(.system(size: 13, weight: .bold))
            .foregroundStyle(.white)
            .frame(width: 28, height: 28)
            .background(Self.colors(for: mood)[1], in: Circle())
            .overlay(Circle().strokeBorder(.white, lineWidth: 2))
    }

    private var line: StrokeStyle { StrokeStyle(lineWidth: 3, lineCap: .round) }
}

/// Eyelids: the eye grows from a 3-point slit to its full 13 points.
private struct EyeOpening: Transition {
    var reduceMotion: Bool

    func body(content: Content, phase: TransitionPhase) -> some View {
        content
            .scaleEffect(y: phase.isIdentity || reduceMotion ? 1 : 3 / 13)
            .opacity(phase.isIdentity ? 1 : 0)
    }
}

/// A simple arc: a smile, or a frown when `up` is true.
private struct Curve: Shape {
    var up: Bool

    func path(in rect: CGRect) -> Path {
        let ends = up ? rect.maxY : rect.minY
        let middle = up ? rect.minY - rect.height : rect.maxY + rect.height
        return Path { path in
            path.move(to: CGPoint(x: rect.minX, y: ends))
            path.addQuadCurve(to: CGPoint(x: rect.maxX, y: ends), control: CGPoint(x: rect.midX, y: middle))
        }
    }
}
