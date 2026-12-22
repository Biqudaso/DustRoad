"""Layered game sound cues and procedural smoke/skin textures."""
import numpy as np
from scipy.ndimage import gaussian_filter
from scipy.io.wavfile import write
from scipy.signal import butter,sosfilt
from PIL import Image
from pathlib import Path
base=Path(__file__).resolve().parents[1]
out=base/'Assets/Resources'
rng=np.random.default_rng(1181)
R=32000
def noise(a,b):
 x=sosfilt(butter(2,[a,b],fs=R,btype='bandpass',output='sos'),rng.normal(size=len(t)))
 return x/np.std(x)
def env(start,fade):
 z=np.maximum(t-start,0)
 return np.minimum(z*3200,1)*np.exp(-z/fade)
for index,name in enumerate(['SideReport','RoofReport','FireRush']):
 t=np.arange(int(R*[1.07,.52,.46][index]))/R
 if index==2:
  x=noise(57,320)+.36*noise(560,3100)
  x*=np.sin(np.pi*t/.46)**.6
 else:
  x=noise(1200,7880)*env(.002,.013)*1.45+noise(170,1200)*env(.004,.045)
  x+=noise(68,220)*env(.007,.086)*1.55+np.sin(6.28*t*(73+110*np.exp(-t*74)))*env(.003,.057)
  x+=.39*noise(2000,5650)*(env(.034,.004)+env(.061,.012))
  for p in [.078,.132,.184,.29]:
   x+=noise(120,1490)*env(p,.095)*.13
  x+=.29*noise(115,715)*env(.118,.29)
 x=np.tanh(x*1.27)*np.minimum(1,(t[-1]-t)/.045)
 write(out/(name+'.wav'),R,np.int16(x*28200))
def field(s):
 x=gaussian_filter(rng.normal(size=(n,n)),s,mode='wrap');return x/np.std(x)
n=256
y,x=np.mgrid[-1:1:n*1j,-1:1:n*1j]
r=np.hypot(x,y)
f=field(12)*.12+field(6)*.075+field(2)*.04+field(.65)*.018
for name,v in [('CloudPuff',(1-r+.86*f)*np.clip(3-3*r,0,1)),('FlarePuff',np.exp(-r*r*7)*(1+f*2)*np.clip((1-r)*4,0,1)),('ShotTrail',np.exp(-x*x*35-y*y*4))]:
 Image.fromarray(np.uint8(255*np.clip(v,0,1))).save(out/(name+'.png'))
n=1024
blood=field(24)+.57*field(7)+.28*field(2)+.13*field(.65)
veins=np.exp(-np.abs(field(19)+.17*field(4))*9)
height=field(2)*.06+field(.62)*.035+veins*.1
dy,dx=np.gradient(height)
skin=np.stack([.52+blood*.137,veins,.5+dx*3,.5+dy*3],axis=2)
Image.fromarray(np.uint8(255*np.clip(skin,0,1))).save(out/'Mottled.png')
