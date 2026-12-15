import json,os,shutil,sys
SRC='/home/user/ext/ph_out'; DST=sys.argv[1]
m=json.load(open(SRC+'/manifest.json'))
assets=[]
VEG='''
## Cartões de folhagem (veg_*)

`veg_fir_top_d.png` e `veg_grass_d.png` são renderizações (vista ortográfica, com transparência) de modelos Poly Haven CC0, geradas por `Tools/vegetation/make_cards.py`:

| Textura | Modelo Poly Haven | Autores |
|---|---|---|
| veg_fir_top_d | [fir_sapling](https://polyhaven.com/a/fir_sapling) | Rob Tuytel, Rico Cilliers |
| veg_grass_d | [grass_medium_02](https://polyhaven.com/a/grass_medium_02) | Rico Cilliers |
'''
for k,v in m.items():
    mats=[]
    for t in v['mats']:
        mats.append(dict(key=t['key'],color=t['color'],metal=t['metal'],rough=t['rough'],blend=t['alpha']=='BLEND',cutout=t['alpha']=='MASK',cutoff=t['cutoff'],d=t['d'] or '',n=t['n'] or '',m=t['m'] or ''))
    assets.append(dict(name=k,source=v['source'],authors=v['authors'],parts=v['parts'],mats=mats))
for sub in ('Meshes','Tex'):
    d=os.path.join(DST,sub); shutil.rmtree(d,ignore_errors=True); shutil.copytree(os.path.join(SRC,sub),d)
json.dump(dict(assets=assets),open(os.path.join(DST,'ph_manifest.json'),'w'),separators=(',',':'))
with open(os.path.join(DST,'CREDITS.md'),'w') as f:
    f.write('# Modelos 3D — créditos e licença\n\nTodos os modelos e texturas desta pasta vêm do **Poly Haven** (https://polyhaven.com) e são licenciados em **CC0 1.0 Universal (domínio público)**: uso comercial livre, sem atribuição obrigatória. Mesmo assim, creditamos os autores.\n\nOs arquivos foram convertidos (malha binária `.bytes` + texturas no layout do URP Lit) por `Tools/polyhaven/convert.py`.\n\n| Asset no jogo | Modelo Poly Haven | Autores |\n|---|---|---|\n')
    for a in assets: f.write(f"| {a['name']} | [{a['source']}](https://polyhaven.com/a/{a['source']}) | {', '.join(a['authors'])} |\n")
    f.write(VEG)
print(len(assets))
