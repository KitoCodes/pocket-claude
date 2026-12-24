# Tutorial

This page takes you from the download to using Pocket Claude every day. Go from top to bottom the first time. After each step, it says what you should see.

**On Windows?** You can [let Claude do it](#let-claude-do-it), or go to [Pocket Claude on Windows](#pocket-claude-on-windows). The steps in between are for the Mac.

[Let Claude do it](#let-claude-do-it) · [What you need](#what-you-need) · [Download](#1-download) · [Open it](#2-open-it-the-first-time) · [Set it up](#3-set-it-up) · [Try it](#4-try-it-at-your-desk-first) · [Every day](#every-day) · [If something goes wrong](#if-something-goes-wrong) · [**Windows**](#pocket-claude-on-windows)

<p align="center"><img src="docs/tutorial.webp" width="720" alt="The steps on a Mac in 30 seconds: download Pocket Claude, open it, flip the switch, close the lid and use Claude from your phone"></p>

## Let Claude do it

Two ways to install: let Claude do it, or follow the steps below yourself. Both end the same.

1. Open Claude Code on the computer you want the app on. In the Claude app, that's the **Code** tab. In a terminal, type `claude`.
2. Copy this whole message, paste it in, and send it.

```text
Install Pocket Claude on this computer for me. It's a free app that lets me use Claude Code from my phone while my laptop is closed: https://github.com/KitoCodes/pocket-claude
I'm new to this, so use short, simple words.

1. Check if this is a MacBook with macOS 14 or later, or a laptop with Windows 10 or 11. If it's neither, stop and tell me.
2. Read https://raw.githubusercontent.com/KitoCodes/pocket-claude/main/TUTORIAL.md so you know the steps for my computer.
3. Tell me in one or two lines what you are about to do, and wait for my OK.
4. Download the app only from https://github.com/KitoCodes/pocket-claude/releases/latest (Pocket-Claude.dmg for a Mac, Pocket-Claude.exe for Windows). If the file for my computer isn't there, stop and tell me.
5. Put it where the tutorial says. If a copy is already on this computer, ask me before you replace it.
6. Open it. If my computer stops it, don't work around that. Show me what to press, as the tutorial explains.
7. Guide me through the setup, one step at a time. I choose the folder, flip the switch, answer the questions and type my password myself. Never ask me for my password.
8. Help me do the test at my desk from the tutorial, and tell me about heat and battery before I put the laptop in a bag.

Don't use administrator rights, change sleep or security settings yourself, or install anything else. If a step fails, stop and tell me what you saw.
```

Claude tells you its plan and waits for your OK. You still choose the folder, flip the switch and type your Mac's password yourself. Never give Claude your password.

## What you need

- A MacBook with macOS 14 or later. Apple silicon and Intel both work. To check, open the Apple menu and choose **About This Mac**.
- A paid Claude plan. The free plan doesn't include Claude Code. If your plan comes from work or school, [its owner has to allow Remote Control first](https://code.claude.com/docs/en/remote-control).
- Claude Code on your Mac. This is the helper that does the work. [Claude's own page](https://code.claude.com/docs/en/setup) shows how to get it. You paste one line into an app called Terminal, and [Claude's Terminal guide](https://code.claude.com/docs/en/terminal-guide) shows how. You can also do this later, when the welcome asks for it.
- The Claude app on your phone, signed in with the same account as on your Mac.
- Internet for your Mac. Away from home, that can be your phone's hotspot.

## 1. Download

1. Press [**Download Pocket Claude for Mac**](https://github.com/KitoCodes/pocket-claude/releases/latest/download/Pocket-Claude.dmg).

   You should see a file called **Pocket-Claude.dmg** in your Downloads folder.
2. Double-click that file.

   You should see a window with a laptop on the left and the **Applications** folder on the right.
3. Drag the laptop onto the **Applications** folder.

   You should now find **Pocket Claude** in your Applications folder. Always open it from there, not from the download's window.

## 2. Open it the first time

Open **Pocket Claude** from Applications. Your Mac will say "Pocket Claude" was not opened. That's normal, and you only do this once for each version you download.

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

   The message goes away, and nothing else happens yet.
2. Open the Apple menu, then **System Settings**, then **Privacy & Security**. Scroll down to **Security** and press **Open Anyway**. The button stays for about an hour after you tried to open the app.

   You should see one more question.
3. Press **Open Anyway** again and enter your Mac's password.

   You should see a window that says **Welcome to Pocket Claude**.

On macOS 14 it's shorter: in Applications, hold Control, click **Pocket Claude**, choose **Open**, then press **Open** again.

### Why does my Mac say this?

Your Mac didn't find anything bad. It says this about every app that Apple hasn't checked. Apple only checks apps from makers who pay for its developer program, and this is a free hobby project.

You don't have to take my word for it. All the code is [on GitHub](https://github.com/KitoCodes/pocket-claude), and GitHub builds the download from it, [in the open](https://github.com/KitoCodes/pocket-claude/actions/workflows/release.yml). You can also [build it yourself](#build-it-yourself).

Only press **Open Anyway** for an app you trust, and leave your Mac's protection switched on.

## 3. Set it up

The welcome has a page for each step. Press **Continue** to go on. If you close it, you can open it again: press the gear, then **Show** next to **Welcome**.

### Claude Code

The welcome looks for Claude Code and checks that you are signed in.

- If it isn't there, press **Get Claude Code**. That opens Claude's own page. Follow it, then come back.
- If you aren't signed in, press **Sign In**. A Terminal window opens. Follow what it says. When it says "You are signed in", close that window.

You should see **Claude Code is installed** and **You're signed in**. The page notices by itself, within a few seconds.

### The folder

Press **Choose a Folder**, pick one, and press **Use Folder**.

Claude can read and change what is inside. Make a folder just for your projects. Don't pick your home folder, the one with your name. Claude Code doesn't remember your OK for that one, so the setup would never finish.

You should see your folder's name on the page.

### The switch and the password

Flip **Use from my phone**. The first time, your Mac asks for a password. Type the one you use to log in to your Mac. It goes to macOS, and Pocket Claude never sees it.

**What you are saying yes to.** The setup adds one small rule to your Mac, in `/etc/sudoers.d/pocket-claude`. It lets your account do two things without a password: switch sleep off, and switch sleep on. Nothing else. The rule stays until you [remove Pocket Claude](#remove-it).

You should see **Getting ready…** under the switch. Then one of these comes:

- **Ready for your bag**, with a smiling laptop. Go on to your phone.
- **I need your help**, with a button. Do the next part first.

### If it says "I need your help"

Claude wants to ask you something itself. It may ask if you trust the folder, and if your phone may connect.

1. Press **Help me set up**.

   You should see a Terminal window with a question in it. If you aren't signed in, it asks you to do that first.
2. Read the question. If you agree, type `y` and press Enter. Do the same if a second question comes.

   You should see Claude say it is ready.
3. Hold Control and press C. Then close that window.

   Pocket Claude tries again by itself. You should see **Ready for your bag** after a few seconds.

### Your phone

1. Open the Claude app on your phone. Use the same account as on your Mac.
2. Open **Code**.
3. Pick **Pocket Claude**. It shows up when the switch is on.

You should see a chat where you can type. Back on your Mac, press **Done**. The welcome closes and the small Pocket Claude window opens.

Anyone who can open your Claude account can give Claude work on your Mac. So keep a lock on your phone.

## 4. Try it at your desk first

Don't start with a bag. Do these two tests first, and stay next to your Mac.

### With the lid open

1. Flip the switch and wait for **Ready for your bag**.
2. On your phone, ask Claude: "What is the name of the folder you are in?"

You should get an answer on your phone with the name of your folder. If you don't, look at [If something goes wrong](#if-something-goes-wrong) before you go on.

### With the lid closed, on a table

1. Unplug any other screen. With one, a Mac can stay awake by itself, and then this test tells you nothing.
2. Put the Mac on a hard table, not on a bed or a pillow.
3. Check that it still says **Ready for your bag**. Close the lid.
4. Wait five minutes. Then ask Claude something else from your phone.

   You should get an answer. That means your Mac stayed awake.
5. Feel the Mac. A little warm is normal. If it is hot, open the lid and flip the switch off.
6. On your phone, ask Claude to run `open pocketclaude://off`. Claude may ask you if that's OK first.

   Claude answers, and about eight seconds later Pocket Claude turns off. Your Mac can sleep again.
7. Open the lid.

   You should see **Fast asleep** in the Pocket Claude window, and the note "Turned off from your phone."

If both tests work, you can try a short trip with the bag.

### Before you put it in a bag

- **Heat.** A working Mac gets warm, and a closed bag keeps that warmth in. Leave it some air. Don't give Claude long, heavy jobs in there. Pocket Claude turns itself off if macOS says the closed Mac is too hot. That is a last guard, so don't count on it.
- **Battery.** Away from the charger, Pocket Claude turns itself off at 15%. In Settings you can choose 10, 15, 20, 30 or 50%.

## Every day

### Turn it on

1. If you are leaving Wi-Fi, turn on your phone's hotspot and connect your Mac to it. Do this while the lid is still open.
2. Click the small laptop in the menu bar, at the top of your screen. Flip **Use from my phone**.

   You should see **Getting ready…** and then **Ready for your bag**.
3. Close the lid.
4. On your phone, open the Claude app, then **Code**, then **Pocket Claude**.

   You should be able to ask Claude for something and get an answer.

Claude still asks before risky actions. The question appears on your phone.

### Turn it off at your Mac

Flip the switch off. You should see **Fast asleep**. Your Mac sleeps like normal again.

Closing the window doesn't turn it off. **Quit** does.

### Turn it off from your phone

Ask Claude to run `open pocketclaude://off`. It turns off about eight seconds later. If the lid is closed, your Mac goes to sleep, and Claude on your phone can't reach it any more.

You can't turn it on from your phone, because a sleeping Mac can't hear you.

### When it turns itself off

- The battery reaches your limit, and the Mac isn't plugged in.
- No Claude agent on your Mac worked for an hour. You can switch this off in Settings, with **Turn off after an hour without work**.
- The lid is closed and your Mac is too hot.

After that you have to flip the switch at your Mac again. The window tells you why it turned off.

The switch is also off each time Pocket Claude opens, for example after a restart.

## If something goes wrong

| What you see | What to do |
| --- | --- |
| "Pocket Claude" was not opened | That's normal the first time. Follow [step 2](#2-open-it-the-first-time). |
| There is no **Open Anyway** button | It goes away after about an hour. Open Pocket Claude again, press **Done**, and look again. |
| **Move Pocket Claude to Applications first** | Press **OK**. Drag the laptop onto the Applications folder and open it from there. |
| **Another Pocket Claude is already open** | You have two copies. Press **Show the Other One** to see where it is. Quit that one and move it to the Trash. Your settings stay. |
| The laptop isn't in the menu bar | The notch can hide it. Open Pocket Claude from Applications again, and its window comes up. |
| **Claude Code isn't here yet**, but you have it | You may only have the Claude app for Mac, or Claude Code is in a place Pocket Claude doesn't look. Install it the recommended way from [Claude's page](https://code.claude.com/docs/en/setup). |
| You flip the switch and it goes back off, with no message | No folder was chosen. Flip it again, pick a folder and press **Use Folder**. |
| "The folder … is missing. Choose another." | The folder was moved, renamed or deleted. Press the button next to **Claude works in** and pick one. |
| You can't pick another folder | Turn the switch off first. |
| "Not turned on: macOS didn't allow it to stay awake." | The password was cancelled or wrong. Flip the switch and try again. If your Mac asks for an administrator, someone with an administrator account has to type theirs. |
| "Battery is at …" | The battery is at or under your limit. Plug in, or charge above the limit. Then flip the switch. |
| **I need your help** | Press **Help me set up** and [answer the question](#if-it-says-i-need-your-help). |
| **I need your help** comes back every time | Check that you didn't pick your home folder. Turn the switch off, pick a folder inside it, and turn it on again. |
| **Trying again…** and "Connection dropped." | Your Mac lost its connection to Claude. Check its internet. Pocket Claude keeps trying by itself. |
| **Trying again…** and "Claude Code isn't installed, or is updating." | Wait a minute. If it stays, install Claude Code again from [Claude's page](https://code.claude.com/docs/en/setup). |
| **Trying again…** and another message | That message comes from Claude Code. It says what is wrong. |
| The laptop smiles, but your phone gets no answer | Check your Mac's internet. The smile can stay for about 10 minutes after the internet is gone. Then check that your phone uses the same Claude account. |
| It says the Claude app on this Mac is answering your phone | That's fine. Keep the Claude app on your Mac open. |
| **I might doze off** | Something let your Mac sleep again. Keep the lid open. Turn the switch off and on. |
| **I can't fall asleep** | Your Mac is still told to never sleep. Press **Let my Mac sleep again**. Don't put it in a bag before it says **Fast asleep**. |
| "Turned off automatically." | The words after it say why: the battery, the heat, or an hour without work. When that is fixed, flip the switch again. |
| **Open when I log in** doesn't stay on | Open **System Settings**, then **General**, then **Login Items**, and allow Pocket Claude. |

Still stuck? [Tell me about it](https://github.com/KitoCodes/pocket-claude/issues/new/choose). Write down the big words in the window and the sentence under them. Don't post passwords, or links that start with `https://claude.ai/code`.

## Get a newer version

1. Do this at your Mac, with the lid open. Press **Quit** in Pocket Claude. That also turns it off.
2. [Download it again](https://github.com/KitoCodes/pocket-claude/releases/latest/download/Pocket-Claude.dmg) and open the file.
3. Drag the laptop onto **Applications** and choose **Replace**.
4. Open it from Applications. Your Mac stops each new version once, so follow [step 2](#2-open-it-the-first-time) again.

You should see your old folder and settings. They stay.

If you once built it yourself, the old copy is in the Applications folder inside your home folder. Quit it and move it to the Trash, so you don't end up with two.

## Build it yourself

You can skip this part. It is for people who want to make the app from the code. You need Apple's Command Line Tools with Swift 6.

If you have the downloaded Pocket Claude, quit it and move it to the Trash first. Then open Terminal and run these one at a time.

```bash
git clone https://github.com/KitoCodes/pocket-claude.git
```

```bash
cd pocket-claude
```

```bash
./build.sh install
```

You should see "Installed in ~/Applications". That is the Applications folder inside your home folder. Open **Pocket Claude** from there. Your Mac doesn't stop an app you built yourself.

## Remove it

Don't only drag it to the Trash, because that leaves the password rule behind. [Remove it](README.md#remove-it) in the README has the one line to run in Terminal. Quit Pocket Claude first.

Terminal asks for your Mac's password. You won't see anything while you type it. That's normal. Press Enter when you're done.

You should see "Removed."

# Pocket Claude on Windows

> **New: not tested on a real Windows laptop yet.** Try it on a table before you trust it in a bag. Then [tell me how it went](https://github.com/KitoCodes/pocket-claude/issues/new/choose), good or bad.

This part takes you from the download to using it every day. Go from top to bottom the first time. You can also [let Claude do it](#let-claude-do-it).

[What you need](#what-you-need-on-windows) · [Download](#download-it-on-windows) · [Open it](#open-it-the-first-time-on-windows) · [Set it up](#set-it-up-on-windows) · [Try it](#try-it-on-a-table-first) · [Every day](#every-day-on-windows) · [If something goes wrong](#if-something-goes-wrong-on-windows) · [Remove it](#remove-it-from-windows)

<table align="center">
  <tr>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/windows-off-dark.png"><img src="docs/windows-off-light.png" width="230" alt="The Windows panel when off: a sleeping laptop"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/windows-try-first-dark.png"><img src="docs/windows-try-first-light.png" width="230" alt="The Windows panel asking you to try it on a table first: a worried laptop"></picture></td>
    <td align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/windows-ready-dark.png"><img src="docs/windows-ready-light.png" width="230" alt="The Windows panel when ready: a smiling laptop"></picture></td>
  </tr>
  <tr>
    <td align="center"><b>Asleep.</b> It's off.</td>
    <td align="center"><b>Worried.</b> Test it first.</td>
    <td align="center"><b>Smiling.</b> Close the lid.</td>
  </tr>
</table>

## What you need on Windows

- A laptop with Windows 11, or Windows 10 version 1903 or later. To check, press the Windows key, type `winver` and press Enter.
- A paid Claude plan. The free plan doesn't include Claude Code. If your plan comes from work or school, [its owner has to allow Remote Control first](https://code.claude.com/docs/en/remote-control).
- Claude Code on your PC. This is the helper that does the work. [Claude's own page](https://code.claude.com/docs/en/setup) shows how to get it. You can also do this later, when the welcome asks for it. Claude Code inside WSL doesn't count, because Pocket Claude can't start it there.
- The Claude app on your phone, signed in with the same account as on your PC.
- Internet for your PC. Away from home, that can be your phone's hotspot.

## Download it on Windows

1. Press [**Download Pocket Claude for Windows**](https://github.com/KitoCodes/pocket-claude/releases/latest/download/Pocket-Claude.exe).

   You should see a file called **Pocket-Claude.exe** in your Downloads folder. If your browser says the file isn't commonly downloaded, choose to keep it.
2. Make a folder called **Pocket Claude** in your **Documents** folder. Move the file into it.

   This is where the app lives now, because there is no installer. If you move it later, open it once from its new place.

## Open it the first time on Windows

Double-click **Pocket-Claude.exe**. Windows will say **Windows protected your PC**. That's normal, and you only do this once for each version you download.

1. Press **More info**.

   You should see the name of the app and a new button.
2. Press **Run anyway**.

   You should see a window that says **Welcome to Pocket Claude**.

### Why does Windows say this?

Windows didn't find anything bad. It says this about apps that few people have downloaded and that aren't signed. Signing costs money every year, and this is a free hobby project.

You don't have to take my word for it. All the code is [on GitHub](https://github.com/KitoCodes/pocket-claude), and GitHub builds the download from it, [in the open](https://github.com/KitoCodes/pocket-claude/actions/workflows/release.yml).

Only press **Run anyway** for an app you trust, and leave your PC's protection switched on.

Some PCs have **Smart App Control** switched on, or run Windows in S mode. Those block the app and show no **Run anyway** button. Then Pocket Claude can't run on that PC. Please don't switch the protection off for it.

## Set it up on Windows

The welcome has a page for each step. Press **Continue** to go on. You can open it again later: press the gear, then **Show** next to **Welcome**.

### Claude Code on Windows

- If it isn't there, press **Get Claude Code**. That opens Claude's own page. Follow it, then come back.
- If you aren't signed in, press **Sign In**. A black window opens. Follow what it says. When it says "You are signed in", close that window.

You should see **Claude Code is installed** and **You're signed in**. The page notices by itself, within a few seconds.

### The folder on Windows

Press **Choose a Folder**, pick one, and press **Use Folder**.

Claude can read and change what is inside. Make a folder just for your projects. Don't pick your whole user folder, the one with your name. Claude Code doesn't remember your OK for that one, so the setup would never finish.

### The switch on Windows

Flip **Use from my phone**. Windows doesn't ask for a password.

**What this changes.** While the switch is on, closing the lid doesn't put your PC to sleep. Pocket Claude writes down your own lid settings before it changes them. When you turn it off, it puts them back. A second, tiny copy of Pocket Claude does that if the first one crashes. On some laptops it also changes when the PC falls asleep on battery, and puts that back the same way.

You should see **Getting ready…** and then one of these:

- **Ready for your bag**, with a smiling laptop. Go on to your phone.
- **Try me on a table first**. Your phone can connect. But your laptop is a kind that may fall asleep on battery. Do [the test with the lid closed](#with-the-lid-closed-on-windows).
- **Ready for your phone**. Your PC works, but Windows can't find a lid on it.
- **I need your help**, with a button. Do the next part first.

### If Windows shows "I need your help"

Claude wants to ask you something itself. It may ask if you trust the folder, and if your phone may connect.

1. Press **Help me set up**.

   You should see a black window with a question in it. If you aren't signed in, it asks you to do that first.
2. Read the question. If you agree, type `y` and press Enter. Do the same if a second question comes.

   You should see Claude say it is ready.
3. Hold Ctrl and press C. Then close that window.

   Pocket Claude tries again by itself, within a few seconds.

### Your phone and your PC

1. Open the Claude app on your phone. Use the same account as on your PC.
2. Open **Code**.
3. Pick **Pocket Claude**. It shows up when the switch is on.

You should see a chat where you can type. Anyone who can open your Claude account can give Claude work on your PC. So keep a lock on your phone.

## Try it on a table first

This matters more on Windows than on a Mac. Every laptop maker does sleep a little differently, and this app is new.

### With the lid open on Windows

Flip the switch and wait until it says you're ready. On your phone, ask Claude: "What is the name of the folder you are in?" You should get an answer.

### With the lid closed on Windows

1. Unplug other screens and the charger. You want to test it the way it will be in your bag.
2. Put the laptop on a hard table, not on a bed or a pillow. Close the lid.
3. Leave it closed for at least 20 minutes. Some laptops only fall asleep after a while, so five minutes is not enough.
4. Ask Claude something from your phone.

   You should get an answer. That means your PC stayed awake.
5. Feel the laptop. A little warm is normal. If it is hot, open the lid and flip the switch off.
6. On your phone, ask Claude to run `start pocketclaude://off`. Claude may ask you if that's OK first.

   Claude answers, and about eight seconds later Pocket Claude turns off. Your PC goes to sleep, if that is what it normally does.
7. Open the lid.

   You should see **Fast asleep** and the note "Turned off from your phone."

If your phone got no answer, open the lid and look at the window. If it says your PC fell asleep, then your laptop doesn't stay awake on battery with its lid closed. Keep it plugged in and test that too, or leave the lid open.

Either way, please [tell me which laptop you have and what happened](https://github.com/KitoCodes/pocket-claude/issues/new/choose). That helps the next person.

### Before a Windows laptop goes in a bag

- **Heat.** A working laptop gets warm, and a closed bag keeps that warmth in. Leave it some air. Don't give Claude long, heavy jobs in there. Many laptops don't tell Windows when they are too hot. If yours doesn't, the small text at the bottom of the window says so. Then nothing turns Pocket Claude off when it gets hot.
- **Battery.** Away from the charger, Pocket Claude turns itself off at 15%. In Settings you can choose 10, 15, 20, 30 or 50%.
- **Modern Standby.** That is the name of the kind of sleep that most newer laptops use. With it, Windows can stop apps on battery even when they ask to stay awake. Pocket Claude asks in every way Windows offers, but Windows has the last word. A Windows update or a tool from the laptop's maker can also change this later.

## Every day on Windows

### Turn it on in Windows

1. If you are leaving Wi-Fi, turn on your phone's hotspot and connect your PC to it. Do this while the lid is still open.
2. Click the small laptop by the clock. If you don't see it, press the small arrow (**^**) next to the clock. You can drag the laptop out of there, so it always shows.
3. Flip **Use from my phone** and wait for **Ready for your bag**.
4. Close the lid.
5. On your phone, open the Claude app, then **Code**, then **Pocket Claude**.

Claude still asks before risky actions. The question appears on your phone.

### Turn it off in Windows

Flip the switch off. You should see **Fast asleep**. Closing the lid does what it did before.

Closing the window doesn't turn it off. **Quit** does.

From your phone, ask Claude to run `start pocketclaude://off`. You can't turn it on from your phone, because a sleeping PC can't hear you.

### When it turns itself off in Windows

- The battery reaches your limit, and the PC isn't plugged in.
- No Claude agent on your PC worked for an hour. You can switch this off in Settings.
- The lid is closed and Windows says the PC has been slowed down by heat for a while. Not every laptop tells Windows.

The window tells you why. The switch is also off each time Pocket Claude opens, for example after a restart.

## If something goes wrong on Windows

| What you see | What to do |
| --- | --- |
| **Windows protected your PC** | That's normal the first time. Press **More info**, then **Run anyway**. |
| There is no **Run anyway** button | Your PC only allows apps it knows, for example with Smart App Control. Pocket Claude can't run there. |
| Your virus scanner removes the file | It doesn't know this app. Please [tell me which scanner](https://github.com/KitoCodes/pocket-claude/issues/new/choose). Don't switch your scanner off. |
| The laptop isn't by the clock | Press the small arrow (**^**) next to the clock. Or open Pocket Claude again, and its window comes up. |
| **Another Pocket Claude is already open** | You have two copies. The message says where the other one is. Quit it and delete it. Your settings stay. |
| **Claude Code isn't here yet**, but you have it | You may only have the Claude app for Windows, or Claude Code inside WSL. Install it the recommended way from [Claude's page](https://code.claude.com/docs/en/setup). |
| "Not turned on: Windows didn't let me change what the lid does." | On some PCs only an administrator may change this. Pocket Claude can't work there. |
| "Not turned on: a work or school rule …" | The people who look after your PC decided what the lid does. Ask them. |
| "Someone else on this PC is using Pocket Claude." | Another account on this PC has it on. Turn it off there first. |
| "Battery is at …" | Plug in, or charge above the limit. Then flip the switch. |
| **Try me on a table first** | Your laptop may fall asleep on battery. [Test it with the lid closed](#with-the-lid-closed-on-windows). After 20 minutes awake, Pocket Claude says **Ready for your bag**. |
| "Your PC fell asleep while the lid was closed." | Your laptop didn't stay awake. Keep it plugged in, or keep the lid open. |
| **I might doze off** | The sentence under it says why. Keep the lid open until it is fixed. |
| **I can't fall asleep** | Your own lid settings aren't back yet. Press **Let my PC sleep again**. Don't put it in a bag before it says **Fast asleep**. |
| "I was closed without warning." | The PC lost power, or something ended Pocket Claude. Your lid settings are back. Flip the switch if you want it on. |
| **I need your help** comes back every time | Check that you didn't pick your whole user folder. Turn the switch off, pick a folder inside it, and turn it on again. |
| **Trying again…** | The sentence under it says why. Check your PC's internet. Pocket Claude keeps trying by itself. |
| The laptop smiles, but your phone gets no answer | Check your PC's internet. The smile can stay for about 10 minutes after the internet is gone. Then check that your phone uses the same Claude account. |

To check the lid setting yourself, press the Windows key and type **Control Panel**. Open it and choose **Hardware and Sound**, then **Power Options**, then **Choose what closing the lid does**.

Still stuck? [Tell me about it](https://github.com/KitoCodes/pocket-claude/issues/new/choose). Write down the big words in the window and the sentence under them. Don't post passwords, or links that start with `https://claude.ai/code`.

## Get a newer version on Windows

1. Do this with the lid open. Press **Quit** in Pocket Claude. That also turns it off.
2. [Download it again](https://github.com/KitoCodes/pocket-claude/releases/latest/download/Pocket-Claude.exe).
3. Move the new file into your **Pocket Claude** folder and choose **Replace**.
4. Open it. Windows stops each new version once, so press **More info** and **Run anyway** again.

Your folder and settings stay.

## Remove it from Windows

1. Open Pocket Claude and press the gear.
2. Next to **Remove Pocket Claude**, press **Remove…**, then **OK**.

   This turns it off, puts your lid settings back, forgets your choices and closes the app.
3. Delete **Pocket-Claude.exe**.

If you already deleted the file, two small things stay behind: a folder called `Pocket Claude` in `%APPDATA%`, and the link `pocketclaude` in your part of the Windows registry. They do nothing by themselves.
