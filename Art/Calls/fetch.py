import requests, re, concurrent.futures, pathlib, sys
base=pathlib.Path(__file__).resolve().parent
def fetch(id):
 try:
  url='https://freesound.org/s/'+id+'/'
  r=requests.get(url,timeout=15);r.raise_for_status()
  if 'creativecommons.org/publicdomain/zero/1.0/' not in r.text:
   print(id,'skip license',flush=True);return
  name=re.search('<title>Freesound - (.*?)</title>',r.text)[1]
  source=re.search('data-static-file-url="(https://cdn.freesound.org/previews/[^"]+)"',r.text)[1]
  p=base/(id+'.mp3')
  data=requests.get(source,timeout=20);data.raise_for_status()
  p.write_bytes(data.content)
  (base/(id+'.txt')).write_text(f'[{name}]({url})',encoding='utf-8')
  print(id,name,len(data.content),flush=True)
 except Exception as ex: print(id,str(ex),flush=True)
with concurrent.futures.ThreadPoolExecutor(6) as pool:
 list(pool.map(fetch,sys.argv[1:]))
