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

The second command draws every screen into `build/`. Look at them in light and dark. It also redraws `Resources/AppIcon.icns` and the download's background in `Resources/disk-image`, so only commit those if you meant to change them.

## Try your change on Windows

The Windows app is in `windows`. You need the .NET SDK. The app itself runs on what Windows already has.

```powershell
./windows/build.ps1 test
```

That builds `build\windows\Pocket-Claude.exe` and tests the rules without touching your PC. This draws every screen:

```powershell
build\windows\Pocket-Claude.exe --pictures build\pictures
```

GitHub also uses the real app on Windows 11 and Windows Server: it flips the switch, kills the app and checks that the lid setting comes back. Those tests change the lid setting and Pocket Claude's settings, so don't run `Tests.exe pc` on your own PC.

`Core` has the rules, `Pc` talks to Windows, and `Views` has the looks. The Mac app decides how things look and what they are called. When you change a rule or a word in one, change it in the other.

## Before you open a pull request

- Keep it to one change, and say why it helps.
- Add a test when you change how something works.
- Read [DESIGN.md](DESIGN.md) before you change the look.
- Use everyday words in the app.

## Safety comes first

This app keeps a closed laptop awake inside a bag. A change must never:

- say "You can close the lid" before that is true
- leave the laptop awake after the app is off, closed or crashed
- change a Windows setting before the person's own value is safely on disk, or write over that saved value
- weaken the battery and heat limits
- let the password rule run more than its two exact commands
- let a web page or link turn the switch on

## Make a release

The version number is in the `VERSION` file, and nowhere else.

1. Change `VERSION`, for example to `1.1.0`, and merge that into `main`.
2. Tag that commit `v1.1.0` and push the tag. GitHub runs the tests, builds both downloads and puts them in one **draft** release.
3. Check that the draft has `Pocket-Claude.dmg` and `Pocket-Claude.exe`. Download them, open them and try the app. Then press **Publish release**.

To build the same file on your Mac, as `build/Pocket-Claude.dmg`:

```bash
./build.sh dmg
```

After changing where the icons sit in the download's window, in `Tools/disk-image.applescript`:

```bash
./build.sh window
```

### Signing, if you have a paid Apple Developer account

Without it everything works, but people have to press **Open Anyway** once. With it, macOS opens the app without stopping. Add these secrets to the repository, and the release workflow signs and notarizes by itself. Then also take the note about the first time out of `Tools/DiskImage.swift`, the README and [TUTORIAL.md](TUTORIAL.md), because the message is gone:

| Secret | What it is |
| --- | --- |
| `SIGN_IDENTITY` | The certificate's name, starting with "Developer ID Application:" |
| `SIGN_CERTIFICATE` | The certificate and its key as a `.p12` file, written as base64 |
| `SIGN_CERTIFICATE_PASSWORD` | The password of that `.p12` file |
| `NOTARY_KEY` | The text of an App Store Connect API key (`.p8`) |
| `NOTARY_KEY_ID` and `NOTARY_ISSUER` | That key's ID and issuer |

Never tell people to turn off macOS's checks to get around the message.
