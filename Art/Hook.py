import bpy, math, random, os
from mathutils import Vector as V
from math import *
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(34)
r=random.uniform
D=os.path.dirname(__file__)
M=[]
for name,c,g in [('Abyss',(.018,.008,.014),.3),('Tendon',(.135,.036,.045),.35),('Carapace',(.048,.037,.042),.32),('Marrow',(.28,.234,.161),.44),('Ivory',(.56,.45,.278),.25),('Web',(.106,.031,.036),.46),('Ember',(1,.26,.03),.18)]:
 m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);m.roughness=g;m.use_nodes=True
 t=m.node_tree;bs=t.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*c,1);bs.inputs['Roughness'].default_value=g
 if name=='Ember':
  bs.inputs['Emission Color'].default_value=(*c,1);bs.inputs['Emission Strength'].default_value=1.7
 n=t.nodes.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=29
 b=t.nodes.new('ShaderNodeBump');b.inputs['Strength'].default_value=.4;b.inputs['Distance'].default_value=.022
 t.links.new(n.outputs[0],b.inputs['Height']);t.links.new(b.outputs[0],bs.inputs['Normal'])
 M.append(m)
a=[];f=[];ids=[]
def obj(name,o):
 m=bpy.data.meshes.new(name);m.from_pydata([V(v)-V(o) for v in a],[],f);m.update()
 slots=sorted(set(ids))
 for i in slots:m.materials.append(M[i])
 for p,i in zip(m.polygons,ids):p.material_index=slots.index(i);p.use_smooth=True
 ob=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(ob);ob.location=o
 a.clear();f.clear();ids.clear()
def face(i,*x):f.append(x);ids.append(i)
def grid(i,rows,close=True):
 w=len(rows[0]);k=len(a)
 for j,row in enumerate(rows):
  a.extend(row)
  if j:
   for u in range(w if close else w-1):
    q=k+(j-1)*w;v=(u+1)%w;face(i,q+u,q+v,q+v+w,q+u+w)
 if close:
  face(i,*reversed(range(k,k+w)));face(i,*range(len(a)-w,len(a)))
def tube(i,p,n=7,l=2,wide=1):
 p=[V(x) for x in p]
 path=[]
 for j in range(len(p)-1):
  A,B,C,E=p[max(0,j-1)],p[j],p[j+1],p[min(j+2,len(p)-1)]
  for h in range(l):
   t=h/l;path.append((B*2+(C-A)*t+(2*A-5*B+4*C-E)*t*t+(-A+3*B-3*C+E)*t**3)/2)
 path.append(p[-1]);rows=[];x=None
 for j,P in enumerate(path):
  d=(path[min(len(path)-1,j+1)]-path[max(0,j-1)]).to_3d().normalized()
  if x is None:x=d.orthogonal().normalized()
  y=d.cross(x).normalized();x=y.cross(d).normalized()
  rows.append([P.to_3d()+max(.0006,P.w)*r(.932,1.06)*(cos(h*tau/n)*x+wide*sin(h*tau/n)*y) for h in range(n)])
 grid(i,rows)
def oval(i,x,y,z,X,Y,Z,n=10):
 rows=[]
 for j in range(7):
  t=pi*(j+.05)/6.1-pi/2
  rows.append([(x+X*cos(t)*cos(tau*u/n),y+Y*cos(t)*sin(tau*u/n),z+Z*sin(t)) for u in range(n)])
 grid(i,rows)
def spike(i,b,e,R,dx=0,dy=0,dz=0,n=6):
 tube(i,[(*b,R),(*(V(b).lerp(V(e),.48)+V((dx,dy,dz))),R*.55),(*e,0)],n,2)
tube(2,[(0,-.94,1.36,.15),(0,-.58,1.28,.4),(0,-.25,1.21,.47),(0,.32,1.07,.28),(0,.75,.95,.33),(0,1,.83,.12)],20,4)
for s in [-1,1]:
 for j in range(9):
  y=-.49+.131*j;z=1.42-.037*j;w=.43-.016*j
  tube(3 if j%2==0 else 2,[(s*.09,y+.15,z+.21,.05),(s*w,y+.09,z,.067),(s*w,y,z-.27,.054),(s*.19,y-.12,z-.49,.023),(0,y-.16,z-.53,0)],8,3)
  spike(3,(s*.24,y,z+.07),(s*.38,y+.33,z+.43),.073,0,0,.05)
 for j in range(8):
  y=r(-.78,.35)
  spike(1,(s*.22,y,.91),(s*.18,y-.04,r(.53,.71)),.02)
for j in range(12):
 y=-.75+j*.14;z=1.73-.27*(y+.75)
 spike(3,(0,y,z-.13),(0,y+.23,z+r(.09,.29)),.09,0,-.05,.03)
for s in [-1,1]:
 for k in range(15):
  u=r(.75,1.14)
  tube(1 if k%3 else 3,[(s*.224,-.69,1.48,.017),(s*.434,-.21,1.19+r(-.2,.18),.021),(s*.35,.32,u,.008),(s*.25,.79,.78,.001)],6,3)
obj('Body',(0,0,1.2))
# skull gaping maw
def mouth(t,y=-1.18,w=.266,h=.342):
 return V((w*sin(t)*(1+.32*cos(t)+.09*sin(4*t)),y-.074*cos(t),1.35+h*cos(t)))
def rings(i,bands):
 grid(i,[[mouth(t*tau/36,y,w,h)+V((0,0,z)) for t in reversed(range(36))] for y,w,h,z in bands])
 del f[-2:];del ids[-2:]
rings(2,[(-.51,.09,.1,.09),(-.72,.365,.393,.09),(-.99,.397,.49,.045),(-1.151,.34,.425,.024),(-1.18,.266,.342,0)])
rings(1,[(-1.176,.267,.34,0),(-1.09,.23,.31,0),(-.98,.17,.216,0)])
rings(0,[(-1.177,.244,.316,0),(-1.06,.195,.254,0),(-1,.05,.07,0)])
face(0,*range(len(a)-36,len(a)))
for j in range(36):
 t=tau*j/36;v=mouth(t);p=mouth(t,-1.212,.188,r(.155,.234))
 p.y-=r(-.014,.083);p.z+=r(-.034,.033)
 spike(4,v,p,r(.012,.031),r(-.023,.019),-.023,r(-.017,.018))
 if j%7:
  spike(3,mouth(t+.078,-1.144,.238,.296),mouth(t+.14,-1.19,.147,r(.104,.221)),.012,0,-.027,-.003)
 if j%2:oval(1,*v,.037,.029,.024,7)
 tube(3 if j%3 else 2,[(*v,.014),(*mouth(t,-1.14,.344,.437),.028),(*mouth(t,-.99,.402,.5),.044),(*mouth(t+.135,-.78,.37,.41),.021),(*mouth(t,-.59,.26,.34),.002)],7,3)
 if j%4==0:
  spike(3,mouth(t,-.87,.35,.43),mouth(t,-.68,.48,.69),.048,0,-.05,.012)
tube(1,[(0,-1.09,1.23,.057),(.01,-1.22,1.21,.081),(.06,-1.34,1.12,.056),(.09,-1.36,1.08,0)],10,3)
for s in [-1,1]:
 for j in range(3):
  x=s*(.262+j*.041);y=-1.197+j*.056;z=1.7-.04*j
  oval(0,x,y,z,.05,.052,.071)
  oval(6,x+s*.012,y-.04,z,.012,.016,.023)
  tube(2,[(x-.067*s,y-.053,z+.06,.009),(x,y-.064,z+.043,.028),(x+.057*s,y-.018,z-.01,.007)],7,3)
 for j in range(11):
  x=r(.162,.34);y=r(-1.17,-.84)
  spike(2,(s*x,y,1.14),(s*(x-.03),y+.03,r(.61,.96)),.023,0,-.035,-.03)
for s in (-1,1):
 for k in range(11):
  t=s*(1.1+k*.115)
  p=mouth(t,-1.155,.299,.369)
  tube(1 if k%3 else 3,[(*p,.011), (p.x*.96,p.y-.026,p.z-.091,.004),(p.x*.86,p.y+.014,p.z-r(.18,.48),.0002)],5,3)
 for k in range(12):
  t=1.49+s*.4
  tube(1 if k%4 else 3,[(s*.04,-1.15,1.763,.013),(s*.18,-1.082,1.807+r(-.032,.022),.023),(s*.324,-.934+r(-.034,.012),1.68+r(-.087,.12),.012),(s*.233,-.545,1.467,.002)],5,3)
 for j in range(6):
  t=s*(.81+j*.094)
  p=mouth(t,-1.174,.277,.344);q=mouth(s*(2.37-j*.082),-1.124,.223,.31)
  tube(1,[(*p,.008),((p.x+q.x)*.57,-1.126,1.345,.003),(*q,.007)],5,2)
obj('Head',(0,-.62,1.42))
for s,l in [(1,'L'),(-1,'R')]:
 def T(i,p,*args):tube(i,[(s*x,y,z,w) for x,y,z,w in p],*args)
 for front in [True,False]:
  if front:
   p=[(.32,-.378,1.49,.113),(.47,-.44,1.29,.194),(.579,-.34,.96,.11),(.574,-.443,.8,.136),(.599,-.8,.272,.081),(.617,-.895,.131,.099)]
  else:
   p=[(.22,.65,1.15,.14),(.352,.66,.917,.215),(.43,.369,.531,.122),(.433,.78,.41,.098),(.469,1.03,.347,.076),(.484,.926,.135,.065)]
  T(2,p,14,4)
  for j in range(9):
   t=j*tau/9
   T(3 if j%3 else 1,[(x+w*.87*cos(t+.38*k),y+w*.87*sin(t+.38*k),z,w*r(.14,.32)) for k,(x,y,z,w) in enumerate(p)],6,2)
  x,y,z,w=p[-1];oval(2,s*x,y,.116,.15,.144,.097)
  for j in [-1,0,1]:
   X=x+.095*j;Y=y-.21+.043*abs(j)
   T(3,[(x+.069*j,y,.103,.064),(X,Y+.05,.123,.064),(X,Y,.085,.045)])
   T(4,[(X,Y+.018,.112,.043),(X+.024*j,Y-.067,.09,.028),(X+.05*j,Y-.117,.005,0)],8,3)
  for x,y,z,w in p[:5]:
   spike(3,(s*x,y,z),(s*(x+.159),y+.247,z+.16),w*.53,0,0,.04)
  obj(('Arm' if front else 'Leg')+l,(s*p[0][0],*p[0][1:3]))
 for k in [0,1]:
  y=-.11+.52*k;z=1.56-.17*k
  def tr(x,h):return V((s*(x+.19*k*h),y+.12*x+s*.2*h,z+h*(1-.27*k+.071*s)))
  root=tr(.198,0)
  top=[(.19,-.14,.12),(.44,.15,.096),(.57,.68,.112),(.82,.925,.079),(1.121,.977,.052),(1.334,.88,.024),(1.392,.74,.001)]
  tube(2,[(*tr(x,h),w) for x,h,w in top],12,4)
  for u in [-1,1]:
   tube(3,[(*(tr(x,h)+V((0,u*w*.83,w*.29))),w*.29) for x,h,w in top],7,3)
  prev=None
  for j in range(5):
   Q=[]
   for u in range(12):
    t=u/11
    h=.85-.16*j+.151*sin(pi*t)-.122*t-.22*t**4
    x=.56-.059*j+(.81-.132*j)*sin(1.73*t)
    Q.append(tr(x,h))
   tube(3,[(*v,.057*(1-u/11)**.86) for u,v in enumerate(Q)],8,1)
   if prev:
    R=[]
    for h in range(7):
     t=h/6
     R.append([Q[i].lerp(prev[i],t)+V((-s*.143,.04,.042))*sin(t*pi)*(i/8)**2 for i in range(9)])
    grid(5,R,False);grid(5,R[::-1],False)
    for i in (1,2,3,5,7,8):
     tube(1 if i%2 else 2,[(*row[i],.007) for row in R],5,1)
   prev=Q
  for i in range(6):
   x=.5+.086*i;h=.634+.327*sin(i*.32)
   spike(3,tr(x,h),tr(x-.067,h+.147),.041)
 obj('Wing'+l,(s*.22,0,1.47))
p=[(0,.86,.93,.127),(.24,1.18,.695,.094),(.54,1.42,.62,.067),(.79,1.438,.84,.062),(.83,1.354,1.14,.052),(.747,1.232,1.389,.036),(.832,1.189,1.639,0)]
tube(2,p,11,4)
for x,y,z,w in p[1:-1]:
 for s in [-1,1]:
  spike(3,(x,y,z),(x+.179*s,y,z+.214),w*.691,.027*s,0,.03)
obj('Tail',(0,.86,.93))
print('triangles',sum(len(p.vertices)-2 for o in bpy.context.scene.objects for p in o.data.polygons))
import bpy
from mathutils import noise
for ob in bpy.context.scene.objects:
 for vertex in ob.data.vertices:
  u=vertex.co+ob.location
  vertex.co+=noise.noise_vector(u*8.7)*.005+noise.noise_vector(u*33.4)*.0025+noise.noise_vector(u*2.2)*.019
 ob.data.update()
bpy.ops.export_scene.fbx(filepath=os.path.join(D,'../Assets/Resources/Hook.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False)
# Micro fissures
for m in bpy.data.materials:
 if not m.use_nodes or any(i in m.name for i in ['Vitreous','Eyes','Ember']):continue
 t=m.node_tree
 bs=t.nodes.get('Principled BSDF')
 if not bs:continue
 def node(q,x,y):
  n=t.nodes.new(q);n.location=x,y;return n
 a=node('ShaderNodeTexNoise',-800,140)
 a.inputs['Scale'].default_value=17;a.inputs['Detail'].default_value=7;a.inputs['Roughness'].default_value=.82;a.inputs['Distortion'].default_value=.53
 tex=node('ShaderNodeTexCoord',-1120,100)
 t.links.new(tex.outputs['Object'],a.inputs['Vector'])
 ramp=node('ShaderNodeValToRGB',-454,300)
 rgb=m.diffuse_color[:3]
 e=ramp.color_ramp.elements
 e[0].position=.29;e[0].color=(*(c*.15 for c in rgb),1)
 e[1].position=.67;e[1].color=(*(c*1.19 for c in rgb),1)
 e.new(.46).color=(rgb[0]*.61,rgb[1]*.43,rgb[2]*.36,1)
 t.links.new(a.outputs['Fac'],ramp.inputs['Fac']);t.links.new(ramp.outputs[0],bs.inputs['Base Color'])
 bump=node('ShaderNodeBump',-275,-77);bump.inputs['Strength'].default_value=.49;bump.inputs['Distance'].default_value=.009
 t.links.new(a.outputs['Fac'],bump.inputs['Height']);t.links.new(bump.outputs[0],bs.inputs['Normal'])
 if bs.inputs['Metallic'].default_value<.3:bs.inputs['Coat Weight'].default_value=.145
for scn in bpy.data.scenes:scn.view_settings.look='AgX - Medium High Contrast'
scene=bpy.context.scene
scene.world=bpy.data.worlds.new('Dusk');scene.world.color=(.017,.024,.037);scene.world.use_nodes=True;scene.world.node_tree.nodes["Background"].inputs[0].default_value=(.025,.039,.056,1)
def aim(o):o.rotation_euler=(V((0,0,1.27))-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(4.4,-7,2.88))
cam=scene.camera=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=3.87;aim(cam)
for loc,c,w in [((-3,-4,5),(1,.83,.66),540),((1,3,3),(.39,.78,1),760),((4,-2,2),(.84,.57,.51),255)]:
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;aim(o);o.data.energy=w;o.data.color=c;o.data.shape='DISK';o.data.size=3
scene.render.engine='CYCLES';scene.cycles.samples=5;scene.cycles.use_denoising=True
scene.render.resolution_x=1050;scene.render.resolution_y=895;scene.render.resolution_percentage=100
scene.render.filepath=os.path.join(D,'Hook.png')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(D,'Hook.blend'))
bpy.ops.render.render(write_still=True)

