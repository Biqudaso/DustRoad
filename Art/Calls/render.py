from pathlib import Path
import os,sys,subprocess,shutil
import numpy as np
from scipy import signal,ndimage
from scipy.io import wavfile
base=Path(__file__).resolve().parent
out=base.parents[1]/'Assets'/'Resources'/'Calls'
ffmpeg=shutil.which('ffmpeg') or next((Path(os.getenv('LOCALAPPDATA'))/'uv/cache').rglob('ffmpeg-win-x86_64*.exe'))
sr=24000
files={}
for p in sorted(base.glob('*.mp3')):
 raw=subprocess.check_output([ffmpeg,'-loglevel','error','-i',p,'-ar',str(sr),'-ac','1','-f','f32le','-'])
 a=np.frombuffer(raw,np.float32).astype(float)
 env=ndimage.maximum_filter1d(abs(a),int(sr*.11))
 cuts=np.flatnonzero(np.diff(np.r_[0,env>env.max()*.058,0])).reshape(-1,2)
 files[int(p.stem)]=[a[i:j] for i,j in cuts if j-i>sr*.18]
 print(p.stem,round(len(a)/sr,1),[round(len(v)/sr,2) for v in files[int(p.stem)]][:40])
z,f,d,b,s,h,w,r=181068,245222,366096,432195,442198,476947,559957,752375
# Foreground, resonance layer, playback rate, lowpass, throat pulsing frequency, early reflection.
profiles={
'Listener':(z,r,.83,3400,0,0),'Screamer':(d,z,1.16,4600,16,84),
'Climber':(w,f,1.08,4000,10,0),'Mimic':(z,s,1.06,3700,0,172),
'Gazer':(r,d,.92,3200,5,154),'Burrower':(f,b,.75,2100,23,0),
'Behemoth':(d,b,.63,2600,0,63),'Nightstalker':(h,s,.98,3900,11,36),
'Bear':(b,620563,.84,3050,0,0),'Crawler':(s,z,1.22,4200,19,0),
'Clown':(z,h,1.29,3950,7,115),'Echo':(f,z,1.11,3450,0,213),
'Sickle':(s,d,.93,3700,13,74),'Maw':(r,f,.66,2450,27,0),
'Hook':(620563,b,.71,3450,9,46)}
def clip(src,index,length,rate,start):
 parts=files[src]
 x=parts[index%len(parts)]
 off=int(max(0,len(x)-length*rate)*start)
 t=np.arange(length)*rate+off
 y=np.interp(t,np.arange(len(x)),x,right=0)
 y/=np.max(abs(y))+.00001
 return y
for i,(name,(primary,secondary,rate,low,pulse,delay)) in enumerate(profiles.items()):
 for v in range(2):
  for act in range(3):
   k=i*7+act+3*v
   duration=[1.21,.77,1.52][act]*(1.12 if rate<.82 else 1)
   n=int(sr*duration);t=np.arange(n)/sr
   pitch=rate*[.88,1,.82][act]*(1.054 if v else .978)
   lead=clip(primary,k,n,pitch,((k*17)%23)/23)
   bed=clip(secondary,k+4,n,pitch*.77,((k*13)%31)/31)
   if act==0:lead=lead[::-1].copy()
   if act==1:
    attack=clip(z,k+3,n,pitch*.92,0)
    lead+=attack*(.19 if primary==z else .36)*np.exp(-3*t)
   if pulse:lead*=.77+.23*np.sin(2*np.pi*(pulse*t+1.1*t*t))
   shift=int(sr*(.034 if act==1 else .083))
   lead[shift:]+=bed[:-shift]*(.45 if act!=2 else .66)
   if delay:
    j=int(sr*delay*.001)
    lead[j:]+=.27*lead[:-j]
   lead=signal.sosfilt(signal.butter(3,[62,low*(.69 if act==0 else 1)],fs=sr,btype='bandpass',output='sos'),lead)
   lead*=np.clip(t/[.164,.012,.046][act],0,1)*np.clip((duration-t)/[.41,.18,.55][act],0,1)**1.5
   lead=np.tanh(lead*.145/(np.sqrt(np.mean(lead**2))+.00001))
   lead*=min(.78/(abs(lead).max()+.001),.127/np.sqrt(np.mean(lead**2)))
   assert .074<np.sqrt(np.mean(lead**2))<.17
   wavfile.write(out/f"{name}{act}{'B' if v else 'A'}.wav",sr,np.round(lead*32767).astype(np.int16))
credits='\n'.join('- '+(base/f'{src}.txt').read_text(encoding='utf8') for src in sorted({a for pair in profiles.values() for a in pair[:2]}))
(base.parent/'Calls.md').write_text('# 荒野生物音效来源\n\n以下录音来自 Freesound。下载时逐页核对了 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) 标记。源文件为作者在 Freesound 提供的高质量 MP3 试听版。\n\n'+credits+'\n\n使用 Calls/render.py 分段、混合、滤波并控制响度。每种怪物各有环境音、攻击音和死亡音，每项有两种变化。游戏内以单声道 24 kHz PCM 播放并由 Unity 处理空间定位。\n',encoding='utf8')
