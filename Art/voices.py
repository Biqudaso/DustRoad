"""Offline sound design. 3 calls per species, mono sources for Unity 3D playback."""
import numpy as np
from scipy.signal import butter,sosfilt,fftconvolve
from scipy.io.wavfile import write
from pathlib import Path
root=Path(__file__).resolve().parents[1]
out=root/'Assets/Resources/Calls'
out.mkdir(parents=True,exist_ok=True)
rng=np.random.default_rng(608)
rate=32000
spec=[
 ('Listener',88,420,1220,2,0.12,1.35),
 ('Screamer',280,880,1680,1,.72,1.32),
 ('Climber',104,510,1300,4,.29,.86),
 ('Mimic',176,620,1440,2,.62,1.65),
 ('Gazer',145,380,1040,1,.14,1.74),
 ('Burrower',46,214,560,5,.17,1.48),
 ('Behemoth',41,185,580,2,.53,1.75),
 ('Nightstalker',117,528,1380,1,.57,1.44),
 ('Bear',59,320,790,1,.47,1.31),
 ('Crawler',152,1020,1950,5,.08,.84),
 ('Clown',210,723,1420,4,.56,1.31),
 ('Echo',131,450,1170,2,.38,1.41),
 ('Sickle',81,648,1570,2,.21,1.49),
 ('Maw',65,372,970,7,.34,1.42),
 ('Hook',74,416,1090,2,.58,1.18)]
def norm(x):return x/max(1e-7,np.mean(x*x)**.5)
def bp(x,l,h):return sosfilt(butter(2,[l,h],fs=rate,btype='bandpass',output='sos'),x)
preview=[]
for name,f,a,b,num,tone,dur in spec:
 for kind in range(3):
    tm=dur*[1,.72,.62][kind]
    t=np.arange(int(rate*tm))/rate
    u=t/tm
    noise=lambda:rng.normal(size=len(t))
    mod=lambda hz:np.interp(t,np.arange(int(hz*tm)+2)/hz,rng.uniform(-1,1,int(hz*tm)+2))
    pulse=np.sin(np.pi*(u*num+.06*mod(6)))**2
    arc=np.sin(np.pi*u**(.54 if kind else 1.2))
    pitch=f*(1+.08*mod(22)+.13*pulse+arc*[.16,.54,.24][kind]-u*[.12,.24,.49][kind])
    phase=np.cumsum(pitch/rate)*2*np.pi
    glottis=np.tanh(1.55*np.sin(phase)+.49*np.sin(phase*.5))+.43*np.cos(phase*2.01)
    glottis+=.25*np.sin(phase*3+.5*mod(18))
    buzz=(.48+np.maximum(0,np.cos(phase))**8)*(1+.31*mod(47))
    src=noise()*buzz+.58*glottis
    y=.66*norm(bp(src,a*.75,a*1.21))+.31*norm(bp(src,b*.76,b*1.17))
    y+=tone*norm(bp(glottis,65,830))+.45*norm(bp(noise(),85,305))
    if name in ['Sickle','Climber','Crawler','Behemoth']:
        # Teeth scraping and shell impacts, with irregular resonant decays
        for hit in rng.uniform(.04,.81,{'Sickle':15,'Climber':6,'Crawler':8,'Behemoth':3}[name]):
            k=np.maximum(t-hit*tm,0)
            hz=rng.uniform(640,940) if name=='Sickle' else a*.75
            for ratio in [1,1.62,2.27]:
                y+=.34*np.sin(6.283*hz*ratio*k)*np.exp(-21*k)
    if name in ['Maw','Burrower']:
        for hit in rng.uniform(.02,.94,36):
            k=np.maximum(t-hit*tm,0)
            y+=np.sin(6.283*rng.uniform(140,480)*(k+4*k*k))*np.exp(-38*k)
    if name in ['Hook','Nightstalker','Bear']:
        y+=norm(bp(noise()*buzz,128,490))*.74+.51*np.sin(phase*.493)
    if name=='Sickle':y+=.32*np.sin(phase*2.42+.8*np.sin(t*47))
    depth=.81 if name in ['Mimic','Clown','Listener','Climber'] else .46
    y*=arc**.84*(1-depth+depth*pulse)
    y=np.tanh(.47*y)
    if name in ['Echo','Gazer','Mimic']:
        d=int(rate*.17)
        y[d:]+=.54*y[:-d].copy()
    k=np.arange(int(.32*rate))/rate
    ir=rng.normal(size=k.size)*np.exp(-k*17)*(k>.018)
    wet=fftconvolve(y,ir/np.linalg.norm(ir))
    wet[:len(y)]+=y*7
    wav=bp(wet,51,3900)
    wav*=min(.75/np.max(np.abs(wav)),.108/np.std(wav))
    write(out/f'{name}{kind}.wav',rate,(wav*32767).astype(np.int16))
    if kind==1 and name in ['Sickle','Maw','Hook']:preview.extend([wav,np.zeros(rate//3)])
write(root/'CreatureCalls.wav',rate,(np.concatenate(preview)*32767).astype(np.int16))
