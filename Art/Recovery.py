# Removable welded recovery cradle. Author in truck coordinates, +Y forward.
import bpy as b, math, os
from mathutils import Vector as V
from math import sin,cos,pi
b.ops.wm.read_factory_settings(use_empty=True)
d=os.path.dirname(__file__)
mats=[]
for name,col in [('Oxide',(.16,.18,.19)),('Zinc',(.51,.52,.46)),('Signal',(.92,.32,.055)),('Hose',(.045,.05,.055))]:
 m=b.data.materials.new(name);m.diffuse_color=(*col,1);mats.append(m)
def finish(o,i):
 o.data.materials.append(mats[i])
def box(pt,size,i,angle=0):
 b.ops.mesh.primitive_cube_add(size=1,location=pt)
 o=b.context.object;o.dimensions=size
 b.ops.object.transform_apply(location=False,rotation=False,scale=True)
 mod=o.modifiers.new("Rolled edges","BEVEL");mod.width=.009;mod.segments=3
 b.ops.object.modifier_apply(modifier=mod.name)
 o.rotation_euler[1]=angle
 finish(o,i)
def rod(a,z,r,i,n=12):
 delta=V(z)-V(a)
 b.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=delta.length,location=(V(z)+V(a))*.5)
 o=b.context.object;o.rotation_euler=delta.to_track_quat('Z','Y').to_euler()
 finish(o,i)
def hose(pts,r,i):
 c=b.data.curves.new("Tube",'CURVE');c.dimensions='3D';c.bevel_depth=r;c.bevel_resolution=2;c.resolution_u=1 if len(pts)>100 else 6
 sp=c.splines.new('BEZIER');sp.bezier_points.add(len(pts)-1)
 for a,p in zip(sp.bezier_points,pts):
  a.co=p;a.handle_left_type=a.handle_right_type='AUTO'
 o=b.data.objects.new('Tube',c);b.context.collection.objects.link(o);finish(o,i)
 b.ops.object.select_all(action='DESELECT');o.select_set(True);b.context.view_layer.objects.active=o;b.ops.object.convert(target='MESH')
box((0,3.946,.678),(1.54,.36,.089),0)
box((0,4.036,.62),(1.33,.05,.08),1)
rod((-.42,3.994,.864),(.42,3.994,.864),.111,3,36)
hose([(-.296+k*.00052,3.994+.11*cos(k*pi/10),.864+.11*sin(k*pi/10)) for k in range(1140)],.0055,1)
for s in [-1,1]:
 box((s*.411,3.98,.858),(.14,.278,.31),0)
 box((s*.412,4.125,.874),(.103,.026,.157),2)
 rod((s*.316,3.994,.86),(s*.353,3.994,.86),.139,2,36)
 for j in [-1,1]:
  rod((s*.405,4.125,.87+j*.054),(s*.405,4.15,.87+j*.054),.016,1,6)
  if s==1:rod((-.291,4.134,.855+j*.057),(.291,4.134,.855+j*.057),.029,1,24)
 rod((s*.308,4.143,.771),(s*.308,4.143,.939),.028,0,16)
 hose([(s*.531,3.84,.77),(s*.531,4.067,.91),(s*.63,4.052,1.067),(s*1.21,4.005,1.065),(s*1.313,3.84,1.015),(s*1.309,3.58,.969)],.044,0)
 hose([(s*.738,3.973,.876),(s*.74,4.018,1.16),(s*.71,4.002,1.78),(s*.57,3.997,1.85),(0,3.997,1.85)],.036,1)
 for i in range(7):
  box((s*(.675+i*.077),3.927,.862),(.038,.012,.153),2,s*.56)
 for x in [.51,.84,1.18]:
  rod((s*x,3.92,.769),(s*x,3.948,.769),.023,1,6)
 for j in range(3):rod((s*1.228,3.909,1.26+j*.19),(s*.759,3.99,1.26+j*.19),.008,0)
hose([(0,4.08,.872),(0,4.18,.851),(.023,4.189,.737),(.18,4.146,.678),(.353,4.11,.703)],.014,3)
hose([(.341,4.092,.712),(.432,4.146,.65),(.517,4.097,.668),(.519,4.073,.736),(.45,4.084,.752)],.02,2)
b.ops.object.select_all(action='SELECT')
b.ops.object.join()
o=b.context.object;o.name='Recovery'
b.ops.object.transform_apply(location=True,rotation=True,scale=True)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=d+'/Recovery.blend')
b.ops.export_scene.fbx(filepath=d+'/../Assets/Resources/Recovery.fbx',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True)

