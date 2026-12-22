import bpy as b,bmesh,random,os
from mathutils import Vector as V, Matrix
from math import *
D=os.path.dirname(__file__)
def vec(x,y,z):return V((x,-y,z))
vs=[];fs=[];ids=[]
def face(i,*f):fs.append(f);ids.append(i)
def shape(i,rows):
 n=len(rows[0]);k=len(vs)
 for j,row in enumerate(rows):
  vs.extend(row)
  if j==0:face(i,*range(k,k+n))
  else:
   for u in range(n):
    v=(u+1)%n;face(i,k+u-n,k+v-n,k+v,k+u)
  k+=n
 face(i,*reversed(range(k-n,k)))
def plate(i,p,size,angle=0,r=.01,axis='X'):
 a,c,h=[q/2 for q in size];r=min(r,a*.69,c*.69)
 M=Matrix.Rotation(angle,3,axis)
 shape(i,[[vec(*p)+M@vec(x,y,z) for x,y in [(-a+r,-c),(a-r,-c),(a,-c+r),(a,c-r),(a-r,c),(-a+r,c),(-a,c-r),(-a,-c+r)]] for z in (-h,h)])
def tube(i,a,z,r,n=16,end=None):
 A=vec(*a);B=vec(*z)
 d=(B-A).normalized();x=d.orthogonal().normalized();y=d.cross(x)
 shape(i,[[p+w*(cos(k*tau/n)*x+sin(k*tau/n)*y) for k in range(n)] for p,w in ((A,r),(B,end or r))])
def pipe(i,pts,r):
 for a,z in zip(pts,pts[1:]):tube(i,a,z,r,10)
def barrel(i,start,end,r,x=0,z=.59,n=32,r2=None):tube(i,(x,start,z),(x,end,z),r,n,r2)
def disc(i,z,h,r):tube(i,(0,0,z),(0,0,z+h),r,48)
def make(name,o,parent=None):
 m=b.data.meshes.new(name);m.from_pydata([v-o for v in vs],[],fs)
 slots=sorted(set(ids))
 for j in slots:m.materials.append(mats[j])
 for p,i in zip(m.polygons,ids):p.material_index=slots.index(i)
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]);bm.to_mesh(m);bm.free()
 ob=b.data.objects.new(name,m);b.context.collection.objects.link(ob);ob.parent=parent;ob.location=o if not parent else (0,0,0)
 vs.clear();fs.clear();ids.clear()
 return ob
for fire in [False,True]:
 b.ops.wm.read_factory_settings(use_empty=True)
 random.seed(481)
 title='RoofFlame' if fire else 'RoofGun'
 mats=[]
 for name,c,metal in [('Cast',(.054,.061,.065),.62),('Black',(.009,.011,.013),.17),('Worn',(.39,.366,.302),.77),('Primer',(.384,.071,.032) if fire else (.168,.207,.151),.36),('Soot',(.107,.098,.089),.87),('Warning',(.77,.427,.068),.45),('Ochre',(.287,.13,.07),.54),('Optic',(.075,.43,.545),.21)]:
  m=b.data.materials.new(name);m.diffuse_color=(*c,1);m.use_nodes=True;m.metallic=metal;m.roughness=.42
  bs=m.node_tree.nodes['Principled BSDF'];bs.inputs['Base Color'].default_value=(*c,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=.42
  if name=='Optic':bs.inputs['Emission Color'].default_value=(*c,1);bs.inputs['Emission Strength'].default_value=1.8
  tex=m.node_tree.nodes.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=93
  bump=m.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.21;bump.inputs['Distance'].default_value=.006
  m.node_tree.links.new(tex.outputs[0],bump.inputs['Height']);m.node_tree.links.new(bump.outputs[0],bs.inputs['Normal'])
  mats.append(m)
 plate(1,(0,0,.019),(.879,.82,.056),r=.086)
 for i,z,h,r in [(0,.036,.045,.427),(2,.08,.015,.414),(1,.095,.083,.367),(3,.171,.054,.413),(4,.223,.038,.36)]:disc(i,z,h,r)
 for j in range(32):
  a=tau*j/32
  plate(4 if j%4 else 6,(.362*cos(a),.362*sin(a),.13),(.037,.034,.059),-a,.002,'Z')
  x=.392*cos(a);y=.392*sin(a)
  if j%2==0:tube(2,(x,y,.219),(x,y,.238),.014,6)
 for s in (-1,1):
  plate(0,(s*.293,0,.385),(.108,.36,.34),r=.031)
  plate(3,(s*.315,.018,.492),(.119,.276,.332),.19,.035)
  for k in range(4):
   x=s*(.358+.012*k);tube([0,2,4,5][k],(x-.04*s,0,.59),(x,0,.59),[.139,.117,.095,.034][k],24 if k<3 else 6)
  for j in range(7):
   a=j*tau/7;y=.076*cos(a);z=.59+.076*sin(a)
   tube(2,(s*.377,y,z),(s*.393,y,z),.009,6)
  pipe(1,[(s*.184,-.25,.254),(s*.287,-.321,.313),(s*.328,-.31,.434),(s*.336,-.121,.564)],.023)
  plate(3,(s*.355,.208,.532),(.274,.056,.46),-.32,.012)
  plate(0,(s*.355,.141,.75),(.284,.071,.033),-.32)
  for j in range(3):
   plate(5,(s*(.306+j*.049),.172,.707),(.03,.008,.057),-.32,.002)
  for j in range(46):
   z=random.uniform(.327,.731)
   plate(random.choice([0,2,6]),(s*random.uniform(.226,.481),.239-(z-.532)*.33,z),(random.uniform(.004,.017),.003,.003),-.32,.001)
 make('Base',V((0,0,0)))
 plate(0,(0,-.121,.59),(.47,.633,.309),r=.062)
 plate(3,(0,-.333,.59),(.489,.23,.333),r=.038)
 plate(4,(0,-.432,.59),(.457,.085,.292),r=.027)
 for j in range(8):plate(1,(0,-.478,.5+.026*j),(.317,.02,.014))
 plate(0,(0,-.127,.777),(.291,.34,.076))
 plate(3,(0,-.089,.851),(.214,.252,.129),r=.026)
 for x,r in [(-.043,.042),(.049,.026)]:
  barrel(1,.03,.066,r,x,.845,24)
  barrel(7,.066,.069,r*.72,x,.845,24)
 for k in range(6):plate(4,(0,-.176+k*.03,.924),(.176,.019,.019))
 for s in [-1,1]:
  tube(4,(0,0,.59),(s*.31,0,.59),.095)
  pipe(2,[(s*.179,-.42,.695),(s*.179,-.366,.807),(s*.179,.069,.807),(s*.179,.104,.688)],.013)
  if fire:
   x=s*.154
   barrel(3,-.58,-.199,.109,x,.504)
   barrel(0,-.618,-.58,.076,x,.504,24,.107)
   for y in [-.532,-.402,-.274]:barrel(2,y,y+.017,.115,x,.504)
   pipe(1,[(x,-.61,.504),(x,-.71,.478),(s*.29,-.681,.481),(s*.267,-.427,.61)],.02)
  else:
   plate(3,(s*.274,-.324,.553),(.194,.295,.323),r=.023)
   plate(0,(s*.274,-.324,.697),(.21,.302,.053))
   for j in range(5):plate(4,(s*.37,-.418+j*.046,.538),(.014,.023,.181))
 barrel(0,.12,.231,.179)
 barrel(2,.215,.232,.187)
 pivot=V((0,0,.59))
 body=make('Body',pivot)
 if fire:
  barrel(4,.23,.891,.076)
  for k in range(6):
   a=tau*k/6;x=.082*cos(a);z=.59+.082*sin(a)
   barrel(6,.244,.764,.022,x,z,12)
  for k in range(9):barrel(0,.275+k*.036,.294+k*.036,.117)
  for y in [.228,.611,.734]:barrel(2,y,y+.023,.134)
  barrel(3,.757,.9,.137,0,.59,28,.155)
  barrel(1,.9,.951,.151)
  barrel(6,.951,.96,.155)
  barrel(1,.96,.964,.131)
  barrel(5,.964,.966,.068)
  barrel(1,.966,.968,.059)
  for j in range(12):
   a=tau*j/12
   barrel(4,.72,.919,.012,.147*cos(a),.59+.147*sin(a),8)
  dist=.97
 else:
  barrel(0,.23,1.02,.034)
  for k in range(6):
   a=tau*k/6;x=.09*cos(a);z=.59+.09*sin(a)
   barrel(4,.23,1.102,.031,x,z,20)
   barrel(2,1.048,1.106,.035,x,z,20)
   barrel(1,1.106,1.108,.024,x,z,20)
  for y in [.26,.497,.945]:
   barrel(0,y,y+.068,.134)
   barrel(2,y+.009,y+.017,.136)
   for k in range(12):
    a=tau*k/12
    barrel(2,y+.068,y+.074,.008,.061*cos(a),.59+.061*sin(a),6)
  dist=1.11
 make('Rotor',pivot,body)
 m=b.data.objects.new('Muzzle',None);b.context.collection.objects.link(m);m.parent=body;m.location=(0,-dist,0);m.empty_display_size=.055
 b.context.view_layer.update()
 b.ops.export_scene.fbx(filepath=D+'/../Assets/Resources/'+title+'.fbx',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,bake_anim=False)
 scene=b.context.scene;scene.world=b.data.worlds.new('Hangar');scene.world.color=(.03,.04,.055)
 def aim(o):o.rotation_euler=(V((0,-.172,.42))-o.location).to_track_quat('-Z','Y').to_euler()
 b.ops.object.camera_add(location=(3.1,-3.58,2.11))
 cam=scene.camera=b.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=2.19;aim(cam)
 for loc,c,w in [((-3,-4,5),(1,.83,.66),580),((1,3,3),(.47,.78,1),780),((4,-2,2),(.85,.8,.7),330)]:
  b.ops.object.light_add(type='AREA',location=loc);o=b.context.object;aim(o);o.data.energy=w;o.data.color=c;o.data.shape='DISK';o.data.size=3
 scene.render.engine='CYCLES';scene.cycles.samples=5;scene.cycles.use_denoising=True
 scene.render.resolution_x=800;scene.render.resolution_y=576;scene.render.resolution_percentage=100
 scene.render.filepath=D+'/'+title+'.png';b.context.preferences.filepaths.save_version=0
 b.ops.wm.save_as_mainfile(filepath=D+'/'+title+'.blend')
 b.ops.render.render(write_still=True)
