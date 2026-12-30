#!/bin/bash
# Server test: run.sh <game folder>. Build the mod and run build.py first.
# Loads the release zip with a probe mod on real dedicated servers: a flat world (behaviour), a normal
# world (spawning), then a restart of the normal world (saving). Prints everything except the passes.
# On Linux, libe_sqlite3.so and libSkiaSharp.so must be in the game folder and its Lib folder.
set -e
GAME=$(realpath "$1"); HERE=$(dirname "$(realpath "$0")"); REPO=$(dirname "$HERE"); T=$(mktemp -d)
VER=$(python3 -c "import json;print(json.load(open('$REPO/modinfo.json'))['version'])")
ZIP=$(ls "$REPO"/releases/*_m"$VER"_*.zip)
dotnet build "$HERE/Probe.csproj" -c Release -v q -clp:ErrorsOnly -o "$T/out" -p:GameDir="$GAME" -p:OwlDll="$REPO/bin/Release/net10.0/AvianHaven.$VER.dll"
echo '{"type":"code","modid":"avprobe","name":"probe","version":"1.0.0","dependencies":{"game":"","owlwood":""}}' > "$T/modinfo.json"
serve() { (cd "$GAME"; PROBE=$1 timeout 170 dotnet VintagestoryServer.dll --dataPath "$2" > "$2/out-$1.txt" 2>&1 || true); grep -hE "PROBE|\[Error\]|\[Fatal\]" "$2/Logs/server-main.log" > "$T/$1.txt" || true; }
for m in flat spawn; do
  d=$T/$m; mkdir -p "$d/Mods"; cp "$ZIP" "$d/Mods/"; (cd "$T"; zip -qj "$d/Mods/avprobe.zip" modinfo.json out/AvProbe.dll)
  (cd "$GAME"; dotnet VintagestoryServer.dll --dataPath "$d" --genconfig > /dev/null 2>&1 || true)
  python3 - "$m" "$d" <<'P'
import json,sys
m,d=sys.argv[1:]
c=json.load(open(d+'/serverconfig.json'))
w=dict(Seed='12345',SaveFileLocation=d+'/Saves/w.vcdbs',WorldName=m,AllowCreativeMode=True,PlayStyle='surviveandbuild',PlayStyleLangCode='surviveandbuild-bands',WorldType='standard')
if m=='flat':w.update(PlayStyle='creativebuilding',PlayStyleLangCode='creativebuilding',WorldType='superflat')
c.update(Port=42420 if m=='flat' else 42421,ModPaths=['Mods',d+'/Mods'])
c['WorldConfig'].update(w)
json.dump(c,open(d+'/serverconfig.json','w'))
P
done
serve flat "$T/flat" & (serve spawn "$T/spawn"; serve reload "$T/spawn") & wait
for m in flat spawn reload; do echo "== $m: $(grep -c 'PROBE PASS' "$T/$m.txt") passed, $(grep -cE 'PROBE FAIL|\[Error\]|\[Fatal\]' "$T/$m.txt") failed"; grep -v "PROBE PASS" "$T/$m.txt" | sed -E 's/^[^]]*\] //'; done
