<p align="center">
  <img src="docs/banner.png" width="820" alt="Pocket Claude. Your Mac stays awake in your bag. Claude answers on your phone.">
</p>

<p align="center">
  One switch in your Mac's menu bar. Flip it, close the lid, and use Claude Code from your phone.
</p>

<p align="center">
  <a href="https://github.com/KitoCodes/pocket-claude/actions/workflows/test.yml"><img src="https://github.com/KitoCodes/pocket-claude/actions/workflows/test.yml/badge.svg" alt="Tests"></a>
</p>

<p align="center">
  <a href="#install">Install</a> &nbsp;·&nbsp;
  <a href="#first-time">First time</a> &nbsp;·&nbsp;
  <a href="#every-day">Every day</a> &nbsp;·&nbsp;
  <a href="#settings">Settings</a> &nbsp;·&nbsp;
  <a href="#good-to-know">Good to know</a>
</p>

<table align="center">
  <tr>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/off-dark.png"><img src="docs/off-light.png" width="230" alt="The panel when off: a sleeping laptop"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/setup-dark.png"><img src="docs/setup-light.png" width="230" alt="The panel asking for help: a worried laptop"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/ready-dark.png"><img src="docs/ready-light.png" width="230" alt="The panel when ready: a smiling laptop"></picture></td>
  </tr>
  <tr>
    <td align="center"><b>Asleep.</b> It's off.</td>
    <td align="center"><b>Worried.</b> It needs you.</td>
    <td align="center"><b>Smiling.</b> Close the lid.</td>
  </tr>
</table>

## How it works

A closed Mac falls asleep, and a sleeping Mac can't talk to your phone. The switch does three things:

1. **Keeps the Mac awake with the lid closed.** `caffeinate` can't do this alone, so it also uses `pmset disablesleep`.
2. **Connects Claude to your phone.** It runs Claude Code's own Remote Control and restarts it if the internet drops.
3. **Watches for trouble.** It turns itself off at 15% battery (you can change that), after an hour without work (you can switch that off), or if the Mac gets too hot while closed.

Turning it off undoes all of it. If the app crashes, a small helper undoes it too.

## Install

<p align="center">
  <a href="https://github.com/KitoCodes/pocket-claude/releases/latest/download/Pocket-Claude.dmg"><b>Download Pocket Claude for Mac</b></a>
</p>

It works on macOS 14 or later, on Apple silicon and Intel Macs. You also need [Claude Code](https://code.claude.com/docs/en/setup) with a paid Claude plan.

1. Open the file you downloaded.
2. Drag the laptop onto the **Applications** folder.
3. Open **Pocket Claude** from Applications. The first time, your Mac stops it. That is expected, and the next part shows what to do.

### The first time you open it

Your Mac will say "Pocket Claude" was not opened. That's normal, and you only do this once for each version you download.

<table align="center">
  <tr>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/open-1-dark.png"><img src="docs/open-1-light.png" width="250" alt="The message that Pocket Claude was not opened, with Done marked"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/open-2-dark.png"><img src="docs/open-2-light.png" width="250" alt="Privacy and Security in System Settings, with Open Anyway marked"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/open-3-dark.png"><img src="docs/open-3-light.png" width="250" alt="The last question, with Open Anyway marked"></picture></td>
  </tr>
  <tr>
    <td align="center"><b>1.</b> Press <b>Done</b>.</td>
    <td align="center"><b>2.</b> Press <b>Open Anyway</b>.</td>
    <td align="center"><b>3.</b> Press it once more.</td>
  </tr>
</table>

1. In the message, press **Done**. Don't press Move to Trash.
2. Open the Apple menu, then **System Settings**, then **Privacy & Security**. Scroll down to **Security** and press **Open Anyway**. The button stays for about an hour after you tried to open the app.
3. Press **Open Anyway** again and enter your Mac's password.

On macOS 14 it's shorter: in Applications, hold Control, click **Pocket Claude**, choose **Open**, then press **Open** again.

A short welcome then shows you around.

### Why does my Mac say this?

Your Mac didn't find anything bad. It says this about every app that Apple hasn't checked. Apple only checks apps from makers who pay for its developer program, and this is a free hobby project.

You don't have to take my word for it. All the code is on this page, and GitHub builds the download from it, [in the open](https://github.com/KitoCodes/pocket-claude/actions/workflows/release.yml). You can also build it yourself, as shown below.

Only press **Open Anyway** for an app you trust, and leave your Mac's protection switched on.

### Get a newer version

Quit Pocket Claude, download it again, drag it to Applications and choose **Replace**. Your settings stay.

If you once built it yourself, the old copy is in the Applications folder inside your home folder. Quit it and move it to the Trash, so you don't end up with two.

### Build it yourself

You need Apple's Command Line Tools with Swift 6.

```bash
git clone https://github.com/KitoCodes/pocket-claude.git
```

```bash
cd pocket-claude
```

```bash
./build.sh install
```

Then open **Pocket Claude** from the Applications folder inside your home folder. Your Mac doesn't stop an app you built yourself.

## First time

The welcome walks you through this. You can skip it, and open it again from Settings.

1. **Claude Code.** It checks that Claude Code is installed and signed in, and helps if it isn't.
2. **A folder.** Choose the folder Claude may work in.
3. **The switch.** Flip it. Your Mac asks for your password, once.
4. **Your phone.** If it says "I need your help", press **Help me set up**. Type `y` and press Enter. When Claude is ready, press Ctrl+C and close that window.

Then wait for the smile.

## Every day

1. Flip the switch and wait for the smile.
2. Close the lid. The Mac needs internet, so turn on your phone's hotspot when you leave Wi-Fi.
3. On your phone, open the Claude app, then **Code**, and pick **Pocket Claude**.

To turn it off from your phone, ask Claude to run `open pocketclaude://off`. You can't turn it on from your phone, because a sleeping Mac can't hear you.

## Settings

Press the gear in the panel, or Command and comma.

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/settings-dark.png"><img src="docs/settings-light.png" width="380" alt="Settings: theme, light or dark, battery limit, turning off after an hour without work, folder, open at login, and show the window"></picture>
</p>

**Theme** changes the laptop's colour: Mint, Lime, Lavender or Rose. Blue always means it's getting ready and orange always means it needs help, whichever theme you pick. **Appearance** is light, dark, or the same as your Mac.

## Good to know

- **Heat.** A working Mac in a closed bag gets warm. Leave it some air and avoid long, heavy jobs.
- **An hour without work.** If no Claude agent on your Mac works for an hour, Pocket Claude turns itself off and your Mac can sleep. Your phone can't reach it then, until you flip the switch at the Mac. A question nobody answers, or a command left running, doesn't count as work after that hour. To keep it on, switch off **Turn off after an hour without work** in Settings.
- **What it reads.** To know if Claude is working, it looks at the small status files in `~/.claude/sessions`. It never opens your chats. If a Claude update changes those files and it can't tell, it stays on.
- **Password.** Setup adds `/etc/sudoers.d/pocket-claude`. It lets your account run two exact commands without a password: sleep off and sleep on. Nothing else.
- **Permissions.** Claude still asks before risky actions. The question appears on your phone.

## For developers

```bash
./build.sh test
```

```bash
./build.sh pictures
```

The first runs the tests. The second redraws the icon and every screen into `build/`, and the download's background in `Resources/`. [DESIGN.md](DESIGN.md) holds the design brief.

To build the download yourself, run `./build.sh dmg`. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to make a release.

## Remove it

Don't only drag it to the Trash, because that leaves the password rule behind. Quit the app and run:

```bash
"/Applications/Pocket Claude.app/Contents/Resources/uninstall.sh"
```

If you built it yourself, run `./uninstall.sh` in the project folder instead. Both remove the app, the password rule and the settings.

## Help out

Ideas and fixes are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md). For security problems, see [SECURITY.md](SECURITY.md).

This is a hobby project. It is not made or supported by Anthropic. The code is free to use under the [MIT licence](LICENSE).
