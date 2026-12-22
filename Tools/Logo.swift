// The app icon and the README banner. Both show the laptop peeking out of a jeans pocket.
import SwiftUI

enum Denim {
    static let fabric = LinearGradient(colors: [Color(red: 0.25, green: 0.42, blue: 0.72), Color(red: 0.13, green: 0.25, blue: 0.50)],
                                       startPoint: .top, endPoint: .bottom)
    static let thread = Color(red: 1.0, green: 0.78, blue: 0.42)
}

/// A pocket whose top edge dips in the middle. Reaches the bottom and sides of its frame.
struct PocketFront: Shape {
    var edge: CGFloat
    var dip: CGFloat

    func path(in rect: CGRect) -> Path {
        var path = opening(in: rect, inset: 0)
        path.addLine(to: CGPoint(x: rect.maxX, y: rect.maxY))
        path.addLine(to: CGPoint(x: rect.minX, y: rect.maxY))
        path.closeSubpath()
        return path
    }

    func opening(in rect: CGRect, inset: CGFloat) -> Path {
        Path { path in
            let y = rect.minY + edge + inset
            path.move(to: CGPoint(x: rect.minX, y: y))
            path.addQuadCurve(to: CGPoint(x: rect.maxX, y: y), control: CGPoint(x: rect.midX, y: y + dip * 2))
        }
    }
}

struct Seam: Shape {
    var pocket: PocketFront
    var inset: CGFloat
    func path(in rect: CGRect) -> Path { pocket.opening(in: rect, inset: inset) }
}

/// The laptop's screen and face, drawn for a 610-point width.
struct PeekingLaptop: View {
    var bold = false // bigger features for tiny icons

    var body: some View {
        RoundedRectangle(cornerRadius: 62, style: .continuous)
            .fill(LinearGradient(colors: LaptopView.colors(for: .ready), startPoint: .top, endPoint: .bottom))
            .overlay(alignment: .top) {
                VStack(spacing: bold ? 26 : 30) {
                    HStack(spacing: bold ? 150 : 170) {
                        ForEach(0..<2, id: \.self) { _ in
                            Capsule().frame(width: bold ? 74 : 50, height: bold ? 116 : 82)
                        }
                    }
                    if !bold {
                        Smile().stroke(style: StrokeStyle(lineWidth: 20, lineCap: .round)).frame(width: 136, height: 44)
                    }
                }
                .foregroundStyle(.white)
                .padding(.top, bold ? 92 : 78)
            }
            .overlay(RoundedRectangle(cornerRadius: 62, style: .continuous).strokeBorder(.white.opacity(0.35), lineWidth: 6))
            .frame(width: 610, height: 460)
    }
}

private struct Smile: Shape {
    func path(in rect: CGRect) -> Path {
        Path { path in
            path.move(to: CGPoint(x: rect.minX, y: rect.minY))
            path.addQuadCurve(to: CGPoint(x: rect.maxX, y: rect.minY), control: CGPoint(x: rect.midX, y: rect.maxY * 2))
        }
    }
}

struct AppIconView: View {
    /// Stitches and rivets turn to mush at small sizes, so tiny icons leave them out.
    var small: Bool
    private var pocket: PocketFront { PocketFront(edge: 440, dip: 34) }

    var body: some View {
        ZStack(alignment: .top) {
            LinearGradient(colors: [Color(red: 1, green: 0.97, blue: 0.91), Color(red: 1, green: 0.87, blue: 0.68)],
                           startPoint: .top, endPoint: .bottom)
            PeekingLaptop(bold: small).offset(y: small ? 120 : 136)
            pocket.fill(Denim.fabric).shadow(color: .black.opacity(0.35), radius: 18, y: -6)
            if !small {
                ForEach([44, 92], id: \.self) { inset in
                    Seam(pocket: pocket, inset: inset)
                        .stroke(Denim.thread, style: StrokeStyle(lineWidth: 10, lineCap: .round, dash: [30, 22], dashPhase: 12))
                }
                HStack { rivet; Spacer(); rivet }.padding(.horizontal, 74).offset(y: 604)
            }
        }
        .frame(width: 824, height: 824)
        .clipShape(RoundedRectangle(cornerRadius: 186, style: .continuous))
        .frame(width: 1024, height: 1024)
    }

    private var rivet: some View {
        Circle()
            .fill(RadialGradient(colors: [Color(red: 1, green: 0.85, blue: 0.62), Color(red: 0.75, green: 0.45, blue: 0.22)],
                                 center: .topLeading, startRadius: 4, endRadius: 56))
            .frame(width: 54, height: 54)
    }
}

/// Transparent above the pocket, so it suits GitHub's light and dark pages.
struct BannerView: View {
    var body: some View {
        ZStack(alignment: .top) {
            PeekingLaptop().scaleEffect(0.62, anchor: .top).offset(x: 350, y: 6)
            ZStack {
                RoundedRectangle(cornerRadius: 44, style: .continuous).fill(Denim.fabric)
                    .shadow(color: .black.opacity(0.3), radius: 10, y: -3)
                RoundedRectangle(cornerRadius: 30, style: .continuous).inset(by: 18)
                    .stroke(Denim.thread, style: StrokeStyle(lineWidth: 4, lineCap: .round, dash: [14, 11]))
                VStack(alignment: .leading, spacing: 12) {
                    Text("Pocket Claude").font(.system(size: 84, weight: .bold, design: .rounded)).tracking(-1.5)
                    Text("Your Mac stays awake in your bag. Claude answers on your phone.")
                        .font(.system(size: 31, weight: .medium, design: .rounded))
                }
                .foregroundStyle(.white)
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(.leading, 72)
            }
            .frame(height: 260)
            .padding(.top, 174)
            .padding([.horizontal, .bottom], 12)
        }
        .frame(width: 1280, height: 446)
    }
}
