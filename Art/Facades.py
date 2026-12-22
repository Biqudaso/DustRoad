from pathlib import Path
import concurrent.futures as cf,urllib.request as u,json
root=Path(__file__).resolve().parent
def fetch(url):
 return u.urlopen(u.Request(url,headers={'User-Agent':'DustRoad/1.0 (environment art)'}),timeout=26).read()
def go(name):
 try:
  j=json.loads(fetch('https://api.polyhaven.com/files/'+name))
  for kind in ['Diffuse','nor_gl','Rough']:
   f=j[kind]['2k']['jpg'];p=root.parent/'Assets'/'Resources'/(name+'_'+kind+'.jpg')
   if not p.exists():p.write_bytes(fetch(f['url']))
   print(p.name,p.stat().st_size,flush=True)
 except Exception as e:print(name,e,flush=True)
with cf.ThreadPoolExecutor(7) as pool:list(pool.map(go,['weathered_brown_planks','painted_plaster_wall','rust_coarse_01','asphalt_02','rough_plaster_03','peeling_painted_wall','corrugated_iron']))
