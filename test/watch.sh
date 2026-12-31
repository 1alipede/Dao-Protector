# Every test of the watch, most at the same time, in about a minute. Run in Git Bash. "watch.sh click" does the one real click instead: it takes the mouse and the focus for about a second.
cd "$(dirname "$0")/.." || exit 1
d=$(mktemp -d test/watch.XXXXXX) || exit 1
# A pretend game that is still open keeps its file. It closes by itself.
trap 'for n in $(seq 60); do rm -rf "$d" 2>/dev/null; [ -e "$d" ] || break; sleep 1; done' EXIT
powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 -Main WatchTest -Out "$d/WatchTest.exe" -Add test/WatchTest.cs -Skip "${SKIP:-Kind.cs,Tips.cs,Window.cs,Window.Tips.cs,Window.Draw.cs,Window.Small.cs,Main.cs}" || exit 1
# Of those that need the whole processor, no more at once than it has cores, less two.
most=$(($(nproc) - 2)); [ $most -ge 3 ] || most=3
bad=0; pids=(); first=(); parts=(links alchemy lost opens brews minimized whole late refused broken returns rests prizes sweeps stays leaves cards feeds plans "" visit water snow toolbar trips trips100 trips65 trips80 trips130 covered80 covered100 covered130 sent tidy tidypouch gardens pauses studies pouch pouchstops pouchmany pouchempty pouchweak pouchsure pouchfog pouchfoglower pouchother pouchlower pouchsleep pouchboosts pouchfortune pouchblind1 pouchblind2 pouchblind3 pouchblind4 pouchblind5 pouchblind6 pouchblind7 pouchblind8 pouch100 pouch65 pouch80 pouch110 pouch125 pouch130 pouch150 scale60 scale70 scale80 scale90 scale110 scale120); [ $# = 0 ] || parts=("$@")
# The pictures of "water" need the whole processor, and the others look at the clock, so it waits for them. So does "visit". The end of "links" only waits, so nobody waits for that.
# Not all at the same moment: a start needs the processor the most.
for t in "${parts[@]}"; do case $t in water|snow|visit|toolbar|trips*|covered*|sent|tidy*|pouch*|scale*|gardens) for p in "${first[@]}"; do wait $p || bad=1; done; first=(); while [ "$(jobs -rp | wc -l)" -ge "$most" ]; do sleep .2; done;; esac; (timeout 90 "$d/WatchTest.exe" $t > "$d/${t:-rules}.txt" 2>&1; e=$?; [ $e != 124 ] || echo "FAIL took too long" >> "$d/${t:-rules}.txt"; exit $e) & pids+=($!); case $t in water|snow|visit|links|toolbar|trips*|covered*|sent|tidy*|pouch*|scale*|gardens) ;; *) first+=($!);; esac; sleep .3; done
for p in "${pids[@]}"; do wait $p || bad=1; done
for t in "${parts[@]}"; do echo "== ${t:-rules}"; cat "$d/${t:-rules}.txt"; done
exit $bad
