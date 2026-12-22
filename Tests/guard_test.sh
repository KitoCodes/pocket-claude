#!/bin/sh
# Checks guard.sh with stand-in processes; never touches the real sleep setting.
guard="$(cd "$(dirname "$0")/.." && pwd)/Resources/guard.sh"
dir=$(mktemp -d); trap 'rm -rf "$dir"' EXIT
result=0
check() { if [ "$2" = yes ]; then echo "ok    $1"; else echo "FAIL  $1"; result=1; fi; }
gone() { for _ in 1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20; do kill -0 "$1" 2>/dev/null || { echo yes; return; }; sleep .2; done; echo no; }

# App dies: restore runs and Remote Control stops
sleep 60 & app=$!
sh -c 'sleep 60; :' remote-control & remote=$!
echo $remote > "$dir/pid"
sh "$guard" $app "$dir/pid" touch "$dir/restored" & g=$!
sleep .5
check "caffeinate is held for the app" "$(pgrep -f "caffeinate -i -w $app" >/dev/null && echo yes)"
kill -9 $app; wait $app 2>/dev/null; wait $g
check "restores sleep after a crash" "$([ -e "$dir/restored" ] && echo yes)"
wait $remote 2>/dev/null
check "stops Remote Control after a crash" "$(gone $remote)"

# Normal turn-off: caffeinate ends, restore is left to the app
sleep 60 & app=$!
sh "$guard" $app "$dir/none" touch "$dir/restored2" & g=$!
sleep .5; kill $g; wait $g
check "caffeinate ends on turn-off" "$(sleep .3; pgrep -f "caffeinate -i -w $app" >/dev/null || echo yes)"
check "no double restore on turn-off" "$([ ! -e "$dir/restored2" ] && echo yes)"

# A recycled pid that isn't Remote Control must survive
sleep 60 & app2=$!; sleep 60 & other=$!; echo $other > "$dir/pid"
sh "$guard" $app2 "$dir/pid" true & g=$!
sleep .3; kill -9 $app2; wait $app2 2>/dev/null; wait $g
check "leaves unrelated processes alone" "$(kill -0 $other 2>/dev/null && echo yes)"
kill $app $other 2>/dev/null

# Remote Control that won't listen, and a restore that only works the third time
sleep 60 & app=$!
sh -c 'trap "" TERM; while :; do sleep 1; done' remote-control & remote=$!
echo $remote > "$dir/pid"
printf 'echo x >> "$1/tries"; [ "$(wc -l < "$1/tries")" -ge 3 ]\n' > "$dir/flaky.sh"
sh "$guard" $app "$dir/pid" sh "$dir/flaky.sh" "$dir" & g=$!
sleep .5; kill -9 $app; wait $app 2>/dev/null; wait $g
check "tries again when restoring sleep fails" "$([ "$(wc -l < "$dir/tries")" -eq 3 ] && echo yes)"
check "force-stops a stuck Remote Control" "$(gone $remote)"
kill -9 $remote 2>/dev/null
exit $result
