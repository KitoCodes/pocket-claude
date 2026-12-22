#!/bin/zsh
# Removes Pocket Claude, its password rule and its settings, and restores normal sleep.
if pgrep -x PocketClaude >/dev/null; then echo "Quit Pocket Claude first."; exit 1; fi
sudo /bin/sh -c '/usr/bin/pmset -a disablesleep 0; /bin/rm -f /etc/sudoers.d/pocket-claude' || exit 1
rm -rf "/Applications/Pocket Claude.app" ~/"Applications/Pocket Claude.app" ~/"Library/Application Support/Pocket Claude"
defaults delete ge.kito.pocket-claude 2>/dev/null
echo "Removed."
