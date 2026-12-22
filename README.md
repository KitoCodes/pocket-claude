# Pocket Claude

Use Claude Code on your Mac from your phone, even when the Mac is closed in your bag.

It is one switch in the Mac menu bar.

| Off | Needs you | Ready |
| --- | --- | --- |
| ![Asleep](docs/off-light.png) | ![Needs help](docs/setup-light.png) | ![Ready](docs/ready-light.png) |

## How it works

A closed Mac falls asleep, and a sleeping Mac can't talk to your phone. The switch does three things:

1. **Keeps the Mac awake with the lid closed.** `caffeinate` can't do this alone, so it also uses `pmset disablesleep`.
2. **Connects Claude to your phone.** It runs Claude Code's own Remote Control and restarts it if the internet drops.
3. **Watches for trouble.** It turns itself off at 15% battery, or if the Mac gets too hot while closed.

Turning it off undoes all of it. If the app crashes, a small helper undoes it too.

## Install

You need macOS 14 or later, [Claude Code](https://code.claude.com/docs) with a paid Claude plan, and Apple's Command Line Tools.

```bash
./build.sh install
```

Then open **Pocket Claude** from `~/Applications`.

## First time

1. Flip the switch. Your Mac asks for your password, once.
2. If it says "I need your help", press **Help me set up**. Type `y` and press Enter. When Claude is ready, press Ctrl+C and close that window.
3. Wait for the green smile.

## Every day

1. Flip the switch and wait for the green smile.
2. Close the lid. The Mac needs internet, so turn on your phone's hotspot when you leave Wi-Fi.
3. On your phone, open the Claude app, then **Code**, and pick **Pocket Claude**.

To turn it off from your phone, ask Claude to run `open pocketclaude://off`. You can't turn it on from your phone, because a sleeping Mac can't hear you.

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

To remove everything, quit the app and run:

```bash
./uninstall.sh
```
