"""Outpost hardware, field equipment and overgrowth. Coordinates in metres."""
import bpy as b, math, random, os
from mathutils import Vector as V
from math import sin,cos,pi
b.ops.wm.read_factory_settings(use_empty=True)
D=os.path.dirname(__file__)
random.seed(421)
R=random.uniform
palette={}
for k,col in dict(Iron='414445', Zinc='909285',Rust='854b32',Enamel='34534e',Ochre='ca8136',Boot='241f19', Web='615941',Dye='494e38',Tag='d3bf94',Leaf='46562d',Bud='808540',Glass='223b3b').items():
 m=b.data.materials.new('Patrol'+k)
 m.diffuse_color=tuple((int(col[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
 m.metallic=.71 if k in ('Iron','Zinc') else .13
 m.roughness=.34 if k in ('Zinc','Glass') else .69
 m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF')
 bs.inputs['Base Color'].default_value=m.diffuse_color
 bs.inputs['Roughness'].default_value=m.roughness
 bs.inputs['Metallic'].default_value=m.metallic
 palette[k]=m
def add(o,k,bevel=0):
 o.data.materials.append(palette[k])
 if bevel:
  a=o.modifiers.new('Soft edge','BEVEL');a.width=bevel;a.segments=2
 return o
def box(k,x,y,z,w,d,h,bv=0,tilt=0):
 b.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
 o=b.context.object
 for v in o.data.vertices:v.co=V((v.co.x*w,v.co.y*d,v.co.z*h))
 o.rotation_euler.x=tilt
 return add(o,k,bv)
def rod(k,a,c,r,n=10):
 a,c=V(a),V(c);b.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=(a-c).length,location=(a+c)*.5)
 o=b.context.object;o.rotation_euler=(c-a).to_track_quat('Z','Y').to_euler();return add(o,k)
def cable(k,pts,r):
 for a,c in zip(pts,pts[1:]):rod(k,a,c,r,7)
def finish(name):
 b.ops.object.select_all(action='SELECT');b.context.view_layer.objects.active=b.context.selected_objects[0]
 b.ops.object.convert(target='MESH');b.ops.object.join();o=b.context.object;o.name=name
 b.ops.object.transform_apply(location=True,rotation=True,scale=True)
 if 'unwrap_house' in globals():unwrap_house(o)
 b.ops.export_scene.fbx(filepath=os.path.join(D,'../Assets/Resources/Patrol'+name+'.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_anim=False,axis_forward='-Z',axis_up='Y')
 b.ops.object.select_all(action='DESELECT');o.hide_set(True)
# Folded seam canopy above each shutter
box('Enamel',0,-.63,-.109,7.24,1.31,.048,.01,.17)
for i in range(-24,25):box('Zinc' if i%9==1 else 'Enamel',i*.15,-.63,-.076,.037,1.31,.036,0,.17)
box('Iron',0,-1.28,-.26,7.31,.07,.13,.012)
for i in range(-15,16):
 box('Ochre' if i%2 else 'Boot',i*.23,-1.322,-.26,.22,.015,.069)
for s in (-1,1):
 x=3.45*s
 rod('Iron',(x,0,-.95),(x,-1.24,-.29),.045)
 rod('Iron',(x,0,.84),(x,-1.22,-.22),.017)
 for z in (-.86,.79):box('Rust',x,0,z,.21,.085,.25,.023)
 x=4.48*s
 cable('Rust',[(x,-.02,1.45),(x,-.25,1.29),(x,-.25,-2.35),(x,-.38,-2.56)],.087)
 for z in (-2.29,-1.29,-.24,.79):rod('Zinc',(x,-.25,z),(x,-.25,z+.079),.105)
 for u in range(3):
  box('Iron',s*(3.79+u*.18),-.14,-1.26,.085,.097,2.55)
box('Iron',0,-.06,-.085,6.99,.3,.14,.018)
for x in (-2.5,0,2.5):
 box('Tag',x,-.61,-.198,1.1,.104,.059,.02)
finish('Arcade')
# Tubular rescue bumper, winch, cable drum and shackles
box('Iron',0,0,0,2.16,.17,.18,.035)
for i in (-1,1):
 x=i*.64
 box('Boot',x,0,.27,.102,.21,.73,.027)
 cable('Iron',[(i*1.31,0,0),(i*1.25,.035,.29),(x,.09,.33),(i*.53,.09,.59),(0,.09,.59)],.042)
 rod('Zinc',(i*.89,.086,-.062),(i*.89,.153,-.062),.069)
 cable('Ochre',[(i*.89+.073*cos(a*pi/8),.16,-.126+.084*sin(a*pi/8)) for a in range(17)],.021)
 for z in (.07,.39,.55):rod('Zinc',(x,.105,z),(x,.133,z),.021,6)
 for u in range(6):box('Zinc',i*(.16+.062*u),.06,.425,.038,.047,.262,.004)
rod('Boot',(-.41,.116,.084),(.41,.116,.084),.121,24)
for j in range(-10,11):rod('Zinc',(j*.024,.116,.084),(j*.024+.017,.116,.084),.129,20)
box('Iron',0,.233,.084,.56,.085,.169,.014)
for z in (.025,.143):rod('Zinc',(-.23,.274,z),(.23,.274,z),.023,18)
finish('Rescue')
# Clip-on canvas chest rig, radio, aerial and pocket flaps
for s in (-1,1):
 x=.125*s
 cable('Web',[(x,-.18,.18),(x,-.17,.345),(x,-.07,.456),(x,.09,.461),(x,.164,.354),(x,.169,.098)],.027)
 box('Boot',x,.179,.317,.069,.033,.066,.005)
 for z in (.296,.34):box('Zinc',x,.196,z,.059,.009,.009)
for i in (-1,0,1):
 x=i*.093
 box('Dye',x,.167,.164,.09,.061,.139,.012)
 box('Web',x,.194,.201,.087,.026,.054,.008)
 box('Boot',x,.207,.162,.019,.011,.064,.004)
 rod('Zinc',(x,.207,.166),(x,.216,.166),.007)
box('Iron',-.141,.163,.337,.069,.049,.114,.008)
rod('Boot',(-.167,.163,.386),(-.183,.16,.556),.004)
for j in range(6):box('Boot',-.141,.19,.34+j*.006,.054,.006,.003)
box('Ochre',-.141,.19,.309,.024,.007,.008)
finish('Harness')
# Close-fitting rubber half-mask, twin charcoal filters and retaining straps
def oval(k,p,scale):
 b.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=14,location=p)
 o=b.context.object;o.scale=scale
 for f in o.data.polygons:f.use_smooth=True
 return add(o,k)
oval('Boot',(0,.109,.097),(.089,.066,.069))
oval('Enamel',(0,.12,.094),(.081,.065,.059))
for s in (-1,1):
 cable('Boot',[(s*.105,-.023,.157),(s*.103,.053,.135),(s*.058,.148,.106)],.009)
 cable('Web',[(s*.094,.005,.071),(s*.074,.105,.075),(s*.06,.144,.092)],.008)
 oval('Boot',(s*.109,-.012,.145),(.021,.048,.055))
 oval('Dye',(s*.12,-.012,.145),(.019,.042,.048))
 box('Iron',s*.139,-.019,.154,.006,.042,.022,.002)
 a=V((s*.056,.144,.083));u=V((s*.61,.77,-.16)).normalized()
 for k,p,l,r in [('Iron',0,.029,.037),('Ochre',.029,.009,.038),('Boot',.038,.007,.037),('Zinc',.045,.004,.031)]:
  rod(k,a+u*p,a+u*(p+l),r,24)
 for j in range(8):
  q=V((0,0,1)).cross(u).normalized()
  pt=a+u*.05+(q*cos(j*pi/4)+u.cross(q)*sin(j*pi/4))*.02
  rod('Boot',pt,pt+u*.002,.006)
rod('Iron',(0,.17,.092),(0,.194,.092),.025,20)
for k in range(-2,3):box('Boot',0,.195,.092+k*.007,.033,.004,.004)
finish('Filter')
# Balcony ironwork and overhanging leaves
for j in range(-10,11):
 x=j*.16
 rod('Rust',(x,0,0),(x+R(-.04,.04),0,.86 if j not in (3,4) else .56),.015,6)
rod('Iron',(-1.77,0,.215),(1.77,0,.215),.017)
box('Rust',-.7,.065,.89,1.41,.36,.21,.016)
finish('Rail')
v=[];f=[];colors=[]
for j in range(23):
 x=R(-.82,.82);l=R(.21,2.47)*(1-abs(x)*.69);ph=R(0,7)
 for i in range(int(l*17)):
  z=-i*.059;u=x+sin(i*.47+ph)*.074;d=R(.024,.115)
  t=R(.037,.108);s=(-1)**i
  a=len(v)
  v.extend([(u,0,z),(u+s*t*.8,-d,z+t*.09),(u+s*t*1.3,-d-.02,z-t*1.3),(u,-d,z-t*.72),(u+s*t*.42,-d-.028,z-t*.48)])
  for k in range(4):
   tri=(a+k,a+(k+1)%4,a+4);f.extend([tri,tri[::-1]]);colors.extend([j%2]*2)
mesh=b.data.meshes.new('Vine');mesh.from_pydata(v,[],f);mesh.materials.append(palette['Leaf']);mesh.materials.append(palette['Bud'])
for p,c in zip(mesh.polygons,colors):p.material_index=c
ob=b.data.objects.new('Vine',mesh);b.context.collection.objects.link(ob);ob.select_set(True)
finish('Vine')
# stamped salvage plates
box('Zinc',0,0,0,.104,.005,.055,.002)
box('Tag',0,.003,0,.097,.004,.047)
for j in range(23):box('Boot',-.039+j*.0035,.006,-.004,R(.0007,.003),.001,.019)
box('Rust',0,.006,.013,.082,.001,.007)
for s in (-1,1):rod('Iron',(.047*s,0,.019),(.047*s,.007,.019),.0025,6)
finish('Serial')
for o in b.data.objects:o.hide_set(False)
for i,o in enumerate(b.data.objects):o.location.x=i*6
b.ops.wm.save_as_mainfile(filepath=os.path.join(D,'Patrol.blend'))
