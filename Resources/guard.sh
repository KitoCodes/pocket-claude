#!/bin/sh
# Usage: guard.sh APP_PID REMOTE_PID_FILE RESTORE_COMMAND...
# Holds caffeinate while the app runs. If the app dies without cleaning up, stops
# Remote Control and runs the restore command so the Mac can sleep again.
app=$1; pid_file=$2; shift 2

/usr/bin/caffeinate -i -w "$app" &
caffeinate=$!
trap 'kill "$caffeinate" 2>/dev/null; exit 0' TERM   # the app turned off normally
wait "$caffeinate"

# caffeinate can also be killed on its own, so make sure the app is really gone.
while kill -0 "$app" 2>/dev/null; do sleep 2 & wait $!; done

if remote=$(cat "$pid_file" 2>/dev/null) && [ -n "$remote" ]; then
    case $(ps -o command= -p "$remote") in
        *remote-control*) kill "$remote" ;;
    esac
    rm -f "$pid_file"
fi
"$@"
