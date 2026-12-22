import wave,math,random,struct,pathlib
R=random.Random(351)
for hit in (0,1):
 path=pathlib.Path(__file__).resolve().parent.parent/'Assets'/'Resources'/('StrikeContact.wav' if hit else 'StrikeAir.wav')
 samples=[]
 a=b=0
 for i in range(9600):
  t=i/32000
  n=R.uniform(-1,1)
  a+=(n-a)*(.26 if hit else .62-.47*t/.3)
  b+=(a-b)*.081
  if hit:
   v=(a+math.sin(6.283*(112*t+4*math.sin(18*t)))*.5+math.sin(t*13600)*.12*math.exp(-t*86))*math.exp(-t*23)*(1-math.exp(-t*1400))
  else:
   v=(a*.22+b*.86)*math.exp(-((t-.11)/.053)**2)*(1-math.exp(-t*120))
  samples.append(v)
 with wave.open(str(path),'wb') as f:
  f.setparams((1,2,32000,len(samples),'NONE',''))
  k=25300/max(map(abs,samples))
  f.writeframes(b''.join(struct.pack('<h',round(x*k)) for x in samples))
