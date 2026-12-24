# Design brief

The brief the panel was built from. Use it when changing the look. The Windows app in `windows` follows the same brief, with a system tray icon in place of the menu bar.

```text
<context>
Pocket Claude is a macOS menu bar app in SwiftUI. One switch keeps a MacBook awake
with its lid closed and connects Claude Code to the owner's phone. The owner opens
the panel for a few seconds, often while packing a bag.
</context>

<task>
Design the panel in Sources/PanelView.swift so that anyone can answer two questions
within two seconds: "Is it on?" and "Can I close the lid?"
</task>

<requirements>
- Lead with a small laptop character. Asleep means off. Awake means on.
- Show one headline and one sentence under it that says what to do next.
- Show one switch. Everything else is quieter than the switch.
- Use everyday words. Never show "caffeinate", "pmset", "server" or "process".
- When something needs the owner, show one button that fixes it.
- Never rely on colour alone: the face, the headline and the icon change too.
- Use the system font, system controls, light and dark mode, and VoiceOver labels.
- Move only when the state changes. The waiting dots are the one exception.
- Nothing may keep moving when the panel is closed. It would heat the Mac in the bag.
- Respect Reduce Motion: fades only, no hop, still dots.
</requirements>

<scope>
Change only the view files. Add no dependencies. Anything that is not needed every day belongs in Settings.
</scope>

<done>
Every state renders without clipped text in light and dark mode.
"You can close the lid" appears only when the Mac stays awake and the phone is connected.
</done>
```
