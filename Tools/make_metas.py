"""Writes the missing .meta files under Assets/ (stable GUID from the path), so new assets keep their identity between
machines. Import settings come from the AssetPostprocessors in Assets/TheLastCounty/Editor. Usage: python3 Tools/make_metas.py"""
import os, hashlib
n = 0
for d, ds, fs in os.walk('Assets'):
    if 'Generated' in d.split(os.sep) or d.endswith('Settings'): continue
    ds[:] = [x for x in ds if not x.startswith('.') and x not in ('Generated',) and not (d == 'Assets/TheLastCounty' and x == 'Settings')]
    for x in ds + [f for f in fs if not f.endswith('.meta') and not f.startswith('.')]:
        p = os.path.join(d, x).replace(os.sep, '/')
        if os.path.exists(p + '.meta'): continue
        g = hashlib.md5(('tlc:' + p).encode()).hexdigest(); s = f'fileFormatVersion: 2\nguid: {g}\n'
        if os.path.isdir(p): s += 'folderAsset: yes\n'
        open(p + '.meta', 'w').write(s); n += 1
print(n, 'metas')
