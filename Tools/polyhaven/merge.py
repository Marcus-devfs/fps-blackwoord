"""Adds converted models (convert.py OUT spec.json) to Resources/PH without touching the ones already there.
usage: merge.py <converted dir> <Resources/PH>"""
import json,os,shutil,sys
SRC,DST=sys.argv[1:3]
new=json.load(open(SRC+'/manifest.json')); man=json.load(open(DST+'/ph_manifest.json'))
have={a['name']:a for a in man['assets']}
rows=[]
for k,v in new.items():
    mats=[dict(key=t['key'],color=t['color'],metal=t['metal'],rough=t['rough'],blend=t['alpha']=='BLEND',cutout=t['alpha']=='MASK',cutoff=t['cutoff'],d=t['d'] or '',n=t['n'] or '',m=t['m'] or '') for t in v['mats']]
    if k not in have: rows.append(f"| {k} | [{v['source']}](https://polyhaven.com/a/{v['source']}) | {', '.join(v['authors'])} |\n")
    have[k]=dict(name=k,source=v['source'],authors=v['authors'],parts=v['parts'],mats=mats)
for sub in ('Meshes','Tex'):
    for f in os.listdir(os.path.join(SRC,sub)): shutil.copy(os.path.join(SRC,sub,f),os.path.join(DST,sub,f))
json.dump(dict(assets=list(have.values())),open(DST+'/ph_manifest.json','w'),separators=(',',':'))
c=open(DST+'/CREDITS.md').read(); i=c.index('\n## Cartões de folhagem')
open(DST+'/CREDITS.md','w').write(c[:i]+''.join(rows)+c[i:])
print(len(rows),'novos;',len(have),'no total')
