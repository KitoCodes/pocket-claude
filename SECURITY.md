# Security

Found a way to misuse Pocket Claude? Please don't open a public issue. Use **Report a vulnerability** on the repository's **Security** tab.

These parts matter most:

- **The password rule** in `/etc/sudoers.d/pocket-claude`. It may allow two exact commands, `pmset -a disablesleep 1` and `pmset -a disablesleep 0`, and nothing else.
- **The link** `pocketclaude://off`. It can only turn the app off. There must never be one that turns it on.
- **Remote Control.** Anyone who can open your Claude account can steer the chats on your Mac. Protect that account, and lock your phone.

Only the newest version on `main` gets fixes.
