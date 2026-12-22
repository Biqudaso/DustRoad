"""Abandoned railway cottages, prefabricated in metres."""
from pathlib import Path
exec(Path(__file__).with_name('Patrol.py').read_text(encoding='utf8').split('# Folded seam')[0])
for k in ('Tag','Web','Rust','Dye','Zinc','Enamel','Boot','Iron'):
 palette[k].metallic=0
 palette[k].node_tree.nodes.get('Principled BSDF').inputs['Metallic'].default_value=0
# Through-door, deep window reveals, cracked panes and salvaged timber.
for s in [-1,1]:
 x=s*2.38
 for z,h in [(.46,.92),(2.855,.79)]:
  box('Tag',x,-3.39,z,3.24,.22,h,.012)
 for dx in [-1.24,1.24]:box('Tag',x+dx,-3.39,1.69,.76,.22,1.54)
 for dx in [-.86,0,.86]:box('Enamel',x+dx,-3.41,1.68,.084,.255,1.61,.009)
 for z in [.94,1.72,2.44]:box('Enamel',x,-3.41,z,1.78,.26,.068,.007)
 box('Web',x,-3.47,.86,2.03,.41,.11,.014)
 for i in range(2):
  o=box('Web',x,-3.595,1.18+i*.26,2.06,.046,.141,.006)
  o.rotation_euler.y=s*(.17 if i==0 else -.066)
 for j in range(18):
  box('Web',s*3.9,-3.27+j*.377,1.63,.2,.385,3.26,.005)
 for z in [.18,1.21,2.86]:box('Boot',s*3.78,0,z,.082,6.85,.125)
 for y in [-3.39,-1.76,0,1.76,3.39]:
  box('Boot',s*3.94,y,1.66,.24,.13,3.32,.013)
 # Sheet roofing, standing seams
 for j in range(22):
  x=s*(.1+.2*j)
  z=4.76-abs(x)*.331
  box('Iron' if j%8 else 'Rust',x,0,z,.218,7.84,.058).rotation_euler.y=s*.32
  box('Iron',x,0,z+.034,.024,7.86,.046)
 for y in [-3.83,-1.92,0,1.92,3.83]:
  box('Web',2.14*s,y,3.98,4.65,.136,.172,.008).rotation_euler.y=s*.32
 for y in [-3.46,3.46]:
  for i in range(10):box('Web',s*(.2+i*.4),y,3.25+(1.27-i*.13)*.5,.4,.14,1.33-i*.13)
 box('Enamel',s*.759,-3.4,1.24,.114,.32,2.48,.015)
 box('Iron',s*4.26,-.02,3.24,.16,7.83,.17,.035)
 cable('Rust',[(s*4.24,-3.25,3.26),(s*4.12,-3.25,2.95),(s*4.12,-3.25,.21),(s*4.3,-3.25,.12)],.072)
box('Tag',0,-3.39,2.85,1.52,.22,.8)
box('Enamel',0,-3.4,2.47,1.65,.31,.125)
box('Tag',0,3.39,1.625,7.6,.22,3.25)
for i in range(33):
 box('Web' if i%5 else 'Dye',-3.68+i*.23,0,.009,.227,6.65,.035)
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
finish('Cottage')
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
