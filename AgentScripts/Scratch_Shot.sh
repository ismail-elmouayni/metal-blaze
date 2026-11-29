#!/bin/bash
# usage: Scratch_Shot.sh x y name  (teleports player, waits, captures)
cd "F:/Repos/Unity/Metal Slug X"
SP="C:/Users/ismai/AppData/Local/Temp/claude/117df6790c62d81c/b636db35-94c0-4ec1-8c5d-42e7673e5300/scratchpad"
unity command script run --file AgentScripts/Scratch_Tp.cs --entry ScratchTp.To --args "[$1, $2]" --project-path . 2>&1 | head -1
sleep ${4:-2.5}
unity command capture game_view --output-path "$SP/$3.png" --project-path . 2>&1 | tail -1 > /dev/null
