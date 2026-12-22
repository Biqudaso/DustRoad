import bpy,math,random,os
from math import *
from mathutils import Vector as V
random.seed(73)
r=random.uniform
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
D=os.path.dirname(os.path.abspath(__file__))
mats=[]
for name,rgb,metal,rough in [
('Sickle_Pallid',(.272,.233,.201),.03,.46),('Sickle_Bone',(.391,.293,.205),.1,.38),('Sickle_Sinew',(.165,.029,.023),.05,.34),('Sickle_Tar',(.014,.009,.014),.21,.32),('Sickle_Rust',(.13,.078,.05),.68,.48),('Sickle_Edge',(.247,.189,.156),.78,.29),('Sickle_Eyes',(1,.48,.16),.1,.22),('Sickle_Bruise',(.064,.021,.024),.18,.43)]:
 m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF')
 for k,v in [('Base Color',(*rgb,1)),('Metallic',metal),('Roughness',rough)]:bs.inputs[k].default_value=v
 if len(mats)==6:bs.inputs['Emission Color'].default_value=(1,.24,.06,1);bs.inputs['Emission Strength'].default_value=.64
 mats.append(m)
verts=[];fs=[];ids=[]
def world(p):return V(((p[0]-350)*.0033,p[1]*.0033,(1135-p[2])*.0033))
def finish(n,p):
 mesh=bpy.data.meshes.new(n)
 mesh.from_pydata([world(v)-world(p) for v in verts],[],fs)
 obj=bpy.data.objects.new(n,mesh);bpy.context.collection.objects.link(obj);obj.location=world(p)
 used=sorted(set(ids))
 for i in used:mesh.materials.append(mats[i])
 for f,i in zip(mesh.polygons,ids):f.material_index=used.index(i);f.use_smooth=True
 mesh.update()
 verts.clear();fs.clear();ids.clear()
def tube(m,pts,n=7,flat=1,sub=1):
 ps=list(map(V,pts))
 if sub>1:
  q=[]
  for i in range(len(ps)-1):
   a,b,c,d=ps[max(0,i-1)],ps[i],ps[i+1],ps[min(i+2,len(ps)-1)]
   for j in range(sub):
    t=j/sub;q.append(b+(c-a)*(.5*t)+(2*a-5*b+4*c-d)*(.5*t*t)+(3*(b-c)+d-a)*(.5*t**3))
  ps=q+[ps[-1]]
 start=len(verts);up=V((0,1,0))
 def face(f):fs.append(tuple(f));ids.append(m)
 for i,v in enumerate(ps):
  h=(ps[min(len(ps)-1,i+1)]-ps[max(i-1,0)]).xyz.normalized()
  side=h.cross(up).normalized()
  if side.length<.01:side=V((1,0,0))
  up=side.cross(h).normalized()
  for j in range(n):
   t=tau*j/n
   verts.append(v.xyz+max(.16,v.w)*(up*(flat*cos(t))+side*sin(t)))
   if i:
    a=start+n*i+j;b=start+n*i+(j+1)%n
    face((a-n,b-n,b,a))
 face(reversed(range(start,start+n)));face(range(len(verts)-n,len(verts)))
def egg(m,x,y,z,a,b,c,n=9):
 tube(m,[(x,y,z-c*cos(i*pi/7),a*sin(i*pi/7)) for i in range(8)],n,b/a)
def spike(m,a,b,w):tube(m,[(*a,w),(*b,.2)],5)
# chest
tube(7,[(347,0,391,22),(346,0,421,46),(353,0,448,74),(360,1,477,60),(367,0,511,44),(370,4,591,35),(375,5,635,47),(378,0,675,19)],14,.72,2)
for s in [-1,1]:
 def p(x,z,w,y=-33):return (363+s*x,y,z,w)
 tube(0,[p(-6,477,9,-42),p(64,430,24,-18),p(52,475,16),p(35,547,7),p(42,612,11,-23),p(92,697,0)],9,.86,2)
 tube(1,[p(2,463,5,-60),p(27,469,10,-55),p(57,440,7,-40),p(76,394,0)],7,.8,2)
 for i in range(8):
  z=481+i*15;w=54-i*2
  tube(1 if i%3 else 0,[p(3,z+18,3,-48+i*2),p(25,z+10,5,-44+i*2),p(w,z-12,5,-17),p(w-4,z,4,18),p(0,z+12,4,38)],6,1,2)
  if i%2==0:tube(4,[p(w,z,6,8),p(w+15,z+12,4,13),p(w+20,z+43,0,11)])
 for j in range(5):tube(random.choice([0,2,4]),[p(3+j*5,510,2,-45),p(7+j*6,585,3,-38),p(9+j*7,629,5,-42),p(5+j*12,694+r(-30,28),0,-44)],6)
 for z in (446,616):
  spike(1,p(31,z,0)[:3],p(117,z+(53 if z>500 else -31),0)[:3],10)
tube(0,[(348,-43,435,10),(365,-58,455,14),(371,-54,496,6),(367,-42,590,4),(380,-46,642,1)],8)
# serrated saw behind
tube(4,[(389,28,452,18),(460,42,415,10),(535,48,354,15),(614,52,221,16),(621,52,210,4)],10,.56)
for s in [-1,1]:
 for i in range(15):
  x=543+i*5.2+s*11;z=340-i*8.5+s*7
  spike(5,(x,52,z),(x+14*s,52,z+9*s-6),6)
tube(5,[(543,38,345,9),(616,41,220,10),(620,41,210,0)],6,.45)
for m,w,y in [(3,18,35),(5,12,31),(3,6,27)]:egg(m,537,y,351,w,6,w)
for j in range(3):
 tube(5,[(425,40,435,5),(476,40,374,5),(488+10*j,32,303,6),(499+17*j,36,256,4),(523+j*20,34,221+j*9,.2)],8,.56,3)
for s in [-1,1]:
 x=357+191*s
 tube(4,[(367,36,476,8),(x-34*s,33,451,7),(x,28,435,15),(x+11*s,28,399,0)],7)
 tube(5,[(x,28,398,0),(x+24*s,28,441,21),(x+15*s,28,481,9),(x-11*s,28,514,0)],8,.26,3)
 for j in range(5):tube(3,[(360,49,457,5),(x-68*s,45,431+j*13,4),(x-32*s,32,451+j*3,2),(x+18*s,27,466+j*9,0)],5,1,2)
for s in (-1,1):
 for j in range(14):
  x=r(23,68)
  tube(2 if j%3 else 7,[(355+s*13,-26,402,3),(354+s*x,-48,446,4),(369+s*x*.77,-37,498,3),(368+s*x*.87,-37,552,1),(374+s*x*.73,-28,630,2)],5,1,3)
 for j in range(8):
  z=448+j*15
  tube(2 if j%2 else 0,[(356+s*23,29,z,5),(356+s*61,18,z+14,3),(373+s*74,25,z+47,1),(378+s*94,29,z+r(43,99),.2)],5,1,2)
finish('Body',(362,0,606))
# head
for i in range(12):
 t=tau*i/12
 tube([0,2,7][i%3],[(345+22*sin(t),18*cos(t),270,4),(340+16*sin(t+.4),17*cos(t+.4),323,5),(334+22*sin(t+1),22*cos(t+1),371,7),(354+19*sin(t+1.7),18*cos(t+1.7),427,6)],6,1,2)
for i in range(6):spike(4,(337,0,311+i*18),(388 if i%2==0 else 292,3,302+i*16),8)
tube(0,[(338,0,138,6),(338,0,149,39),(339,0,176,56),(340,0,215,57),(341,-2,240,48),(344,-15,277,34),(344,-23,290,15),(344,-24,292,1)],20,.91,3)
for s in (-1,1):
 x=341+25*s
 egg(7,x,-47,215,18,7,10);egg(3,x,-52,215,15,5,7);egg(6,x,-56,214,4,3,3);egg(3,x,-59,214,1.4,1,4)
 tube(0,[(342+s*5,-52,214,2),(x,-56,205,6),(x+18*s,-41,206,1)],7,1,2)
 tube(0,[(x+16*s,-39,220,2),(x+10*s,-45,235,7),(x,-45,253,1)],7)
 for j in range(3):tube(7,[(x+j*4*s,-52,218,2),(x+(j*3-5)*s,-49,234,1.7),(x+3*s,-45,242+j*15,0)],5)
 egg(0,341+57*s,0,221,6,8,13)
egg(0,341,-52,230,7,10,14)
egg(3,343,-49,260,35,11,22,18)
for i in range(-6,7):
 x=343+i*4.8;z=257-i*i*.24
 spike(1,(x,-61,z-10),(x+r(-1,2),-62,z+r(-1,9)),2.6)
 spike(0,(x,-59,z+20),(x+r(-2,2),-62,z+r(4,15)),2.5)
 if i%3==0:spike(2,(x,-53,z+9),(x-1,-53,z+r(19,45)),2.6)
tube(0,[(273,5,292,28),(284,0,334,43),(324,0,374,25),(339,0,395,13)],12)
for x,y,z,w in [(338,0,193,58),(267,-9,306,48)]:
 egg(3,x,y+7,z-8,w+2,w*.91,50,14)
 for j in range(46):
  t=tau*j/46;u=cos(t);v=sin(t)
  length=(r(6,34) if v<-.54 else r(47,103)) if x==338 else r(18,109)
  tube(3 if j%5 else 4,[(x-14,y,z-49,5),(x+w*u*.69-8,y+w*v*.71,z-41,7),(x+w*u,y+w*v,z-10,5),(x+w*u+5,y+w*v*1.05,z+length*.45,3),(x+w*u+r(-4,16),y+w*v,z+length,.1)],5,1,2)
for s in [-1,1]:
 x=341+25*s
 tube(7,[(x-19*s,-52,215,1),(x,-56,224,5),(x+14*s,-49,218,3),(x+19*s,-36,209,1)],7,1,3)
 for i in range(9):
  tube(2 if i%4 else 0,[(x+17*s,-32,216+i*2,3),(x+13*s,-42,232+i*2,2),(x+r(-8,9),-51,259+i*2,2),(343+s*8,-47,288,1)],5,1,3)
 for i in range(8):
  tube(7,[(x,-54,204,2),(x-8*s,-52,186,1),(x+17*s,-41,159+i,0)],5)
 for i in range(8):
  x=343+i*4*s
  tube(7 if i%3 else 2,[(x,-59,272-i*.43,3),(x+s*5,-56,281-i*.41,1.5),(x-s*4,-53,r(290,337),.2)],5)
for i in range(7):
 egg(7,274,-52,315+i*3,19-i,4,8)
for i in range(10):
 x=260+3*i
 spike(1,(x,-59,317),(x,-61,326+r(-3,8)),1.7)
egg(7,269,-55,299,14,4,6)
egg(6,269,-59,299,3,2,2)
for i in range(9):
 z=294+i*13
 tube(1,[(321,-5,z,5),(342,-21,z+7,4),(361,-4,z,4),(343,16,z+4,3)],6,1,2)
finish('Head',(346,0,413))
for s in [-1,1]:
 def p(x,z,w,y=0):return (358+s*x,y,z,w)
 tube(4,[p(63,462,19),p(136,530,20,12),p(192,552,24,36),p(263,628,9,5)],10,.78,2)
 for i in range(6):
  x=120+21*i;z=513+i*15
  spike(4,p(x,z,0,18)[:3],p(x+41,z-23,0,23)[:3],11)
  tube([0,2,3][i%3],[p(x-31,z-28,4,-5),p(x,z+6,7,-10),p(x+53,z+36,0,2)],6)
 for x0,z0,f,y in [(256,618,1,0),(106,670,-.36,-93)]:
  end=z0+249+(s*20 if f>0 else 83)
  def b(t,w,dx=0):return p(x0+f*(129*t-43*t**3)+dx,z0+(end-z0)*t,w,y-t*61)
  tube(4,[b(0,9),b(.23,19),b(.6,14),b(.84,11),b(1,0)],9,.45,3)
  tube(5,[b(0,1,-5),b(.28,9,-11),b(.71,6,-10),b(1,0)],7,.36,3)
  for j in range(11):
   t=.12+j*.07
   spike(5,b(t,0,9)[:3],b(t-.073,0,28-10*t)[:3],8)
 tube(0,[p(60,438,19),p(89,481,23,-26),p(102,548,12,-59),p(100,582,21,-77),p(106,625,12,-91),p(106,679,11,-94)],11,.95,2)
 for j in range(8):
  t=tau*j/8
  tube([2,7,4,0][j%4],[p(63,431,5),p(96+19*sin(t),493,5,-31+21*cos(t)),p(102+14*cos(t),559,3,-70+14*sin(t)),p(105+16*sin(t),623,6,-92+11*cos(t)),p(106,711,0,-94)],6,1,2)
 for z in (459,538,653):
  spike(1,p(94,z,0,-49)[:3],p(161,z-27,0,-59)[:3],12)
 for i in range(8):
  x=115+i*17
  z=522+i*14
  tube(7 if i%2 else 2,[p(x-39,z-23,6,-11),p(x,z,5,-14),p(x+14,z+33,3,-18),p(x+9,z+r(32,92),.1,-24)],6,1,3)
 if s>0:
  for i in range(12):
   a=tau*i/12
   tube(4,[p(105,657,3,-94),p(112+23*cos(a),695,2,-97+26*sin(a)),p(94+14*cos(a+.9),747,2,-101+17*sin(a)),p(67+33*cos(a),804+r(-21,42),0,-121)],5,1,3)
 finish('ArmL' if s>0 else 'ArmR',p(66,448,0)[:3])
for i in range(52):
 t=tau*i/52;d=65+random.random()*54
 h=1132 if i==0 else r(771,1086)-abs(sin(t))*72
 tube([3,7,3,2,4][i%5],[(369+24*sin(t),29*cos(t),607,5),(373+46*sin(t),35*cos(t),680,r(4,10)),(382+d*.54*sin(t+.38),45*cos(t),739,r(3,8)),(383+d*.87*sin(t),54*cos(t),(h+739)*.5,4),(378+1.35*d*sin(t)+r(-26,27),62*cos(t),h,.1)],6,1,3)
finish('Tail',(370,0,633))
print('triangles',sum(len(o.data.loop_triangles) for o in bpy.context.scene.objects))
import bpy
from mathutils import noise
for ob in bpy.context.scene.objects:
 for vertex in ob.data.vertices:
  u=vertex.co+ob.location
  vertex.co+=noise.noise_vector(u*8.7)*.005+noise.noise_vector(u*33.4)*.0025+noise.noise_vector(u*2.2)*.019
 ob.data.update()
bpy.ops.export_scene.fbx(filepath=os.path.join(D,'../Assets/Resources/Sickle.fbx'),axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False)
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
scene.world=bpy.data.worlds.new('Fog');scene.world.color=(.015,.021,.032);scene.world.use_nodes=True;scene.world.node_tree.nodes["Background"].inputs[0].default_value=(.014,.021,.03,1)
def point(o):o.rotation_euler=(V((.01,0,1.66))-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(1.8,-11,1.88));scene.camera=bpy.context.object;point(scene.camera);scene.camera.data.type='ORTHO';scene.camera.data.ortho_scale=3.64
for loc,power,color,size in [((-3,-4,5),570,(1,.82,.66),3),((2,1,4),790,(.44,.75,1),2),((-2,1,1),310,(1,.23,.1),2),((3,-3,2),180,(.71,.8,1),3)]:
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;point(o);o.data.energy=power;o.data.color=color;o.data.size=size
scene.render.engine='CYCLES';scene.cycles.samples=5;scene.cycles.max_bounces=2;scene.render.resolution_x=820;scene.render.resolution_y=1072
scene.render.filepath=os.path.join(D,'Sickle.png')
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(D,'Sickle.blend'))
bpy.ops.render.render(write_still=True)
