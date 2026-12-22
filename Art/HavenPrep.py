import bpy as b, pathlib,shutil,json,os
from mathutils import Vector
base=pathlib.Path(__file__).resolve().parent
out=base.parent/'Assets'/'Resources'/'Haven'
out.mkdir(exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
rows=[]
for path in sorted((base/'Haven').glob('*/*.gltf')):
 data=json.loads(path.read_bytes())
 if not all((path.parent/x['uri']).exists() for x in data['images']+data['buffers']):continue
 name=path.stem
 if name=='fern_02':shutil.copyfile(path.parent/'textures'/'fern_02_alpha_1k.png',out/'fern_02Mask.png')
 b.ops.object.select_all(action='DESELECT')
 b.ops.import_scene.gltf(filepath=str(path))
 objects=[x for x in b.context.selected_objects if x.type=='MESH']
 if name=='fern_02':
  for x in list(objects):
   if x.name!='fern_02_b':objects.remove(x);b.data.objects.remove(x,do_unlink=True)
 if name=='metal_trash_can':
  for x in list(objects):
   if 'rust' not in x.name:objects.remove(x);b.data.objects.remove(x,do_unlink=True)
 for o in b.context.selected_objects:
  if o not in objects:o.select_set(False)
 b.context.view_layer.objects.active=objects[0]
 b.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
 if len(objects)>1:b.ops.object.join()
 o=b.context.object
 b.ops.object.transform_apply(location=True,rotation=True,scale=True)
 d=o.data
 size=o.dimensions.copy()
 centre=sum((Vector(x) for x in o.bound_box),Vector())/8
 centre.z-=size.z/2
 for v in d.vertices:v.co-=centre
 count=sum(len(f.vertices)-2 for f in d.polygons)
 limit=7800 if name in ('dead_tree_trunk','tree_stump_02') else 4700
 if count>limit:
  a=o.modifiers.new('Game mesh','DECIMATE');a.ratio=limit/count
  b.ops.object.modifier_apply(modifier=a.name)
 o.name=name
 print('Imported',name,tuple(round(s,2) for s in size),len(d.polygons))
 b.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,apply_scale_options='FBX_SCALE_ALL',bake_anim=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP')
 for x in data['images']:
  p=path.parent/x['uri']
  if name=='metal_trash_can' and 'rust' not in p.name:continue
  t='Base' if '_diff_' in p.name else 'Normal' if '_nor_' in p.name else 'ARM'
  shutil.copyfile(p,out/(name+t+p.suffix))
 rows.append(f'| [{name}](https://polyhaven.com/a/{name}) | {len(d.polygons)} |')
 o.location.x=len(rows)*6
b.ops.wm.save_as_mainfile(filepath=str(base/'SalvageHaven.blend'))
rows.extend(['','地表还使用了 [Forest Ground 04](https://polyhaven.com/a/forest_ground_04) 和 [Sandy Gravel 02](https://polyhaven.com/a/sandy_gravel_02)，底色为 2K，法线与 ARM 贴图为 1K。'])
(base/'HavenCredits.md').write_text('# Poly Haven 模型来源\n\n[Poly Haven CC0 授权](https://polyhaven.com/license)。在 Blender 导入原始 glTF，调整原点并简化网格。Unity 使用 1K 底色、法线和 ARM 贴图。\n\n| 模型 | 导出面数 |\n| --- | --- |\n'+'\n'.join(rows)+'\n',encoding='utf8')
