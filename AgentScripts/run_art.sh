#!/bin/bash
# usage: run_art.sh Entry   -> runs ArtPass.Entry, prints result + only new console errors (truncated)
cd "F:/Repos/Unity/Metal Slug X"
CUR=$(unity command console status --format json --project-path . 2>/dev/null | python -c "import sys,json;print(json.load(sys.stdin)['cursor'])")
unity command script run --file AgentScripts/ArtPass.cs --entry ArtPass.$1 --project-path . 2>&1 | grep -E "^result|RUNTIME|COMPIL|error|Exception" | head -8
unity command console get --since $CUR --level warn --format json 2>/dev/null | python -c "
import sys,json
d=json.load(sys.stdin)
for e in d['entries']: print(e['level'], e['message'].split('\n')[0][:300])
"
