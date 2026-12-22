from PIL import Image, ImageDraw
import numpy as np
from scipy.ndimage import gaussian_filter as gf,maximum_filter
from math import *
import random as rnd
from pathlib import Path
root=Path(__file__).resolve().parents[1]/"Assets"/"Resources"
rnd.seed(13192)
r=rnd.uniform
def mv(p,a,d):return p[0]+d*sin(a),p[1]-d*cos(a)
def tint(col,s):return tuple(int(c*s) for c in col)+(255,)
for name in ['Cedar','Hazel','Fescue']:
 pic=Image.new("RGBA",(768,768),(37,53,29,0))
 draw=ImageDraw.Draw(pic)
 def branch(p,a,l,lv):
    end=mv(p,a,l)
    draw.line([p,end],tint((92,76,55),r(.7,1.15)),[1,2,4,7][lv])
    if lv:
        count=14 if lv==3 else 7 if lv==2 else 4
        for i in range(count):
            k=(i+r(.1,.85))/count
            for s in (-1,1):
                branch(mv(p,a,k*l),a+s*r(.46,1.12),l*r(.34,.56)*(1-.69*k),lv-1)
    else:
        for _ in range(11):
            q=mv(p,a,l*r(.08,1.07))
            angle=a+r(-1.3,1.3)
            cedar=name=='Cedar'
            size=r(9,25) if cedar else r(12,35)
            tip=mv(q,angle,size)
            center=mv(q,angle,size*.49)
            c=(66,92,65) if cedar else (111,132,60)
            for s in [-1,1]:
                draw.polygon([q,tip,mv(center,angle+s*pi/2,size*(.08 if cedar else .32))],tint(c,r(.57,1.42)),None)
 if name=='Fescue':
    for i in range(330):
        a=r(-1.1,1.1); x=r(-160,160)
        p=(384+x,797)
        h=r(170,705)*(1-.002*abs(x))
        mid=mv(p,a*.33,h*.58); tip=mv(mid,a,h*.42)
        draw.polygon([p,(mid[0]-3,mid[1]),tip,(mid[0]+3,mid[1]),(p[0]+7,p[1])],tint((150,134,68),r(.47,1.44)))
 else:branch((380,766),.012,669,3)
 pic.save(root/(name+'.png'))
rs=np.random.default_rng(813)
def field(s):
 z=gf(rs.normal(size=(1024,1024)),s,mode='wrap')
 return z/z.std()
grain=field(.6)
bloom=field(29)*.56+field(6)*.26+field(1.8)*.16+grain*.15
streak=field((66,3))*.48+field((17,1))*.36+grain*.23
rough=field(2)*.12+grain*.24
crack=np.maximum(0,1-abs(field(60)+field(8)*.052+field(1)*.01)*37)
Image.fromarray(np.uint8(255*np.clip(np.stack([.5+bloom*.26,.5+streak*.3,.5+rough*.57-crack*.5],2),0,1))).save(root/'Spall.png')
