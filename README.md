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
3. **Watches for trouble.** It turns itself off at 15% battery (you can change that), or if the Mac gets too hot while closed.

Turning it off undoes all of it. If the app crashes, a small helper undoes it too.

## Install

You need macOS 14 or later, [Claude Code](https://code.claude.com/docs) with a paid Claude plan, and Apple's Command Line Tools.

```bash
git clone https://github.com/KitoCodes/pocket-claude.git
```

```bash
cd pocket-claude
```

```bash
./build.sh install
```

Then open **Pocket Claude** from `~/Applications`.

## First time

1. Flip the switch. Choose the folder Claude may work in. Your Mac then asks for your password, once.
2. If it says "I need your help", press **Help me set up**. Type `y` and press Enter. When Claude is ready, press Ctrl+C and close that window.
3. Wait for the green smile.

## Every day

1. Flip the switch and wait for the green smile.
2. Close the lid. The Mac needs internet, so turn on your phone's hotspot when you leave Wi-Fi.
3. On your phone, open the Claude app, then **Code**, and pick **Pocket Claude**.

To turn it off from your phone, ask Claude to run `open pocketclaude://off`. You can't turn it on from your phone, because a sleeping Mac can't hear you.

## Settings

Press the gear in the panel, or Command and comma.

<p align="center">
  <picture><source media="(prefers-color-scheme: dark)" srcset="docs/settings-dark.png"><img src="docs/settings-light.png" width="380" alt="Settings: battery limit, folder, open at login, and show the window"></picture>
</p>

## Good to know

- **Heat.** A working Mac in a closed bag gets warm. Leave it some air and avoid long, heavy jobs.
- **Password.** Setup adds `/etc/sudoers.d/pocket-claude`. It lets your account run two exact commands without a password: sleep off and sleep on. Nothing else.
- **Permissions.** Claude still asks before risky actions. The question appears on your phone.

## For developers

```bash
./build.sh test
```

```bash
./build.sh pictures
```

The first runs the tests. The second redraws the icon and every panel state into `build/`. [DESIGN.md](DESIGN.md) holds the design brief.

## Remove it

Quit the app and run:

```bash
./uninstall.sh
```

## Help out

Ideas and fixes are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md). For security problems, see [SECURITY.md](SECURITY.md).

This is a hobby project. It is not made or supported by Anthropic. The code is free to use under the [MIT licence](LICENSE).
