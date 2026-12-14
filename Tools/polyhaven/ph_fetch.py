import json,urllib.request,os,sys,concurrent.futures as cf
UA={'User-Agent':'TLC-asset-fetcher/1.0'}
RAW=sys.argv[1]
def get(u): return urllib.request.urlopen(urllib.request.Request(u,headers=UA),timeout=120).read()
def fetch(i,res='1k'):
    f=json.loads(get('https://api.polyhaven.com/files/'+i)); info=json.loads(get('https://api.polyhaven.com/info/'+i))
    g=f['gltf'][res]['gltf']; d=os.path.join(RAW,i); os.makedirs(os.path.join(d,'textures'),exist_ok=True)
    if not os.path.exists(os.path.join(d,i+'.gltf')):
        for rel,v in g['include'].items():
            open(os.path.join(d,rel),'wb').write(get(v['url']))
        open(os.path.join(d,i+'.gltf'),'wb').write(get(g['url']))
    json.dump(info,open(os.path.join(d,'info.json'),'w'))
    return i
if __name__=='__main__':
    ids=sys.argv[2:]
    with cf.ThreadPoolExecutor(8) as ex:
        for r in ex.map(fetch,ids): print('ok',r)
