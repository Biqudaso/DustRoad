import json, hashlib, pathlib, concurrent.futures, urllib.request,time
base=pathlib.Path(__file__).resolve().parent/"Haven"
def fetch(url):
 for i in range(3):
  try:
   req=urllib.request.Request(url,headers={'User-Agent':'DustRoad/1.0 (Unity local environment art)'})
   with urllib.request.urlopen(req,timeout=19) as h:return h.read()
  except Exception:
   if i==2:raise
   time.sleep(1)
def asset(name):
 try:
  d=base/name
  d.mkdir(parents=True,exist_ok=True)
  j=d/'index.json'
  if not j.exists():j.write_bytes(fetch('https://api.polyhaven.com/files/'+name))
  meta=json.loads(j.read_bytes())
  file=meta['gltf']['1k']['gltf']
  parts={name+'.gltf':file,**file['include']}
  if name=='fern_02':
   mask='textures/fern_02_alpha_1k.png'
   parts[mask]=meta['blend']['1k']['blend']['include'][mask]
  for k,v in parts.items():
   p=(d/k).resolve()
   assert d in p.parents and v['url'].startswith('https://dl.polyhaven.org/')
   if p.exists() and hashlib.md5(p.read_bytes()).hexdigest()==v['md5']:continue
   data=fetch(v['url'])
   assert hashlib.md5(data).hexdigest()==v['md5']
   p.parent.mkdir(parents=True,exist_ok=True)
   p.write_bytes(data)
  print(name,'ok',flush=True)
 except Exception as e:print(name,repr(e),flush=True)
with concurrent.futures.ThreadPoolExecutor(4) as pool:
 list(pool.map(asset,'old_tyre concrete_road_barrier dead_tree_trunk rock_07 metal_toolbox wooden_crate_02 tree_stump_02 fern_02 metal_trash_can trashbag barrel_03'.split()))
