"""Abandoned railway cottages, prefabricated in metres."""
from pathlib import Path
exec(Path(__file__).with_name('Patrol.py').read_text(encoding='utf8').split('# Folded seam')[0])
for k in ('Tag','Web','Rust','Dye','Zinc','Enamel','Boot','Iron'):
 palette[k].metallic=0
 palette[k].node_tree.nodes.get('Principled BSDF').inputs['Metallic'].default_value=0
def unwrap_house(o):
 mesh=o.data
 uv=mesh.uv_layers.active or mesh.uv_layers.new()
 for f in mesh.polygons:
  n=f.normal
  axis=max(range(3),key=lambda i:abs(n[i]))
  for i in f.loop_indices:
   x,y,z=mesh.vertices[mesh.loops[i].vertex_index].co
   u,v=[(y,z),(x,z),(x,y)][axis]
   uv.data[i].uv=(u,v)
for name in ('Plaster','Sheet','Brick','Floor','Patina','Shingle'):
 m=palette['Tag'].copy();m.name='Patrol'+name;palette[name]=m
# Through-door, deep window reveals, cracked panes and salvaged timber.
for s in [-1,1]:
 x=s*2.38
 for z,h in [(.46,.92),(2.855,.79)]:
  box('Plaster',x,-3.39,z,3.24,.22,h,.012)
 for dx in [-1.24,1.24]:box('Plaster',x+dx,-3.39,1.69,.76,.22,1.54)
 for dx in [-.86,0,.86]:box('Enamel',x+dx,-3.41,1.68,.084,.255,1.61,.009)
 for z in [.94,1.72,2.44]:box('Enamel',x,-3.41,z,1.78,.26,.068,.007)
 box('Web',x,-3.47,.86,2.03,.41,.11,.014)
 for j in range(18):
  box('Web',s*3.9,-3.27+j*.377,1.63,.2,.385,3.26,.005)
 for z in [.18,1.21,2.86]:box('Boot',s*3.78,0,z,.082,6.85,.125)
 for y in [-3.39,-1.76,0,1.76,3.39]:
  box('Boot',s*3.94,y,1.66,.24,.13,3.32,.013)
 # Sheet roofing, standing seams
 for j in range(22):
  x=s*(.1+.2*j)
  z=4.76-abs(x)*.331
  box('Sheet' if j%8 else 'Patina',x,0,z,.218,7.84,.058).rotation_euler.y=s*.32
  box('Iron',x,0,z+.034,.024,7.86,.046)
 for y in [-3.83,-1.92,0,1.92,3.83]:
  box('Web',2.14*s,y,3.98,4.65,.136,.172,.008).rotation_euler.y=s*.32
 for y in [-3.46,3.46]:
  for i in range(10):box('Web',s*(.2+i*.4),y,3.25+(1.27-i*.13)*.5,.4,.14,1.33-i*.13)
 box('Enamel',s*.759,-3.4,1.24,.114,.32,2.48,.015)
 box('Iron',s*4.26,-.02,3.24,.16,7.83,.17,.035)
 cable('Rust',[(s*4.24,-3.25,3.26),(s*4.12,-3.25,2.95),(s*4.12,-3.25,.21),(s*4.3,-3.25,.12)],.072)
box('Plaster',0,-3.39,2.85,1.52,.22,.8)
box('Enamel',0,-3.4,2.47,1.65,.31,.125)
box('Plaster',0,3.39,1.625,7.6,.22,3.25)
for i in range(33):
 box('Floor',-3.68+i*.23,0,.009,.227,6.65,.035)
for i in range(8):
 y=i*.91-3.185
 box('Boot',0,y,3.136,7.68,.118,.195)
for y in [-3.265,3.255]:
 box('Web',0,y,2.76,7.65,.066,.11)
for s in (-1,1):
 box('Web',s*2.31,-3.26,.14,3.01,.064,.18)
box('Web',0,3.25,.14,7.65,.068,.18)
for i in range(21):
 x=R(-3.4,3.4)
 box('Tag' if i%4 else 'Rust',x,R(-2.9,2.9),.031,.205,.296,.003).rotation_euler.z=R(-1,1)
for i in range(4):
 x=i*1.7-2.55
 box('Boot',x,3.21,1.65,.099,.11,3.27)
box('Iron',0,0,4.79,.18,7.9,.14,.034)
# Recessed gable vent, grime skirt, cracked footing, cladding and service wiring.
for s in (-1,1):
 for j in range(3):
  for i in range(8):
   w=.391+R(-.009,.009)
   box('Brick',s*(.975+i*.4),-3.525,.077+j*.153,w,.1,R(.141,.15),.006)
 box('Brick',s*4.01,0,.21,.1,6.86,.42,.012)
 for j in range(5):
  box('Enamel',s*(1.27+j*.17),-3.57,3.41+j*.024,.146,.07,.123,.007)
 for x in [.846,3.91]:
  box('Web',s*x,-3.535,1.63,.125,.092,3.24,.009)
 for z in [.52,2.61,3.1]:
  box('Web',s*2.39,-3.535,z,3.13,.075,.075,.005)
 # Sun warped shutters with iron straps
 x=s*3.48
 for j in range(4):
  box('Shingle',x+(j-1.5)*.127,-3.648,1.74,.123,.053,1.48+R(-.06,.06),.006).rotation_euler.y=s*.032
 for z in [1.22,2.21]:box('Patina',x,-3.69,z,.58,.024,.054)
 for j in range(3):
  box('Web',s*2.34,-3.675,1.16+j*.39,1.91,.058,.125,.005).rotation_euler.y=s*[-.19,.12,-.045][j]
 for j in range(10):
  box('Shingle',s*(.21+j*.4),-3.552,3.24+(1.25-j*.13)*.5,.386,.06,1.29-j*.13)
 for j in range(3):
  box('Web',s*2.2,-3.61,3.98-j*.068,4.52,.10,.078).rotation_euler.y=s*.32
box('Boot',0,-3.62,3.83,1.02,.07,.57)
for j in range(7):box('Enamel',0,-3.673,3.56+j*.083,1.04,.097,.042,.004,.31)
for x in [-.55,.55]:box('Web',x,-3.676,3.83,.076,.124,.65)
# Corrugated porch hood, braced above the clear opening.
for j in range(23):
 x=(j-11)*.101
 box('Sheet',x,-4.095,2.97+(j%2)*.024,.107,1.21,.042,0,.207)
for s in (-1,1):
 cable('Patina',[(s*.946,-3.54,2.28),(s*.946,-4.52,2.81),(s*.946,-3.52,3.015)],.037)
box('Patina',0,-4.68,2.818,2.39,.071,.114,.007)
# Rain cap, antenna and bent conduit
rod('Patina',(2.64,1.61,3.67),(2.64,1.61,5.39),.148,18)
for z in [4,4.66,5.19,5.45]:rod('Iron',(2.64,1.61,z),(2.64,1.61,z+.064),.229,18)
cable('Iron',[(-3.8,-3.66,3.12),(-3.1,-3.733,2.87),(-2.26,-3.81,2.79),(-1.05,-3.6,3.14),(-1.05,-3.6,1.78)],.016)
box('Patina',-1.11,-3.656,1.69,.343,.172,.49,.016)
rod('Boot',(-1.11,-3.742,1.76),(-1.11,-3.795,1.76),.106,16)
rod('Zinc',(-1.11,-3.796,1.76),(-1.11,-3.811,1.76),.082,16)
finish('Cottage')
# Continuous backing inside the decorative boards. Also carries the distant silhouette.
for s in (-1,1):
 box('Web',s*3.9,0,1.62,.16,6.996,3.24)
 for z,h in [(.46,.92),(2.855,.79)]:
  box('Plaster',s*2.38,-3.39,z,3.22,.174,h)
 for x in (1.15,3.61):box('Plaster',s*x,-3.39,1.69,.77,.174,1.56)
 box('Sheet',s*2.15,0,3.97,4.57,7.66,.074).rotation_euler.y=s*.32
for y in [-3.39,3.39]:
 for j in range(6):box('Web',0,y,3.32+j*.2,7.5-j*1.23,.092,.215)
box('Plaster',0,-3.39,2.855,1.56,.174,.79)
box('Plaster',0,3.39,1.62,7.75,.174,3.24)
finish('Envelope')
# Interior shelving, slumped canvas and loose sheets.
for x in [-3.57,-1.48,.44,2.68]:
 for z in [1.66,2.14]:
  box('Web',x+.37,3.084,z,1.01,.32,.056,.006)
  for a in [-.34,.34]:rod('Iron',(x+.37+a,3.235,z-.23),(x+.37+a,2.971,z-.038),.014)
  for j in range(5):
   if R(0,1)<.32:continue
   h=R(.1,.32)
   box(random.choice(['Dye','Rust','Tag','Enamel']),x+j*.151,3.055,z+.032+h*.5,.138,.186,h,.007)
for x in [-3.68,3.68]:
 for z in [.65,1.47,2.36]:box('Web',x,0,z,.078,6.32,.092)
for j in range(21):
 x=-3.58+j*.355
 box('Shingle',x,3.24,.736,.348,.056,1.39)
box('Web',0,3.192,1.43,7.6,.072,.081)
for j in range(12):
 x=R(-3,3)
 for i in range(4):
  box('Brick' if i%2 else 'Web',x+R(-.2,.2),R(-3,3),.044,R(.025,.165),R(.04,.18),.028).rotation_euler.z=R(0,3)
for j in range(2):
 x=-1.84+j*3.68
 cable('Boot',[(x,0,3.18),(x,0,2.68)],.013)
 rod('Iron',(x,0,2.68),(x,0,2.59),.081)
 rod('Iron',(x,0,2.59),(x,0,2.55),.211,20)
 rod('Tag',(x,0,2.55),(x,0,2.48),.054)
finish('Lining')
for x in [-.437,.437]:
 for y in [-.91,.91]:
  rod('Iron',(x,y,.02),(x,y,.67 if y>0 else .45),.031)
 rod('Iron',(x,-.95,.34),(x,.96,.34),.034)
for j in range(12):box('Web',0,-.91+.165*j,.32,.92,.113,.047)
box('Dye',0,0,.42,.9,1.94,.18,.073)
box('Tag',0,.64,.556,.68,.41,.122,.058,.08)
for j in range(13):
 box('Enamel' if j%6 else 'Web',0,-.96+j*.088,.518+R(0,.018),.951,.115,.095,.04)
finish('Bunk')
for x in [-.716,.716]:
 for y in [-.303,.303]:box('Iron',x,y,.49,.077,.074,.98,.009)
for z in [.12,.92]:box('Web',0,0,z,1.61,.77,.087,.012)
for x in [-.39,.39]:box('Dye',x,-.02,.764,.751,.66,.208,.012)
for j in range(11):
 x=R(-.64,.64);y=R(-.26,.25)
 rod('Enamel' if j%2 else 'Rust',(x,y,.96),(x,y,1.12),.041)
 rod('Zinc',(x,y,1.12),(x,y,1.158),.026)
for j in range(4):box('Tag',.4,-.04,1+j*.06,.32,.39,.051,.008).rotation_euler.z=j*.11
finish('Bench')
for x in [-.39,.39]:
 box('Web',x,0,0,.76,.064,.211,.01)
 rod('Zinc',(x,-.034,0),(x,-.086,0),.031)
finish('Drawers')
for i,o in enumerate(b.data.objects):
 o.hide_set(False)
 if o.name!='Cottage':o.location.x=6+i*2
b.ops.wm.save_as_mainfile(filepath=str(Path(D)/'Cottages.blend'))
