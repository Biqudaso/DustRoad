"""Wayfarer rescue service sidearm, exterior game prop."""
import bpy as b, os, math
from mathutils import Vector as V
D=os.path.dirname(__file__)
b.ops.wm.read_factory_settings(use_empty=True)
m={}
for name,col,metal,rough in [('Graphite',(.053,.062,.071),.81,.44),('Ochre',(.42,.17,.048),.37,.46),('Bead',(.57,.91,.62),.16,.32),('Steel',(.27,.29,.285),.86,.34),('Rubber',(.017,.021,.021),.03,.72),('Alloy',(.16,.14,.105),.73,.4),('Nickel',(.46,.44,.36),.93,.34)]:
 mat=m[name]=b.data.materials.new(name)
 mat.diffuse_color=(*col,1);mat.metallic=metal;mat.roughness=rough;mat.use_nodes=True
 bs=mat.node_tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=(*col,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
group=[]
def put(obj,c,r):
 group.append(obj);obj.data.materials.append(m[c])
 if r:
  mod=obj.modifiers.new('Rim','BEVEL');mod.width=r*.001;mod.segments=3
  b.ops.object.modifier_apply(modifier=mod.name)
def P(x,y,z):return (x*.001,-z*.001,y*.001)
def cube(x,y,z,w,h,d,c='Graphite',r=.7,angle=0):
 b.ops.mesh.primitive_cube_add(size=1,location=P(x,y,z));o=b.context.object
 o.dimensions=(.001*w,.001*d,.001*h)
 b.ops.object.transform_apply(location=False,rotation=False,scale=True);o.rotation_euler.x=math.radians(angle)
 put(o,c,r)
def disk(x,y,z,w,d,c='Steel',axis='x',n=24):
 b.ops.mesh.primitive_cylinder_add(vertices=n,radius=w*.001,depth=d*.001,location=P(x,y,z))
 o=b.context.object;o.rotation_euler={'x':(0,math.pi/2,0),'z':(math.pi/2,0,0),'y':(0,0,0)}[axis];put(o,c,.23)
def batch(name):
 b.ops.object.select_all(action='DESELECT')
 for o in group:o.select_set(True)
 b.context.view_layer.objects.active=group[0];b.ops.object.join()
 o=group[0];o.name=name
 b.ops.object.transform_apply(location=True,rotation=True,scale=True)
 group.clear()
# Lower silhouette
cube(0,1,1,39,122,58,'Graphite',6,13)
cube(0,-56,-12,46,11,66,'Rubber',2,-10)
cube(0,52,62,39,27,195,'Alloy',4)
cube(0,43,113,35,18,79,'Graphite',3)
cube(0,17,49,16,6,65,'Graphite',2)
cube(0,31,78,15,34,7,'Graphite',2,-15)
cube(0,34,52,10,21,6,'Steel',1.7,22)
cube(0,24,52,10,11,6,'Steel',1.7,-20)
for j in range(6):cube(0,33,90+11*j,36,5,6,'Rubber',1)
for s in [-1,1]:
 cube(s*18,-4,-1,8,90,49,'Rubber',3.4,13)
 for j in range(15):cube(s*22,-39+5*j,-9+j*1.15,1.6,1.7,37,'Alloy' if j in(0,14) else 'Graphite',.4,-22)
 for y,z in [(32,8),(-40,-9),(52,32),(52,97)]:
  disk(21*s,y,z,4,4,'Steel');disk(23*s,y,z,2,1,'Rubber','x',6)
 cube(22*s,56,6,7,8,34,'Graphite',1.5)
 for j in range(6):cube(25*s,56,-5+4*j,1.4,7,1.5,'Steel',.4)
disk(0,78,150,14,42,'Graphite','z',40)
disk(0,78,171,11,3,'Nickel','z',40)
disk(0,78,172,8,2,'Rubber','z',40)
batch('Chassis')
# Satin phosphated upper, worn lands and safety paint
cube(0,78,60,43,33,211,'Graphite',5)
cube(0,92,57,31,9,200,'Alloy',2)
cube(0,81,70,34,29,47,'Steel',3)
cube(0,96,68,26,2,41,'Graphite',.93)
for s in [-1,1]:
 cube(s*21,83,69,2,19,43,'Steel',.51)
 for i in range(8):
  cube(s*21.6,78,-36+6*i,2.5,24,3.35,'Rubber',.58,19)
  cube(s*22.1,78,-34+6*i,1.6,24,1,'Alloy',.31,19)
 for i in range(5):cube(s*21,79,120+i*8,3,18,4,'Rubber',.7,22)
 cube(20*s,88,21,4,3.6,34,'Ochre')
 cube(20*s,88,99,4,3.6,12,'Ochre')
 cube(11*s,99,-30,11,14,15,'Graphite',1.9)
 disk(11*s,101,-38,2.4,2,'Bead','z')
 cube(15*s,92,-5,1.6,1,50,'Steel',.35)
cube(0,81,-45,25,21,4,'Rubber',1.5)
for j in range(5):cube(0,73+j*4,-47,20,1.2,2,'Alloy',.3)
cube(0,99,142,6,12,14,'Graphite',1)
cube(0,102,141,3.2,8,14,'Ochre',.58)
disk(0,102,134,1.8,1,'Bead','z')
batch('Slide')
b.ops.export_scene.fbx(filepath=D+'/../Assets/Resources/Wayfarer.fbx',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True)
sc=b.context.scene;sc.world=b.data.worlds.new('Dust');sc.world.color=(.027,.029,.03)
def aim(o):o.rotation_euler=(V((0,-.06,.021))-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(-.37,.17,.17));cam=sc.camera=b.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=.31;aim(cam)
for loc,color,w in [((-.4,.12,.47),(1,.86,.66),9),((.23,.14,.51),(.52,.7,1),14),((-.1,-.28,-.016),(.91,.66,.44),2)]:
 b.ops.object.light_add(type='AREA',location=loc);o=b.context.object;aim(o);o.data.energy=w;o.data.color=color;o.data.shape='DISK';o.data.size=.31
sc.render.engine='CYCLES';sc.cycles.samples=6;sc.render.resolution_x=820;sc.render.resolution_y=592;sc.render.filepath=D+'/Wayfarer.png'
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=D+'/Wayfarer.blend')
b.ops.render.render(write_still=True)
