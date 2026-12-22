"""Offline six-cylinder exhaust, intake, gravel and contact Foley."""
from pathlib import Path
from scipy.signal import butter,sosfilt,fftconvolve
from scipy.io.wavfile import write
import numpy as np
R=32000
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Drive'
out.mkdir(parents=True,exist_ok=True)
rand=np.random.default_rng(193)
def bp(x,l,h):
    return sosfilt(butter(2,[l,h],fs=R,btype='bandpass',output='sos'),x)
def rms(x):return np.std(x)+1e-9
def unit(x):return x/rms(x)
def save(name,x,level=.14):
    x=x-np.mean(x)
    x=x*min(level/rms(x),.87/np.max(abs(x)))
    write(out/(name+'.wav'),R,np.int16(x*32767))
    return x
L=5*R
def loop(y):
    # Splice a full half second, preserving phase for periodic ignition harmonics.
    win=np.sin(np.arange(R//2)*np.pi/R)**2
    z=y[R:R+L].copy()
    z[:R//2]=z[:R//2]*win+y[R+L:R+L+R//2]*(1-win)
    return z
noise=lambda:rand.normal(size=7*R)
t=np.arange(7*R)/R
loops=[]
for rpm in (720,1320,2040,2640):
    rate=rpm/20
    pulses=np.zeros(len(t))
    for i in range(int(7*rate)):
        idx=int(R*(i+.013*np.sin(i*.63)+rand.uniform(-.016,.016))/rate)
        pulses[idx]=(1,.73,.92,.85,.94,.81)[i%6]*rand.uniform(.81,1.13)
    time=np.arange(int(R*.092))/R
    def mode(fall,hz):
        return np.exp(-time*fall)*np.sin(6.283185*time*hz*(1+.15*np.exp(-time*93)))
    impulse=mode(67,85)+.5*mode(95,154)+.16*mode(172,384)+.09*mode(212,811)
    exhaust=unit(fftconvolve(pulses,impulse)[:len(t)])
    envelope=fftconvolve(pulses,np.exp(-time*250))[:len(t)]
    engine=.73*exhaust+.46*unit(bp(noise(),43,172))+.24*unit(bp(noise()*envelope,240,1050))+.14*unit(bp(noise(),155,490))
    engine+=.09*unit(bp(noise()*np.roll(envelope,94),1080,2610))
    loops.append(save('Six'+str(rpm),loop(bp(np.tanh(.74*engine),29,3200)),.18))
save('Intake',loop(unit(bp(noise(),163,590))+.34*unit(bp(noise(),720,2100))+.13*unit(bp(noise(),1920,5110))))
save('Slipstream',loop(unit(bp(noise(),58,274))+.43*unit(bp(noise(),230,812))+.13*unit(bp(noise(),1050,2350))))
save('Shower',loop(unit(bp(noise(),480,2600))+.53*unit(bp(noise(),1800,7300))))
steps=[]
for family in ('Boot','Paw','Claw','Drag','Silt','Brush'):
 for j in range(3):
    u=t[:int(.47*R)]
    def grain(a,b):return unit(bp(rand.normal(size=len(u)),a,b))
    peak={'Boot':103,'Paw':70,'Claw':145,'Drag':88,'Silt':120,'Brush':171}[family]*rand.uniform(.91,1.08)
    def hit(pos,fall):
        v=np.maximum(0,u-pos)
        return (1-np.exp(-v*1000))*np.exp(-v*fall)
    foot=(grain(54,161)*.6+np.sin(6.28*(peak+33*np.exp(-u*39))*u))*hit(.015,23)
    foot+=.5*grain(85,410)*hit(.07,29)
    scrape=grain(350,1900)*hit(.038,13)
    if family=='Paw':foot*=1.55
    elif family=='Drag':foot=foot*.08+grain(150,514)*np.sin(np.pi*u/.47)**3*.32
    elif family=='Silt':foot+=grain(640,3500)*hit(.062,13)*.42
    elif family=='Brush':foot+=grain(170,1140)*hit(.031,11)*.32
    for k in range(22 if family in ['Brush','Drag'] else 9):
        p=rand.uniform(.009,.23 if family in ['Brush','Drag'] else .11)
        foot+=rand.uniform(.04,.24)*grain(1000,3150)*hit(p,135)
    if family=='Claw':
        for p in [.01,.034,.055]:foot+=.39*grain(650,2140)*hit(p,110)
    x=save(family+str(j),(foot+.24*scrape)*np.minimum(1,(.47-u)*27),.096)
    if j==1:steps.extend([x,np.zeros(R//6)])
def demo(name,data):
    data=np.concatenate(data);fade=np.linspace(0,1,1300)
    data[:len(fade)]*=fade
    data[-len(fade):]*=1-fade
    write(out.parents[2]/name,R,np.int16(data*32767))
demo('Footfalls.wav',steps)
sec=np.arange(7*R)/R
rpm=np.interp(sec,[0,1.25,3.4,3.75,5.1,5.5,7],[720,720,2350,1500,2320,1470,760])
mix=np.zeros(len(sec))
for x,f in zip(loops,[720,1320,2040,2640]):
    phase=np.cumsum(rpm/f)
    gain=np.interp(rpm,[720,1320,2040,2640],np.eye(4)[[720,1320,2040,2640].index(f)])
    mix+=np.interp(phase%L,np.arange(L),x)*np.sqrt(gain)
demo('Diesel.wav',[np.clip(mix*(.51+.43*rpm/2640),-.97,.97)])
