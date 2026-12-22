import bpy as b,os,math,random
from mathutils import Vector as V
from math import sin,cos,pi
b.ops.wm.read_factory_settings(use_empty=True)
sc=b.context.scene
folder=os.path.dirname(__file__)
random.seed(22)
r=random.uniform
T=2*pi
mats=[]
for name,c,rough in [('Caul',(.332,.271,.223),.48),('Mucosa',(.24,.035,.037),.27),('Ligament',(.095,.027,.036),.43),('Talon',(.027,.016,.024),.32),('Abyss',(.006,.002,.005),.55),('Fang',(.57,.47,.308),.33),('Vitreous',(.47,.315,.108),.15),('Scar',(.356,.253,.194),.5)]:
 m=b.data.materials.new('Maw_'+name);m.diffuse_color=(*c,1);m.roughness=rough;mats.append(m);m.use_nodes=True;bs=m.node_tree.nodes.get("Principled BSDF");bs.inputs["Base Color"].default_value=(*c,1);bs.inputs["Roughness"].default_value=rough
def tube(p,c=0,n=9,k=2,scale=(1,1,1)):
 a=[V(v) for v in p];pts=[]
 for i in range(len(a)-1):
  x,y,z,w=a[max(i-1,0)],a[i],a[i+1],a[min(len(a)-1,i+2)]
  for j in range(k):
   t=j/k;pts.append(y+.5*t*((z-x)+t*((2*x-5*y+4*z-w)+t*(3*(y-z)+w-x))))
 pts.append(a[-1]);u=V((1,0,0));base=len(vs)
 for i,o in enumerate(pts):
  d=(pts[min(i+1,len(pts)-1)]-pts[max(0,i-1)]).xyz.normalized()
  if abs(d.dot(u))>.98:u=d.orthogonal().normalized()
  v=d.cross(u).normalized();u=v.cross(d)
  for j in range(n):
   t=T*j/n;q=o.xyz+max(.00045,o.w)*(u*cos(t)+v*sin(t))*(1+r(-.025,.025));vs.append(tuple(q[l]*scale[l] for l in range(3)))
   if i:
    h=base+i*n+j;h2=base+i*n+(j+1)%n;fs.append((h-n,h2-n,h2,h));ms.append(c)
 fs.extend([tuple(reversed(range(base,base+n))),tuple(range(len(vs)-n,len(vs)))]);ms.extend([c,c])
def oval(x,y,z,w,d,h,c,n=14):
 tube([(x/w,y/d,z/h-cos(pi*i/9),sin(pi*i/9)) for i in range(10)],c,n,1,(w,d,h))
def eye(x,y,z,w):
 for j,(f,c) in enumerate([(1.32,2),(1.1,1),(.88,7),(.54,6),(.38,4)]):
  oval(x,y-w*[0,.17,.45,1.03,1.19][j],z,w*f,w*[.77,.7,.78,.26,.18][j],w*f*.83,c,10)
 for sign in (-1,1):
  tube([(x+w*1.28*cos(l*pi/8),y-w*(.57+.3*sin(l*pi/8)),z+w*.65*sign*sin(l*pi/8)+.17*w*cos(l*pi/8),w*(.08+.21*sin(l*pi/8))) for l in range(9)],2,6,1)
def done(name,p):
 me=b.data.meshes.new(name);me.from_pydata([V(v)-V(p) for v in vs],[],fs);o=b.data.objects.new(name,me);sc.collection.objects.link(o);o.location=p
 for m in mats:me.materials.append(m)
 for f,i in zip(me.polygons,ms):f.material_index=i;f.use_smooth=True
 print(name,len(vs),len(fs));vs.clear();fs.clear();ms.clear()
vs=[];fs=[];ms=[]
tube([(0,0,1.35,.085),(0,0,1.53,.26),(0,0,1.8,.235),(0,0,2.1,.19),(0,0,2.34,.26),(0,0,2.48,.06),(0,0,2.63,.065)],0,24,4,(1,.81,1))
for s in [-1,1]:
 for j in range(5):
  z=2.16+j*.054
  tube([(0,-.18,z-.07,.016),(.15*s,-.165,z,.022),(.22*s,-.081,z+.064,.018),(.12*s,.152,z+.11,.008)],2 if j%2 else 7)
 for j in range(2):
  z=2.29-j*.19
  tube([(.15*s,.04,z,.087),(.38*s,.06,z+.084-j*.15,.081),(.53*s,.02,z+.03-j*.16,.04)],0,12,4)
  for l in range(5):
   x=r(.71,.99)*s;q=z+r(-.33,.09)-j*.25
   tube([(.46*s,.03,z+.05-j*.16,.031),(.59*s,r(-.09,.12),z-j*.14,.019),(.75*s,r(-.1,.16),q+.11,.011),(x,r(-.12,.13),q,.001)],2 if l%2 else 0,7,3)
  x=.5-j*.17;h=2.86-j*.14
  tube([(.14*s,.08,2.34,.068),(.31*s,.05,2.55,.039),(x*s,.04,h,.033)],0,10,3)
  tube([(x*s,.04,h,.041),((x+.01)*s,-.011,h-.19,.025),((x-.06)*s,-.12,h-.39,.001)],3,10,4)
 for j in range(3):eye(s*(.06+.04*j),-.179,2.19+.091*j,.029)
for s in [-1,1]:
 for j in range(16):
  x=r(.143,.237)*s;z=r(1.713,2.09)
  tube([(x,-.125,z,.017),(.248*s,-.149,2.08+r(-.09,.09),.011),(.17*s,-.16,2.248,.007),(.32*s,.01,2.55,.003)],2 if j%4 else 1,5,3)
 for j in range(7):
  x=j*.021*s
  tube([(x,-.208,2.257,.012),(.248*s,-.054,2.34,.018),(.38*s,-.019,2.38,.009),(.52*s,r(-.05,.02),2.32,.003)],2 if j%3 else 7,6,3)
 for j in range(13):
  t=j*.24
  oval(.229*s,-.143,1.938+.184*cos(t),.025,.032,r(.011,.068),2,7)
done('Body',(0,0,2))
for j in range(4):
 w=.24-.014*j
 tube([(w*sin(i*T/36),-.193-.013*j,1.884+w*1.14*cos(i*T/36),.023+.007*cos(i*3)) for i in range(37)],[7,2,1,2][j],9,1)
oval(0,-.193,1.884,.224,.072,.242,4,29)
for j,num in enumerate([41,31,19]):
 w=.208-j*.057
 for i in range(num):
  a=T*i/num;d=r(.038,.095);y=-.246-.033*j
  tube([(w*cos(a),y,1.884+w*sin(a),.014),((w-d*.52)*cos(a+.12),y-.023,1.884+(w-d*.52)*sin(a+.12),.009),((w-d)*cos(a+.26),y+.008,1.884+(w-d)*sin(a+.26),0)],5,6,1)
for j in range(47):
 t=T*j/47
 tube([(.248*cos(t),-.19,1.884+.26*sin(t),.014),(.214*cos(t+.06),-.248,1.884+.226*sin(t+.06),.012),(.192*cos(t+.18),-.269,1.884+.192*sin(t+.18),.003)],1 if j%3 else 2,6,2)
done('Spiral',(0,-.2,1.884))
for s in [-1,1]:
 tube([(s*.044,0,2.55,.047),(s*.109,0,2.66,.081),(s*.121,.025,2.83,.096),(s*.057,.029,2.97,.024)],0,16,4,(1,1.9,1))
eye(.124,-.132,2.842,.052);eye(-.128,-.106,2.659,.044)
eye(.196,0,2.725,.031);eye(-.19,.01,2.81,.029)
oval(0,.022,2.764,.123,.164,.206,2,20)
oval(0,-.097,2.767,.064,.052,.179,4,15)
for s in [-1,1]:
 for i in range(19):
  t=pi*(i+1)/20;x=.056*s*sin(t);z=2.77+.167*cos(t);y=-.115-.028*sin(t)
  tube([(x,y,z,.011),(.29*x,y-.024,z+r(-.018,.016),.0005)],5,6,1)
 tube([(.058*s*sin(i*pi/20),-.11-.034*sin(i*pi/20),2.77+.18*cos(i*pi/20),.012) for i in range(21)],1,7,1)
for s in (-1,1):
 for j in range(14):
  z=2.583+j*.024
  tube([(.044*s,-.142,z,.009),(.094*s,-.149,z+r(-.04,.006),.012),(.18*s,-.079,z+.069,.006),(.138*s,.052,z+.012,.001)],2 if j%4 else 1,5,3)
 for j in range(6):
  x=s*r(.015,.062)
  tube([(x,-.119,2.659,.006),(x*.81,-.128,2.577,.003),(x*.7,-.14,r(2.38,2.54),.0005)],1,5)
from mathutils import Matrix
vs[:]=[Matrix.Rotation(-.335,3,'Y')@(V(v)-V((0,0,2.76)))+V((0,0,2.76)) for v in vs]
done('Head',(0,0,2.56))
for s in [-1,1]:
 z=1.31 if s>0 else .98
 tube([(.153*s,.04,1.95,.088),(.324*s,.01,1.85,.099),(.69*s if s<0 else .55*s,-.054,z+.32,.071),(.506*s,-.09,z+.15,.079),(.54*s,-.14,z,.04)],0,14,4)
 if s>0:
  for j in range(-1,2):
   x=.54+j*.09
   tube([(.54,-.14,z,.042),(x,-.193,z-.09,.027),(x,-.246,z-.174,.021)],0,10,3)
   tube([(x,-.246,z-.174,.021),(x,-.292,z-.226,.014),(x-.034,-.345,z-.25,.001)],3,8,3)
 else:
  for i in range(3):
   x=-.54+.1*cos(i*T/3);y=-.19+.082*sin(i*T/3)
   tube([(-.54,-.14,z,.037),(x,y,.814,.075),(x,y,.73,.1)],2,11,3)
   eye(x,y,.722,.076)
 for k in range(8):
  t=T*k/8
  tube([(.181*s,-.015,1.96,.012),(.33*s,-.059,1.85+.064*sin(t),.021),((.69 if s<0 else .55)*s+.072*cos(t),-.077+.072*sin(t),z+.32,.009),(.506*s+.073*cos(t),-.102+.071*sin(t),z+.15,.013),(.54*s,-.178,z,.001)],2 if k%3 else 7,6,3)
 done('ArmL' if s<0 else 'ArmR',(.16*s,0,1.95))
tube([(0,0,1.61,.213),(0,0,1.31,.198),(.024,.04,1,.143),(.067,0,.712,.042)],0,19,4)
for j in range(9):
 w=.204-.014*j;z=1.478-.078*j;x=j*.007
 tube([(x+w*sin(T*i/23),-w*cos(T*i/23),z-.04*cos(T*i/23)+.042*sin(T*i/23+j),.029) for i in range(24)],7,8,1)
 if j%2==0:eye(x+.086*cos(j*2),-w,z-.045,.026)
for j in range(17):
 x=r(-.33,.36);y=r(-.23,.23)
 tube([(.067,0,.757,.033),(.064+x*.32,y*.42,.576,.023),(x*.82,y,.41,.014),(x+r(-.06,.06),y,r(.008,.31),.001)],2 if j%3 else 0,7,3)
for j in range(18):
 t=T*j/18
 tube([(.22*sin(t),-.2*cos(t),1.559,.014),(.22*sin(t+.36),-.207*cos(t+.36),1.36,.012),(.038+.161*sin(t-.18),-.169*cos(t-.18),1.088,.005),(.071+.081*sin(t),-.086*cos(t),.77,.008),(.125*sin(t),-.13*cos(t),.56,.001)],2 if j%4 else 1,6,3)
done('Tail',(0,0,1.52))
import bpy
from mathutils import noise
for ob in bpy.context.scene.objects:
 for vertex in ob.data.vertices:
  u=vertex.co+ob.location
  vertex.co+=noise.noise_vector(u*8.7)*.005+noise.noise_vector(u*33.4)*.0025+noise.noise_vector(u*2.2)*.019
 ob.data.update()
b.ops.export_scene.fbx(filepath=folder+'/../Assets/Resources/Maw.fbx',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True)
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
def place(o,p):
 o.location=p;o.rotation_euler=(V((0,0,1.5))-V(p)).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add()
cam=sc.camera=b.context.object;place(cam,(1.9,-9,2.5));cam.data.type='ORTHO';cam.data.ortho_scale=3.35
for p,col,pow in [((-3,-4,5),(1,.83,.67),530),((1,2,4),(.39,.76,1),785),((3,-2,1),(.67,.72,.93),154)]:
 b.ops.object.light_add(type='AREA');o=b.context.object;place(o,p);o.data.energy=pow;o.data.color=col;o.data.shape='DISK';o.data.size=3
sc.world=b.data.worlds.new('Midnight');sc.world.color=(.016,.022,.032)
sc.world.use_nodes=True;sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.009,.016,.024,1);sc.render.engine='CYCLES';sc.cycles.samples=5;sc.render.resolution_x=768;sc.render.resolution_y=1024;sc.render.filepath=folder+'/Maw.png'
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=folder+'/Maw.blend')
b.ops.render.render(write_still=True)

