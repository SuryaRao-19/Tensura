from pathlib import Path
import json,csv
p=Path(__file__).resolve().parents[1]/'data'
load=lambda n:json.loads((p/n).read_text(encoding='utf-8'))
chap=load('chapters.json'); world=load('world.json'); ids={m['id'] for m in world['maps']}; assert sum(c['minutes'] for c in chap)==180
assert len(ids)==len(world['maps']); assert all(c['entry_map'] in ids for c in chap)
assert all(e['a'] in ids and e['b'] in ids for e in world['edges'])
for n in ['characters.json','skills.json']:
 a=load(n); assert len({x['id'] for x in a})==len(a)
print('Planning data checks passed; no game runtime tested.')
