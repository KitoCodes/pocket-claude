#!/bin/sh
# Usage: guard.sh APP_PID REMOTE_PID_FILE RESTORE_COMMAND...
# Holds caffeinate while the app runs. If the app dies without cleaning up, runs the
# restore command so the Mac can sleep again, and stops Remote Control.
app=$1; pid_file=$2; shift 2

/usr/bin/caffeinate -i -w "$app" &
caffeinate=$!
trap 'kill "$caffeinate" 2>/dev/null; exit 0' TERM   # the app turned off normally
wait "$caffeinate"

# caffeinate can also be killed on its own, so make sure the app is really gone.
while kill -0 "$app" 2>/dev/null; do sleep 2 & wait $!; done

# Nobody else is left to do this, so one failure must not leave the Mac awake in a bag.
for _ in 1 2 3 4 5 6 7 8 9 10; do "$@" && break; sleep 2; done

is_remote() { case $(ps -o command= -p "$remote") in *remote-control*) true ;; *) false ;; esac; }
if remote=$(cat "$pid_file" 2>/dev/null) && [ -n "$remote" ]; then
    if is_remote; then kill "$remote"; fi
    for _ in 1 2 3 4 5; do is_remote || break; sleep 1; done
    if is_remote; then kill -9 "$remote"; fi
    rm -f "$pid_file"
fi
