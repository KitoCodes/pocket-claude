// The picture behind the icons in the download's window. Tools/disk-image.applescript puts the icons on it.
import SwiftUI

struct DiskImageView: View {
    private var pocket: PocketFront { PocketFront(edge: 316, dip: 12) }

    var body: some View {
        ZStack {
            LinearGradient(colors: [Color(red: 1, green: 0.97, blue: 0.91), Color(red: 1, green: 0.87, blue: 0.68)],
                           startPoint: .top, endPoint: .bottom)
            pocket.fill(Denim.fabric)
            Seam(pocket: pocket, inset: 12)
                .stroke(Denim.thread, style: StrokeStyle(lineWidth: 3, lineCap: .round, dash: [9, 7]))
            VStack(spacing: 6) {
                Text("Drag the laptop into Applications").font(.system(size: 26, weight: .bold, design: .rounded))
                Text("Then open Pocket Claude from there.").font(.system(size: 15, weight: .medium, design: .rounded))
            }
            .foregroundStyle(Color(red: 0.13, green: 0.20, blue: 0.38))
            .position(x: 300, y: 62)
            Image(systemName: "arrow.right")
                .font(.system(size: 44, weight: .bold)).foregroundStyle(Color(red: 0.25, green: 0.42, blue: 0.72))
                .position(x: 300, y: 208)
            FirstOpenNote().foregroundStyle(Color(red: 1, green: 0.97, blue: 0.91)).position(x: 300, y: 388)
        }
        .frame(width: 600, height: 440)
    }
}
