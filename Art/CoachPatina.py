"""Bake a tileable 2.4 m mask for Road/Coachwork. RGB+A are data, not sRGB.
R pitting, G mud splash (positive) and chipped scratches (negative), BA relief gradients.
Run with numpy, scipy and pillow. The corresponding FBX has no unwrap on fittings.
"""
from pathlib import Path
import numpy as np
from scipy.ndimage import map_coordinates, gaussian_filter
from PIL import Image, ImageDraw
N=2048
rng=np.random.default_rng(1789)
def noise(nx,ny=None):
    ny=ny or nx
    p=np.indices((N,N),dtype=np.float32)
    p[0]*=ny/N
    p[1]*=nx/N
    return map_coordinates(rng.standard_normal((ny,nx),dtype=np.float32),p,order=1,mode="grid-wrap")
def blur(arr,s):
    return gaussian_filter(arr,s,mode="wrap")
def mask(p):
    return np.clip(p,0,1)
def stamps(count,kind):
    img=Image.new("L",(N,N))
    d=ImageDraw.Draw(img)
    u=rng.uniform
    for i in range(count):
        x,y=rng.integers(N,size=2)
        value=int(u(130,255))
        if kind=="mud":
            r=1+u(0,1)**5*18
            drift=u(-.22,.22)
            points=[]
            for _ in range(12):
                a=u(-4*r,4*r)
                b=u(-1.4*r,1.4*r)
                size=max(.8,u(.1,.65)*r)
                points.append((a,b+drift*a,size))
            points.append((0,0,r))
        else:
            rise=u(-.42,.42)
            run=int(u(26,288))
            steps=rng.uniform(-2,2,6)
            w=rng.integers(1,4)
        for xx in [x,x-N,x+N]:
            if xx<-320 or xx>N+320: continue
            for yy in [y,y-N,y+N]:
                if yy<-170 or yy>N+170: continue
                if kind=="mud":
                    for a,b,c in points:
                        d.ellipse((xx+a-c,yy+b-c,xx+a+c,yy+b+c),fill=value)
                else:
                    d.line([(xx+j*run/5,yy+j*run*rise/5+steps[j]) for j in range(6)],fill=value,width=int(w))
    return np.asarray(img,dtype=np.float32)/255
grain=rng.standard_normal((N,N),dtype=np.float32)
patina=sum(noise(5*2**i)*(.68**i) for i in range(9))
runs=noise(84,4)*.48+noise(460,11)*.29+noise(17,4)*.41
pits=mask(.46+.155*patina+.096*runs+.037*grain)
mud=stamps(590,"mud")*mask(1+grain*.08+noise(155)*.26)
score=blur(stamps(220,"slash"),.52)*mask(.89+noise(55)*.24+grain*.15)
splash=mask(.32+.076*runs+.056*noise(34)+.5*mud-.62*score)
h=.5*pits+.22*mud-.6*score+grain*.022+.08*noise(460)
dx,dy=[np.roll(h,-1,axis=i)-np.roll(h,1,axis=i) for i in [1,0]]
data=np.stack((pits,splash,mask(.5+dx*1.56),mask(.5-dy*1.56)),axis=-1)
print(np.percentile(pits,[10,50,80,90,96,99]),np.percentile(splash,[1,5,50,85,95,99]))
Image.fromarray(np.rint(data*255).astype("uint8")).save(Path(__file__).resolve().parents[1]/'Assets/Resources/CoachPatina.png')
