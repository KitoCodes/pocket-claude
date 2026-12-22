# Helping out

Ideas, bug reports and fixes are welcome.

## Try your change

You need macOS 14 or later and Apple's Command Line Tools with Swift 6. There is no Xcode project and nothing else to download.

```bash
./build.sh test
```

```bash
./build.sh pictures
```

The second command draws every state of the panel into `build/`. Look at them in light and dark. It also redraws `Resources/AppIcon.icns`, so only commit that file if you meant to change the icon.

## Before you open a pull request

- Keep it to one change, and say why it helps.
- Add a test when you change how something works.
- Read [DESIGN.md](DESIGN.md) before you change the look.
- Use everyday words in the app.

## Safety comes first

This app keeps a closed Mac awake inside a bag. A change must never:

- say "You can close the lid" before that is true
- leave the Mac awake after the app is off, closed or crashed
- weaken the battery and heat limits
- let the password rule run more than its two exact commands
- let a web page or link turn the switch on
