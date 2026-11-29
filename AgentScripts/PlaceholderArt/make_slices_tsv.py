"""Converts slices_characters.json + slices_environment.json to slices.tsv (line format parsed by SpriteSetup.cs)."""
import json
out = []
for f in ('slices_characters.json', 'slices_environment.json'):
    for s in json.load(open('AgentScripts/PlaceholderArt/' + f))['sheets']:
        out.append('S\t%s' % s['sheet'])
        for r in s['sprites']:
            out.append('R\t%s\t%d\t%d\t%d\t%d\t%s\t%s' % (r['name'], r['x'], r['y'], r['w'], r['h'], r['px'], r['py']))
open('AgentScripts/PlaceholderArt/slices.tsv', 'w', newline='\n').write('\n'.join(out) + '\n')
print(len(out), 'lines')
