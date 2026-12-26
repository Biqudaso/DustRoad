"""Build a bumper winch, field dressing pouch and horn crown. Units are metres."""
from pathlib import Path
import bpy
from math import pi, sin, cos
from mathutils import Vector

bpy.ops.wm.read_factory_settings(use_empty=True)
art = Path(__file__).resolve().parent
dest = art.parent / "Assets" / "Resources"
def material(name, rgb, metal, rough):
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=(*rgb,1)
    mat.use_nodes=True
    bs=next(n for n in mat.node_tree.nodes if n.type=="BSDF_PRINCIPLED")
    for k,v in (("Base Color",(*rgb,1)),("Metallic",metal),("Roughness",rough)):
        bs.inputs[k].default_value=v
    return mat
steel=material("Blackened forged steel",(.095,.085,.073),.78,.43)
wire=material("Galvanised cable",(.31,.30,.26),.82,.29)
canvas=material("Field olive canvas",(.16,.176,.096),.03,.88)
seam=material("Repaired webbing",(.34,.27,.16),0,.84)
bone=material("Weathered keratin",(.39,.31,.20),.07,.47)
root=material("Calcified socket",(.105,.046,.035),0,.60)
parts=[]
def finish(name,mat):
    o=bpy.context.object;o.name=name;o.data.materials.append(mat);parts.append(o);return o
def box(name,p,d,mat,bev):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=finish(name,mat);o.dimensions=d
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    mod=o.modifiers.new("Rolled edges","BEVEL");mod.width=bev;mod.segments=3
    bpy.ops.object.modifier_apply(modifier=mod.name)
def rod(name,a,b,r1,r2,m,n=12):
    a,b=Vector(a),Vector(b);v=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r1,radius2=r2,depth=v.length,location=(a+b)/2)
    o=finish(name,m);o.rotation_euler=v.to_track_quat("Z","Y").to_euler()
    for f in o.data.polygons:
        if len(f.vertices)==4:f.use_smooth=True
def export(name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join()
    obj=parts[0];obj.name=name
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+".fbx")),use_selection=True,add_leaf_bones=False,apply_unit_scale=True,axis_forward="-Z",axis_up="Y")
    parts.clear()
box("Cradle",(0,0,-.1),(.87,.23,.07),steel,.014)
rod("Drum",(-.31,0,0),(.31,0,0),.105,.105,steel,32)
for j in range(31):
    x=-.28+j*.0185
    bpy.ops.mesh.primitive_torus_add(major_segments=32,minor_segments=6,location=(x,0,0),rotation=(0,pi/2,0),major_radius=.10,minor_radius=.011)
    finish("Cable wraps",wire)
for k in [-1,1]:
    rod("End flange",(k*.30,0,0),(k*.335,0,0),.145,.145,steel,32)
    box("Bearing foot",(k*.36,0,-.018),(.08,.22,.22),steel,.024)
rod("Fairlead",(-.28,-.143,-.058),(.28,-.143,-.058),.029,.029,wire)
export("RecoveryDrum")
box("Folded canvas",(0,0,0),(.205,.090,.162),canvas,.025)
box("Stitched flap",(0,-.044,.033),(.204,.026,.092),canvas,.012)
for k in [-1,1]:
    box("Woven strap",(k*.060,-.054,0),(.029,.022,.143),seam,.006)
    box("Buckle",(k*.060,-.067,-.018),(.039,.014,.036),steel,.003)
    for j in range(8):
        box("Edge seam",(k*.088,-.060,.01+j*.008),(.002,.002,.004),seam,.001)
export("DressingPouch")
for j in range(9):
    a=(j-4)*.32
    v=Vector((sin(a)*.20,cos(a)*.085,0))
    step=Vector((sin(a)*.058,.055,.09+.035*cos(a)))
    rod("Welt",v,v+step*.25,.040,.034,root)
    rod("Calcified horn",v+step*.2,v+step,.034,.021,bone)
    rod("Recurved point",v+step,v+step*1.35+Vector((0,.036,.027)),.021,.0008,bone)
export("KeratinCrown")
bpy.ops.wm.save_as_mainfile(filepath=str(art/"FieldFittings.blend"))
