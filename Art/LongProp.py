"""Fictional salvage props. Scene coordinates match the camera-mounted Wayfarer."""
import os
from pathlib import Path
path=Path(__file__).with_name('Wayfarer.py')
pre=path.read_text(encoding='utf8').split('# Lower silhouette')[0]
for asset in ['Ranger','Scatter']:
 exec(pre)
 name=asset
 long=name=='Scatter'
 def material(name,color,metal):
  mat=m[name]=b.data.materials.new(name)
  mat.diffuse_color=(*color,1);mat.metallic=metal;mat.roughness=.47;mat.use_nodes=True
  bs=mat.node_tree.nodes.get("Principled BSDF")
  bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=.47
 material('Copper',(.255,.076,.03),.13)
 material('Moss',(.131,.159,.089),.32)
 material('Lamp',(.94,.451,.035),.42)
 trim='Copper' if long else 'Moss'
 cube(0,3,1,43,124,61,'Rubber',6,13)
 cube(0,-53,-11,46,11,69,trim,2)
 cube(0,50,63,46,32,203,trim,4)
 cube(0,15,48,14,7,66,'Alloy',3)
 cube(0,27,79,14,31,8,'Graphite',2,-13)
 cube(0,32,53,8,24,6,'Steel',2,10)
 cube(0,84,64,56,58,240,'Graphite',8)
 cube(0,82,-54,46,42,23,'Alloy',5)
 for s in [-1,1]:
  cube(s*21,-4,-1,6,88,47,trim,2,13)
  for j in range(10):cube(s*24,-35+7*j,-8+j*1.59,1.6,2.1,37,'Rubber',.4,13)
  cube(s*27,83,68,5,31,206,trim,2)
  for j in [0,17,103,156]:
   disk(s*30,87,j,5,3,'Steel');disk(s*32,87,j,2.7,1,'Rubber','x',6)
  for j in range(4):cube(s*30,76,38+j*11,2.5,6,7,'Lamp' if j==0 else 'Alloy',.6,13)
  for j in range(3):cube(s*30,85,-20+j*6,3,19,2,'Rubber',.4)
  disk(s*10,86,-67,5,4,'Rubber','z')
  # short shoulder pad with repair tape
  cube(s*13,72,-104,12,22,87,'Steel',3)
  cube(s*13,49,-108,12,12,96,'Graphite',3,-19)
 cube(0,60,-151,46,86,29,'Rubber',6)
 for j in range(5):cube(0,43+j*11,-166,37,3,5,'Alloy',.9)
 cube(0,73,-105,40,29,40,trim,4)
 for j in range(3):cube(0,73,-118+j*13,42,31,4,'Ochre',1)
 tip=676 if long else 512
 disk(0,88,(tip+150)/2,18 if long else 12,tip-150,'Graphite','z',32)
 disk(0,88,tip-4,20 if long else 16,8,'Steel','z',32)
 disk(0,88,tip,14 if long else 10,1,'Rubber','z',32)
 if long:
  disk(0,47,322,15,343,'Alloy','z')
  for z in [193,471]:
   cube(0,65,z,41,82,24,'Graphite',5)
   for s in [-1,1]:disk(s*21,65,z,5,3,'Steel')
  for j in range(11):cube(0,108,201+j*41,9,9,14,'Steel',1)
  cube(0,115,415,11,5,473,'Graphite',2)
  cube(0,122,642,5,9,7,'Lamp',1)
  for j in range(4):
   z=22+j*32
   disk(-38,80,z,12,61,'Copper','y')
   disk(-38,110,z,13,14,'Ochre','y')
   disk(-38,118,z,9,2,'Nickel','y')
   cube(-36,81,z,29,19,25,'Rubber',4)
  for s in [-1,1]:
   cube(s*13,115,-13,13,16,28,'Graphite',2)
   disk(s*13,118,-27,3,2,'Bead','z')
  batch('Chassis')
  cube(0,46,343,62,52,174,'Copper',11)
  for j in range(12):
   cube(0,46,274+j*13,65,55,6,'Alloy' if j in [0,11] else 'Rubber',2)
  for s in [-1,1]:cube(s*19,65,238,7,10,134,'Steel',1)
 else:
  cube(0,79,290,64,66,232,'Moss',8)
  for s in [-1,1]:
   for j in range(11):cube(32*s,87,199+j*18,3,21,10,'Rubber',1,15)
   cube(33*s,65,286,4,6,207,'Alloy',1)
   cube(31*s,74,368,7,12,54,'Ochre',1)
  cube(0,49,310,61,18,165,'Graphite',4)
  for j in range(11):cube(0,45,241+j*14,64,15,6,'Rubber',2)
  cube(0,114,175,38,6,440,'Graphite',1)
  for j in range(31):cube(0,119,-40+j*14,42,7,8,'Alloy',1)
  cube(0,1,135,46,105,72,'Rubber',4,-12)
  cube(0,-66,152,49,58,74,'Graphite',4,-17)
  cube(0,-99,162,54,13,80,'Ochre',2,-17)
  for j in range(5):cube(0,-47+j*14,146-j*3,48,4,69,'Alloy',1,-12)
  for s in [-1,1]:
   cube(s*23,147,22,9,52,43,'Graphite',3)
   disk(s*28,154,22,10,8,'Alloy')
   disk(s*24,144,-1,2,2,'Lamp','z')
   cube(s*10,141,376,7,41,16,'Graphite',1)
  cube(0,172,22,50,9,43,'Graphite',3)
  cube(0,128,22,55,12,61,'Steel',2)
  cube(0,138,376,5,29,12,'Lamp',1)
  disk(0,88,481,19,44,'Graphite','z')
  for j in range(4):disk(0,88,459+j*11,20,4,'Steel','z')
  batch('Chassis')
  cube(0,92,-51,74,11,36,'Steel',2)
  for s in [-1,1]:
   disk(s*40,92,-60,9,15,'Graphite')
   cube(s*31,92,66,6,18,60,'Steel',2)
 batch('Slide')
 b.ops.export_scene.fbx(filepath=D+'/../Assets/Resources/'+name+'.fbx',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True)
 sc=b.context.scene;sc.world=b.data.worlds.new('Dust');sc.world.color=(.028,.037,.045)
 def aim(o):o.rotation_euler=(V((0,-.245 if long else -.17,.036))-o.location).to_track_quat('-Z','Y').to_euler()
 b.ops.object.camera_add(location=(-1,.29,.46));cam=sc.camera=b.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=.89 if long else .72;aim(cam)
 for loc,color,w in [((-.7,.3,.87),(1,.86,.66),32),((.43,.24,.77),(.52,.7,1),48),((-.1,-.67,-.036),(.91,.66,.44),7)]:
  b.ops.object.light_add(type='AREA',location=loc);o=b.context.object;aim(o);o.data.energy=w;o.data.color=color;o.data.shape='DISK';o.data.size=.62
 sc.render.engine='CYCLES';sc.cycles.samples=4;sc.render.resolution_x=900;sc.render.resolution_y=485;sc.render.filepath=D+'/'+name+'.png'
 b.context.preferences.filepaths.save_version=0
 b.ops.wm.save_as_mainfile(filepath=D+'/'+name+'.blend')
 b.ops.render.render(write_still=True)
