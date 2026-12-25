# Every test of the watch, most at the same time, in about a minute. Run in Git Bash. "watch.sh click" does the one real click instead: it takes the mouse and the focus for about a second.
cd "$(dirname "$0")/.." || exit 1
d=$(mktemp -d test/watch.XXXXXX) || exit 1
# A pretend game that is still open keeps its file. It closes by itself.
trap 'for n in $(seq 60); do rm -rf "$d" 2>/dev/null; [ -e "$d" ] || break; sleep 1; done' EXIT
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Main WatchTest -Out "$d/WatchTest.exe" -Add test/WatchTest.cs -Skip "${SKIP:-Window.cs,Window.Draw.cs,Window.Small.cs,Main.cs}" || exit 1
bad=0; pids=(); first=(); parts=(links alchemy lost opens brews minimized whole late refused broken "" visit water); [ $# = 0 ] || parts=("$@")
# The pictures of "water" need the whole processor, and the others look at the clock, so it waits for them. So does "visit". The end of "links" only waits, so nobody waits for that.
# Not all at the same moment: a start needs the processor the most.
for t in "${parts[@]}"; do case $t in water|visit) for p in "${first[@]}"; do wait $p || bad=1; done;; esac; (timeout 58 "$d/WatchTest.exe" $t > "$d/${t:-rules}.txt" 2>&1; e=$?; [ $e != 124 ] || echo "FAIL took too long" >> "$d/${t:-rules}.txt"; exit $e) & pids+=($!); case $t in water|visit|links) ;; *) first+=($!);; esac; sleep .3; done
for p in "${pids[@]}"; do wait $p || bad=1; done
for t in "${parts[@]}"; do echo "== ${t:-rules}"; cat "$d/${t:-rules}.txt"; done
exit $bad
