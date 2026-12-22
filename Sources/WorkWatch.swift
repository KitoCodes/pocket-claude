import Foundation

/// Works out when Claude last did something on this Mac, from the small status file Claude Code keeps for every
/// running agent. It reads only the process number, the status and two times, never the chats.
enum WorkWatch {
    static let sessions = FileManager.default.homeDirectoryForCurrentUser.appendingPathComponent(".claude/sessions")
    /// How long nobody may work before Pocket Claude turns itself off.
    static let limit: TimeInterval = 60 * 60

    static func reasonToStop(lastWork: Date, now: Date = .now) -> String? {
        now.timeIntervalSince(lastWork) >= limit ? "No Claude agent worked for an hour." : nil
    }

    /// nil when no agent is running. When it can't tell, it says "now", so real work is never cut off by a guess.
    static func lastWork(in folder: URL = sessions, now: Date = .now, startOf: (pid_t) -> Date? = processStart) -> Date? {
        guard let files = try? FileManager.default.contentsOfDirectory(at: folder, includingPropertiesForKeys: nil) else { return now }
        return files.filter { $0.pathExtension == "json" }.compactMap { file in
            // The file is named after the process. An agent that crashed leaves its file behind.
            guard let pid = pid_t(file.deletingPathExtension().lastPathComponent), let start = startOf(pid) else { return nil }
            guard let data = try? Data(contentsOf: file), let session = try? JSONDecoder().decode(Session.self, from: data) else { return now }
            // Process numbers get reused, so a leftover file must not speak for another program.
            if let recorded = session.start, abs(recorded.timeIntervalSince(start)) >= 2 { return nil }
            return session.lastWork(now: now)
        }.max()
    }

    /// nil when the process is gone.
    static func processStart(_ pid: pid_t) -> Date? {
        var info = proc_bsdinfo()
        let size = Int32(MemoryLayout<proc_bsdinfo>.size)
        guard proc_pidinfo(pid, PROC_PIDTBSDINFO, 0, &info, size) == size else { return nil }
        return Date(timeIntervalSince1970: Double(info.pbi_start_tvsec) + Double(info.pbi_start_tvusec) / 1_000_000)
    }

    private struct Session: Decodable {
        var status: String?
        var statusUpdatedAt: Double?
        var procStart: String?

        var start: Date? { procStart.flatMap { WorkWatch.startFormat.date(from: $0) } }

        func lastWork(now: Date) -> Date {
            // An open question or a command left running can stay for days, so those count only from when they began.
            guard let status, ["idle", "waiting", "shell"].contains(status),
                  let statusUpdatedAt, (1e12..<1e13).contains(statusUpdatedAt) else { return now }
            return min(now, Date(timeIntervalSince1970: statusUpdatedAt / 1000))
        }
    }

    private static let startFormat: DateFormatter = {
        let format = DateFormatter()
        format.locale = Locale(identifier: "en_US_POSIX")
        format.timeZone = TimeZone(identifier: "UTC")
        format.dateFormat = "EEE MMM d HH:mm:ss yyyy"
        return format
    }()
}
