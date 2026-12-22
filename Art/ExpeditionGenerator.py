import bpy, math, os, bmesh
from mathutils import Vector, Quaternion, Matrix
from math import sin, cos, pi, radians
from pathlib import Path
b=bpy
b.ops.wm.read_factory_settings(use_empty=True)
scene=b.context.scene
scene.unit_settings.system='METRIC'
base=Path.cwd()/'RoadTest'
temp=Path(os.environ['TEMP'])
BODY='c4542e'; SUN='e67b3d'; FADE='de9d4e'; IVORY='e4cf9d'; LIGHT='fce6af'; TERRA='8c3825'
GLASS='203644'; SKY='365661'; GLEAM='52727b'; EBONY='191d22'; TIRE='22262c'; TREAD='2d3035'; MATTE='343b40'; DARK='3d494b'; METAL='667178'; PEWTER='939993'; BRIGHT='c0c4b8'; LEATHER='815137'; CLOTH='586553'; PACK='819070'; RED='a72122'; STOP='fa4436'; GOLD='ff9d2c'; YELLOW='ffcf64'
col=b.data.collections.new('COL_Geo')
scene.collection.children.link(col)
def mat(key):
    if key in b.data.materials: return b.data.materials[key]
    m=b.data.materials.new(key)
    m.diffuse_color=(*[(int(key[i:i+2],16)/255)**2.2 for i in [0,2,4]],1)
    m.use_nodes=True
    bs=m.node_tree.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value=m.diffuse_color
    bs.inputs['Roughness'].default_value=.24 if key in (GLASS,SKY,GLEAM) else .68
    return m

def start(name,center=(0,0,0)):
    global groups,pivot,model
    groups={};pivot=Vector(center);model=name

def geom(verts,faces,color,bevel=0):
    vs,fs,cs=groups.setdefault(bevel,([],[],[]))
    offset=len(vs)
    vs.extend(Vector(p)-pivot for p in verts)
    fs.extend(tuple(i+offset for i in f) for f in faces)
    cs.extend([color]*len(faces))
    
def end():
    meshes=[]
    for bevel,(vs,fs,cs) in groups.items():
        mesh=b.data.meshes.new('SM_'+model)
        mesh.from_pydata(vs,[],fs)
        mesh.update()
        colors=list(dict.fromkeys(cs))
        for color in colors: mesh.materials.append(mat(color))
        for f,c in zip(mesh.polygons,cs): f.material_index=colors.index(c)
        bm=bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        obj=b.data.objects.new('SM_'+model,mesh);col.objects.link(obj)
        obj.location=pivot
        if bevel:
            m=obj.modifiers.new('Pressed edges','BEVEL')
            m.segments=4 if bevel>.014 else 2
            m.width=bevel;m.limit_method='ANGLE';m.angle_limit=.28
            m.harden_normals=True
        meshes.append(obj)
    b.ops.object.select_all(action='DESELECT')
    for obj in meshes: obj.select_set(True)
    b.context.view_layer.objects.active=meshes[0]
    b.ops.object.convert(target='MESH')
    b.ops.object.join()
    o=b.context.object
    o.name=model
    o.data.name='SM_'+model
    bm=bmesh.new();bm.from_mesh(o.data)
    print('MESH',model,'verts',len(bm.verts),'faces',len(bm.faces),'boundaries',sum(not e.is_manifold for e in bm.edges))
    bm.free()
    return o

def rings(rows,color,bevel=0,loop=False):
    count=len(rows[0])
    fs=[]
    if not loop:
        fs=[tuple(range(count)),tuple(range((len(rows)-1)*count,len(rows)*count))]
    for j in range(len(rows) if loop else len(rows)-1):
        off=j*count;off2=(j+1)%len(rows)*count
        for i in range(count):
            k=(i+1)%count
            fs.append((off+i,off+k,off2+k,off2+i))
    geom(sum(rows,[]),fs,color,bevel)

def box(center,size,c,bv=0,rotation=None):
    x,y,z=[d*.5 for d in size]
    row=[(-x,-y),(x,-y),(x,y),(-x,y)]
    rows=[]
    for h in [-z,z]:
        rows.append([Vector(center)+(rotation@Vector((u,v,h)) if rotation else Vector((u,v,h))) for u,v in row])
    rings(rows,c,bv)
def beam(a,b,w,c,bv=0,depth=None):
    d=Vector(b)-Vector(a)
    box((Vector(a)+Vector(b))*.5,(w,depth or w,d.length),c,bv,d.to_track_quat('Z','Y'))
def prism(pts,vec,c,bv=0):
    rings([pts,[Vector(p)+Vector(vec) for p in pts]],c,bv)
def lathe(center,out,profile,c,n=32,loop=False):
    d=Vector(out).normalized()
    u=d.cross(Vector((0,0,1))).normalized() if abs(d.z)<.99 else Vector((1,0,0))
    v=d.cross(u)
    row=[u*cos(2*pi*i/n)+v*sin(2*pi*i/n) for i in range(n)]
    rings([[Vector(center)+d*t+r*w for w in row] for t,r in profile],c,0,loop)
def disk(p,out,r,width,c,n=16):
    lathe(p,out,[(-width*.5,r),(width*.5,r)],c,n)
def band(p,out,h,inner,outer,c,n=32):
    lathe(p,out,[(h,inner),(h,outer),(h+.008,outer),(h+.008,inner)],c,n,True)
def loft(rows,c,bv=0):
    paths=[]
    for z,w,a,f,rx,ry in rows:
        paths.append([(-w+rx,a,z),(w-rx,a,z),(w,a+ry,z),(w,f-ry,z),(w-rx,f,z),(-w+rx,f,z),(-w,f-ry,z),(-w,a+ry,z)])
    rings(paths,c,bv)

def wheel(p,out,spare=False):
    v=Vector(out)
    u=v.cross(Vector((0,0,1)))
    z=Vector((0,0,1))
    p=Vector(p)
    def pt(h=0,x=0,y=0):return p+v*h+u*x+z*y
    lathe(p,v,[(-.154,.219),(-.158,.322),(-.137,.373),(-.105,.399),(.105,.399),(.131,.382),(.143,.367),(.154,.353),(.164,.327),(.164,.26),(.152,.219)],TIRE,56,True)
    band(p,v,.162,.295,.311,TREAD)
    band(p,v,.157,.258,.268,EBONY)
    # Multistage off-road block tyres, with alternating shoulder bites,
    # open chevron drainage joints and a fine moulded sidewall code.
    for i in range(32):
        a=i*2*pi/32
        for j in [-1,1]:
            a2=a+.038*j
            normal=sin(a2)*u+cos(a2)*z
            tangent=cos(a2)*u-sin(a2)*z
            def lug(contour,start_r,end_r,clr):
                levels=[]
                for r,scale in [(start_r,1),(end_r-.004,1),(end_r,.92)]:
                    levels.append([pt(j*ax)+normal*r+tangent*(along*scale) for ax,along in contour])
                rings(levels,clr)
            lug([(.007,-.033),(.071,-.004),(.084,.008),(.076,.032),(.042,.016),(.027,.019),(.004,.009)],.393,.424,TREAD)
            shift=.008*(-1 if i%2 else 1)
            lug([(ax,dy+shift) for ax,dy in [(.082,-.034),(.124,-.036),(.144,-.021),(.136,.024),(.1,.029),(.085,.009)]],.363,.418,MATTE)
            lug([(.136,-.022),(.152,-.017),(.158,.019),(.14,.028)],.341,.384,TREAD)
        direction=cos(a)*u+sin(a)*z
        across=sin(a)*u-cos(a)*z
        frame=Matrix((v,across,direction)).transposed()
        if i%8 not in (0,1):
            for j in range(3):
                box(pt(.167)+direction*.298+across*(j-1)*.011,(.007,.004,.019 if j%2 else .011),MATTE,0,frame)
        else:
            disk(pt(.165)+direction*.298,v,.009,.007,PEWTER,6)
    # Vented discs seen through the rim and threaded hub ends
    disk(pt(-.133),v,.205,.035,METAL,40)
    band(p,-v,.15,.147,.196,PEWTER,40)
    for i in range(16):
        a=i*pi/8
        disk(pt(-.159,.173*cos(a),.173*sin(a)),v,.008,.004,EBONY,6)
    for i in range(8):
        a=i*pi/4+.1
        disk(pt(.179,.076*cos(a),.076*sin(a)),v,.013,.028,DARK,6)
        disk(pt(.195,.076*cos(a),.076*sin(a)),v,.009,.009,BRIGHT,6)
    lathe(p,v,[(-.13,.222),(.135,.222),(.162,.243),(.169,.243),(.169,.214),(.115,.184),(.095,.155)],DARK,28)
    band(p,v,.165,.218,.242,PEWTER)
    disk(pt(.118),v,.19,.025,MATTE,24)
    disk(pt(.128),v,.166,.026,METAL,24)
    for i in range(8):
        ang=i*pi/4
        disk(pt(.141,.129*cos(ang),.129*sin(ang)),v,.029,.006,EBONY,8)
        disk(pt(.157,.076*cos(ang+.1),.076*sin(ang+.1)),v,.012,.028,BRIGHT,6)
    disk(pt(.159),v,.055,.063,EBONY,12)
    disk(pt(.192),v,.042,.008,TERRA if spare else PEWTER,12)

    for h,r1,r2,clr in [(.161,.31,.32,TIRE),(.161,.272,.28,TREAD),(.17,.229,.241,BRIGHT),(.176,.209,.219,METAL),(.164,.069,.089,EBONY),(.17,.043,.062,PEWTER)]:
        band(p,v,h,r1,r2,clr,48)
    for i in range(24):
        a=2*pi*i/24
        normal=cos(a)*u+sin(a)*z
        tangent=sin(a)*u-cos(a)*z
        disk(pt(.18)+normal*.232,v,.006,.016,EBONY,8)
        basis=Matrix((v,tangent,normal)).transposed()
        for side in [-1,1]:
            box(pt(.021*side)+normal*.406,(.056,.041,.035),MATTE,0,basis@Matrix.Rotation(side*.4,3,'Z'))
        if i%3==1:
            beam(pt(.157)+normal*.093,pt(.166)+normal*.206,.031,PEWTER,.005,.017)
        box(pt(.173)+normal*.332,(.009,.027,.018),TREAD,0,basis)
        if i%3==2:
            disk(pt(.201)+normal*.078,v,.012,.016,PEWTER,6)

models=[]
for side in (-1,1):
    for axle in (-1,1):
        pt=(1.093*side,2.47*axle,.52)
        start('Wheel_'+('F' if axle==1 else 'R')+('R' if side==1 else 'L'),pt)
        wheel(pt,(side,0,0))
        obj=end()
        for v in obj.data.vertices: v.co*=1.225
        models.append(obj)

start('Steering')
driver=-.58
column=(driver,2.98,1.941)
axis=Vector((0,-.89,.45)).normalized()
lathe(column,axis,[(.015,.212),(-.01,.211),(-.021,.192),(-.012,.17),(.009,.17),(.021,.19)],EBONY,48,True)
disk(column,axis,.072,.078,DARK)
for s in (-1,1):beam(column,(driver+s*.187,2.975,1.94),.049,MATTE,.008)
beam(column,(driver,2.9,1.78),.05,MATTE,.006)
disk(Vector(column)+axis*.044,axis,.045,.01,METAL)
disk(Vector(column)+axis*.051,axis,.033,.01,TERRA)
band(column,axis,.044,.046,.053,PEWTER,48)
for s in [-1,1]:
    beam((driver+s*.079,2.952,1.954),(driver+s*.174,2.952,1.954),.012,BRIGHT,.003)
    for j in [0,1,2]:
        disk((driver+s*(.083+j*.027),2.941,1.948),axis,.007,.018,LIGHT,8)

# Hand-stitched leather wraps at ten and two, centre calibration tape
for n in range(64):
    theta=2*pi*n/64
    radial=Vector((cos(theta),.451*sin(theta),.892*sin(theta))).normalized()
    tangent=axis.cross(radial)
    c=Vector(column)+radial*.191
    if abs(radial.x)>.73 or n==16:
        disk(c,tangent,.0228,.017,GOLD if n==16 else TIRE,12)
    if n%2==0: disk(c+axis*.021,tangent,.002,.011,LEATHER,6)
steering=end()
for v in steering.data.vertices:v.co-=Vector(column)
steering.location=column
models.append(steering)

start('SM_Expedition')
# ladder frame, chassis, armored undercarriage
box((0,0,.89),(2.59,7.49,.205),MATTE,.037)
box((0,0,.995),(2.60,7.48,.01),'494844')
for i in range(-15,16):
    box((0,i*.236,1.004),(2.52,.014,.008),METAL)
for side in (-1,1):
    x=side
    box((x*.71,0,.664),(.15,7.36,.36),DARK,.015)
    box((x*1.18,-.74,.616),(.353,1.74,.48),CLOTH,.045)
    for y in (-1.34,-.82,-.24):
        box((x*1.18,y,.61),(.374,.076,.515),EBONY,.014)
        box((x*1.37,y,.58),(.022,.098,.104),PEWTER,.007)
    for y in (2.47,-2.47):
        disk((0,y,.519),(1,0,0),.092,2.24,DARK)
        pts=[(x*1.07,y+.67*cos(i*pi/10),.48+.67*sin(i*pi/10)) for i in range(11)]
        for a,bp in zip(pts,pts[1:]):
            beam(a,bp,.55,EBONY,0,.087) if False else None
            prism([a,bp,Vector(bp)+Vector((0,0,.075)),Vector(a)+Vector((0,0,.075))],(x*.30,0,0),MATTE)
        box((x*1.08,y,1.094),(.55,1.36,.18),MATTE,.035)
        box((x*1.117,y-.626,.42),(.45,.052,.39),TIRE)
    for step in (0,1):
        box((x*1.275,-.18,.465+step*.231),(.248,1.12,.069),METAL,.012)
    box((x*1.312,-.18,.929),(.11,1.13,.074),YELLOW,.005)

# Cab: protective nose, headlamps and grill
loft([(1.004,1.26,3.11,3.612,.125,.115),(1.258,1.31,3.11,3.71,.128,.12),(1.83,1.30,3.112,3.666,.13,.113),(1.958,1.19,3.169,3.535,.151,.109)],BODY,.028)
box((0,3.681,1.405),(1.31,.121,.688),EBONY,.044)
for i in range(8):
    box((0,3.749,1.15+i*.079),(1.24,.064,.03),DARK,.008)
box((0,3.82,.848),(2.68,.178,.295),MATTE,.028)
box((0,3.916,.893),(.79,.023,.136),PEWTER,.012)
for x in (-1,1):
    box((x*.936,3.673,1.46),(.48,.12,.406),MATTE,.031)
    disk((x*.936,3.748,1.46),(0,1,0),.168,.081,PEWTER,18)
    disk((x*.936,3.796,1.46),(0,1,0),.139,.032,LIGHT,18)
    box((x*1.122,3.69,1.761),(.133,.078,.095),GOLD,.006)
    box((x*.88,3.92,.841),(.142,.046,.126),YELLOW,.012)
    beam((x*1.23,3.52,1.843),(x*1.197,3.16,2.811),.137,BODY,.012)
    box((x*1.242,1.089,1.911),(.105,.201,1.965),BODY,.009)
    box((x*1.249,2.221,1.426),(.101,2.29,.886),BODY,.021)
    box((x*1.249,2.221,1.849),(.122,2.34,.094),MATTE,.009)
    box((x*1.31,2.132,1.655),(.055,.265,.059),EBONY,.009)
    box((x*1.32,2.22,1.292),(.034,2.16,.098),IVORY)
    box((x*1.224,2.178,2.827),(.133,2.37,.162),BODY,.016)
    beam((x*1.145,3.14,2.263),(x*1.39,2.907,2.237),.046,EBONY,.005)
    box((x*1.372,2.902,2.263),(.126,.112,.374),EBONY,.019)
    box((x*1.372,2.84,2.263),(.106,.028,.343),SKY,.008)
    # bucket seats 
    xp=x*.58
    box((xp,2.18,1.221),(.52,.522,.421),DARK,.024)
    box((xp,2.26,1.482),(.583,.662,.167),TIRE,.05)
    box((xp,1.965,1.797),(.588,.179,.788),TIRE,.052)
    box((xp,1.952,2.254),(.415,.173,.231),MATTE,.043)
    for i in range(5):
        box((xp,2.061,1.598+.106*i),(.446,.063,.098),LEATHER,.019)
        box((xp,2.26,1.084+.051*i),(.556,.526,.016),METAL)
loft([(2.723,1.282,.75,3.309,.177,.148),(2.88,1.298,.704,3.307,.17,.137),(2.977,1.19,.75,3.228,.15,.116)],IVORY,.024)
box((0,3.24,2.711),(2.43,.113,.127),MATTE,.017)
for i in range(-4,5):
    box((i*.248,3.206,2.963),(.193,.143,.132),MATTE,.025)
    box((i*.248,3.284,2.956),(.152,.017,.081),LIGHT,.008)
# instruments beneath windshield
box((0,3.228,1.804),(2.48,.471,.342),MATTE,.036)
box((-.58,3.167,1.952),(.693,.235,.159),EBONY,.021)
for i in range(3):
    x=-.58+(i-1)*.197
    disk((x,3.04,1.929),(0,-1,0),.087,.035,METAL)
    disk((x,3.015,1.929),(0,-1,0),.076,.026,EBONY)
    for j in range(10):
        a=j*.455-.41
        disk((x+.059*cos(a),2.997,1.929+.059*sin(a)),(0,-1,0),.005,.006,LIGHT,6)
    beam((x,2.991,1.929),(x+.052*cos(i+1),2.99,1.929+.052*sin(i+1)),.009,STOP)
box((.037,2.983,1.802),(.424,.063,.25),EBONY,.015)
box((.037,2.947,1.812),(.364,.025,.187),GLASS,.005)
for j in range(4):box((.03,2.932,1.77+j*.029),(.23-j*.04,.011,.013),GLEAM)
for x in (.43,.67,.91):
    for j in range(5):box((x,2.992,1.72+j*.029),(.199,.027,.014),EBONY)
for i in range(6):box((-.118+.064*i,2.938,1.646),(.042,.043,.05),STOP if i==2 else GOLD if i==3 else METAL,.004)
beam((driver,3.137,1.72),column,.061,DARK,.009)

# Freight compartment
box((0,-1.48,3.231),(2.695,4.762,.165),IVORY,.035)
box((0,.833,3.041),(2.66,.128,.45),BODY,.016)
for x in [-1,1]:
    # Weathered sidewalls and load rails
    for a,d in [(-3.793,-.766),(.412,.881)]+([(-.766,.412)] if x<0 else []):
        m=(a+d)/2; length=d-a
        box((1.286*x,m,2.092),(.118,length,2.172),IVORY,.016)
        box((1.351*x,m,1.353),(.036,length,.588),BODY)
        box((1.352*x,m,1.718),(.034,length,.061),FADE)
        for k in range(int(length/.24)):
            box((1.348*x,a+.114+.24*k,2.477),(.036,.037,1.345),PEWTER)
        for z in (1.037,1.69,3.143):
            box((1.355*x,m,z),(.06,length,.047),DARK)
    for y in (-3.736,-.79,.43,.85):
        box((1.265*x,y,2.088),(.206,.098,2.197),METAL,.014)
        for z in (1.241,2.88):
            disk((1.372*x,y,z),(x,0,0),.035,.026,BRIGHT,8)
    for z in (1.022,1.98,2.946):
        box((x*.996,-2.14,z),(.523,2.891,.07),METAL,.011)
        box((x*.745,-2.14,z),(.048,2.911,.065),YELLOW)
    for y in (-3.55,-2.598,-1.641,-.735):
        box((x*.772,y,2.093),(.053,.043,2.159),MATTE)
        for j in range(10):
            box((x*.741,y,1.135+j*.188),(.012,.023,.061),METAL)
    box((x*1.213,-3.769,2.066),(.26,.195,2.255),BODY,.025)
    box((x*1.214,-3.87,2.089),(.124,.044,1.851),MATTE,.009)
    box((x*1.214,-3.894,2.034),(.058,.018,1.32),PEWTER)
    box((x*1.1,-3.802,.833),(.442,.138,.207),EBONY,.016)
    for j,c in enumerate([GOLD,STOP,LIGHT]):
        box((x*(1.235-.138*j),-3.879,.833),(.115,.034,.133),c,.007)
    # Rear hand grip
    beam((x*1.014,-3.77,1.282),(x*1.014,-3.77,1.971),.044,YELLOW,.006)
    for z in (1.282,1.971):
        beam((x*1.014,-3.77,z),(x*1.178,-3.77,z),.044,YELLOW,.006)
    box((x*1.361,-2.33,2.47),(.042,1.312,.669),TERRA,.013)
    box((x*1.388,-2.33,2.47),(.027,1.23,.592),BODY)
    for z in (2.219,2.718):box((x*1.404,-2.33,z),(.02,1.15,.038),IVORY)
    for y in (-2.61,-2.33,-2.05):
        beam((x*1.42,y-.13,2.34),(x*1.42,y+.016,2.47),.065,IVORY)
        beam((x*1.42,y+.016,2.47),(x*1.42,y-.13,2.60),.065,IVORY)
for y in (-3.54,-2.29,-1.087,.285):
    box((0,y,3.12),(2.53,.08,.073),METAL)
    box((0,y,3.075),(.776,.12,.03),LIGHT)
for x in (-.992,.992): box((x,-1.488,3.32),(.059,4.52,.078),MATTE)
box((0,-3.769,3.095),(2.654,.192,.303),MATTE,.027)
for i in range(-5,6):
    box((i*.221,-3.878,3.112),(.124,.041,.096),STOP if abs(i)>3 else IVORY,.008)
box((0,-3.786,.657),(2.72,.216,.175),DARK,.017)
for z in (.381,.629,.872):
    box((0,-3.774,z),(1.47,.285,.052),METAL,.008)
    box((0,-3.915,z),(1.45,.014,.045),YELLOW)
for x in (-.89,.89):beam((x,-3.746,.35),(x,-3.746,1.026),.067,MATTE)
# Expedition II: deep rollover roof fairings, watertight laminated glazing
CLEAR='6b93a2'
mat(CLEAR).diffuse_color=(.2,.38,.45,.10)
mat(CLEAR).node_tree.nodes['Principled BSDF'].inputs['Alpha'].default_value=.10
# face was authored +Y; windscreen slants back to meet gutter
prism([(-1.22,3.47,1.91),(1.22,3.47,1.91),(1.196,3.184,2.74),(-1.196,3.184,2.74)],(0,-.005,0),CLEAR)
box((0,3.484,1.943),(2.4,.063,.068),EBONY,.012)
box((0,3.222,2.69),(2.43,.08,.045),EBONY,.009)
box((0,3.227,2.72),(2.408,.054,.019),PEWTER,.004)
box((0,3.32,2.837),(2.59,.33,.097),MATTE,.028)
box((0,3.488,2.845),(2.5,.034,.039),METAL,.009)
for x in (-1,1):
    # rubber seals, bright waist trim and stoplight
    beam((x*1.159,3.478,1.953),(x*1.133,3.208,2.695),.054,EBONY,.009)
    prism([(x*1.237,1.13,1.86),(x*1.237,3.461,1.86),(x*1.237,3.148,2.776),(x*1.237,1.13,2.776)],(x*.004,0,0),CLEAR)
    box((x*1.263,1.644,2.33),(.046,.073,.909),EBONY,.012)
    box((x*1.269,2.218,1.93),(.047,2.328,.045),EBONY,.011)
    box((x*1.267,2.16,2.734),(.042,2.05,.067),EBONY,.009)
    box((x*1.292,1.278,2.319),(.024,.19,.893),MATTE,.008)
    for j in range(7):
        box((x*1.318,1.278,2.095+j*.073),(.027,.148,.043),DARK,.008)
    # curved lightning line and side graphics
    box((x*1.305,2.248,1.783),(.041,2.245,.036),SUN,.009)
    box((x*1.311,2.371,1.222),(.027,1.946,.033),TERRA,.005)
    box((x*1.325,2.225,1.676),(.045,.356,.126),TERRA,.018)
    beam((x*1.363,2.103,1.685),(x*1.363,2.332,1.685),.034,PEWTER,.009)
    disk((x*1.358,2.095,1.695),(x,0,0),.022,.027,BRIGHT)
    # arm wipers; pivot sits below glass
    y=3.51
    disk((x*.676,y,1.975),(0,1,0),.034,.069,PEWTER)
    beam((x*.676,y+.034,1.975),(x*.443,y+.021,2.013),.024,EBONY,.005)
    beam((x*.088,y,2.004),(x*.965,y,2.015),.027,TIRE,.005)
    # side mirror repeater
    box((x*1.381,2.966,2.263),(.088,.023,.038),GOLD,.007)
    # low mounted shield
    box((x*1.251,3.246,1.121),(.09,.491,.163),DARK,.015)
    for j in range(3):
        box((x*1.203,3.808,.791+j*.049),(.201,.235,.025),EBONY,.007)
    # headlamp projectors
    for r,w,m,h in [(.174,.014,BRIGHT,.101),(.156,.027,EBONY,.116),(.135,.023,PEWTER,.126),(.112,.023,SKY,.138)]:
        disk((x*.936,3.69+h,1.46),(0,1,0),r,w,m,44)
    p=(x*.936,3.84,1.46)
    band(p,(0,1,0),.006,.123,.138,LIGHT,48)
    band(p,(0,1,0),.009,.073,.092,BRIGHT,48)
    lathe(p,(0,1,0),[(.007,.073),(.023,.058),(.031,.025)],LIGHT,40)
    for j in [-1,1]:
        box((x*(.936+j*.176),3.766,1.459),(.018,.088,.293),MATTE,.006)
    disk((x*.61,3.911,.846),(0,1,0),.086,.045,EBONY,32)
    disk((x*.61,3.943,.846),(0,1,0),.059,.029,YELLOW,24)
    # auxiliary roof lamps, stainless grille slats
    for j in range(4):
        box((x*(.192+j*.281),3.788,1.421),(.025,.029,.525),METAL,.006)
    # low side skid rails with checkered perforations
    beam((x*1.347,-1.724,.409),(x*1.347,1.756,.409),.067,METAL,.019)
    for j in range(8):
        box((x*1.399,-.63+.127*j,.478),(.017,.071,.021),TIRE,.004)
    for z in [.73,1.52]:
        disk((x*1.377,-1.365,z),(x,0,0),.055,.024,PEWTER,24)
        disk((x*1.395,-1.365,z),(x,0,0),.039,.019,MATTE,18)
    # angular film strip fender blisters with rivets
    for y in (-2.47,2.47):
        arc=[]
        for j in range(27):
            a=j*pi/26
            arc.append([(x*k,y+r*cos(a),.476+r*sin(a)) for k,r in [(1.238,.60),(1.359,.60),(1.391,.633),(1.389,.677),(1.344,.708),(1.232,.703)]])
        rings(arc,EBONY)
        for j in range(11):
            a=j*pi/10
            disk((x*1.393,y+.655*cos(a),.476+.655*sin(a)),(x,0,0),.014,.009,PEWTER,8)
    # segmented running markers
    for y in [-3.59,-2.97,-1.9,-1.086,.61]:
        box((x*1.391,y,1.119),(.044,.137,.071),EBONY,.009)
        box((x*1.413,y,1.119),(.017,.115,.04),GOLD,.006)
    # loading rails and lock pins
    for y in [-3.5,-1.139]:
        box((x*1.375,y,2.427),(.062,.096,1.298),DARK,.012)
        for z in [1.867,2.364,2.923]:
            box((x*1.415,y,z),(.023,.128,.116),PEWTER,.008)
            disk((x*1.421,y,z),(x,0,0),.026,.025,EBONY,8)
    # roof access hand rail
    for y in [-3.6,-2.68,-1.69,-.665,.535]:
        disk((x*1.199,y,3.411),(0,0,1),.028,.233,METAL)
    disk((x*1.199,-1.531,3.519),(0,1,0),.036,4.235,PEWTER)
    # cargo roof lockers close to rear edge, preserving central turret base
    box((x*.561,-2.856,3.502),(1.013,1.292,.374),CLOTH,.045)
    box((x*.561,-2.856,3.673),(1.056,1.314,.094),PACK,.022)
    for j in [-1,1]:
        x1=x*.561+j*.311
        box((x1,-2.856,3.731),(.063,1.344,.032),LEATHER,.006)
        box((x1,-3.524,3.529),(.067,.022,.398),LEATHER,.005)
        box((x1,-3.545,3.544),(.094,.026,.084),PEWTER,.007)
        box((x1,-3.56,3.544),(.057,.012,.043),TIRE)
    box((x*.561,-3.527,3.502),(.254,.046,.083),MATTE,.012)
    # rear hatch frames and amber lenses
    for z in [1.23,2.227,2.856]:
        box((x*1.213,-3.909,z),(.209,.048,.061),BRIGHT,.007)
        for xx in [-1,1]:
            disk((x*1.213+.071*xx,-3.944,z),(0,-1,0),.014,.035,DARK,6)
    for j in range(6):
        box((x*1.235,-3.913,1.436+j*.15),(.104,.029,.099),IVORY if j%2 else STOP,.006)
    for j in range(3):
        for k in range(3):
            box((x*(1.235-.138*j),-3.903,.791+.041*k),(.111,.016,.009),LIGHT if j==2 else GOLD if not j else RED,.001)
    # tail hardware
    disk((x*1.098,-3.733,.442),(0,1,0),.091,.338,PEWTER,28)
    disk((x*1.098,-3.907,.442),(0,1,0),.075,.022,EBONY,28)
    for z in [.38,.63,.87]:
        for j in range(6):
            box((x*(.074+j*.115),-3.928,z),(.06,.015,.03),MATTE,.003)
# overhead locker
box((0,-3.881,3.106),(1.226,.038,.197),EBONY,.018)
box((0,-3.91,3.106),(.813,.014,.154),IVORY,.009)
for i,glyph in enumerate(['111101111101111','010110010010111','000000111000000','111001111100111','111001001001001']):
    for j,bit in enumerate(glyph):
        if bit=='1':
            box((-.258+.129*i+.036*(j%3-1),-3.922,3.106+.026*(2-j//3)),(.032,.011,.026),EBONY)
# instrument soft hood leather seam and center vents
for i in range(42):
    x=-1.041+i*.05
    box((x,2.989,1.957),(.03,.008,.004),LEATHER,.001)
for j in range(3):
    x=-.58+(j-1)*.197
    band((x,3.011,1.929),(0,-1,0),.008,.079,.087,BRIGHT,36)
    for i in range(33):
        a=i*.147-.61
        disk((x+.068*cos(a),2.996,1.929+.068*sin(a)),(0,-1,0),.0017,.005,STOP if i<5 else IVORY,6)
    box((x,2.996,1.9),(.055,.013,.019),GLASS,.002)
    disk((x,2.989,1.929),(0,-1,0),.009,.008,PEWTER,16)
for x in [-.144,.221]:
    for z in [1.751,1.82,1.873]:
        disk((x,2.953,z),(0,-1,0),.022,.034,METAL)
        disk((x,2.931,z),(0,-1,0),.014,.014,MATTE)
for x in [.09,-1.05]:
    box((x,3.085,2.004),(.14,.128,.086),EBONY,.015)
    box((x,3.009,2.006),(.087,.036,.018),GOLD,.004)

# Raised analog navigation pod and roll-chart panel visible through the driver's right shoulder.
def rod(a,b,r,c,n=12):
    a,b=Vector(a),Vector(b)
    disk((a+b)*.5,b-a,r,(b-a).length+.002,c,n)
def pipe(path,r,c):
    for a,b in zip(path,path[1:]):rod(a,b,r,c)
Z=(0,0,1); Y=(0,-1,0)
disk((-.156,3.159,1.986),Z,.093,.027,MATTE,28)
disk((-.156,3.159,2.025),Z,.052,.059,DARK)
lathe((-.156,3.131,2.079),Y,[(-.078,.057),(-.041,.083),(.044,.083),(.054,.077)],MATTE,32)
disk((-.156,3.073,2.079),Y,.066,.01,GLASS,32)
band((-.156,3.073,2.079),Y,.002,.067,.072,PEWTER)
for i in range(24):
    a=i*pi/12
    x,z=sin(a),cos(a)
    r=.043 if i%6==0 else .052
    beam((-.156+r*x,3.065,2.079+r*z),(-.156+.061*x,3.065,2.079+.061*z),.004,STOP if i==0 else LIGHT)
for sign,c in [(1,STOP),(-1,IVORY)]:
    prism([(-.166,3.059,2.077),(-.146,3.059,2.081),(-.156+.015*sign,3.059,2.079-.045*sign)],(0,.003,0),c)
disk((-.156,3.056,2.079),Y,.007,.004,BRIGHT)
# laminate route panel, colored linework and waypoint studs
box((.037,2.922,1.813),(.302,.009,.164),CLOTH,.004)
for k in range(7):box((-.102+.045*k,2.916,1.813),(.0015,.002,.147),PACK)
for k in range(4):box((.037,2.916,1.75+.04*k),(.294,.002,.0015),PACK)
path=[(-.1,2.909,1.766),(-.051,2.909,1.78),(-.031,2.909,1.823),(.024,2.909,1.804),(.097,2.909,1.858),(.167,2.909,1.873)]
pipe(path,.003,IVORY)
for p in path[::2]:disk(p,Y,.008,.009,GOLD,10)
pipe([(-.005,2.912,1.89),(.013,2.912,1.828),(-.01,2.912,1.765),(.041,2.912,1.737)],.005,GLEAM)
# radio handpiece and curly cord on dash
box((-.301,2.966,1.771),(.093,.066,.144),EBONY,.012)
for k in range(6):box((-.301,2.93,1.765+k*.011),(.069,.011,.0045),METAL)
box((-.346,2.959,1.755),(.019,.04,.053),STOP,.003)
pipe([(-.301+.011*sin(i*pi/3),2.943+.011*cos(i*pi/3),1.711-.0022*i) for i in range(64)],.0045,TIRE)
pipe([(-.301,2.932,1.572),(-.293,2.936,1.546),(-.258,2.961,1.541),(-.193,3.014,1.638)],.006,TIRE)
# directional stalks, demister, cup-and-collar
for s in [-1,1]:
    rod((-.58,3.08,1.811),(-.58+s*.244,2.977,1.886),.014,EBONY)
    rod((-.58+s*.20,2.997,1.872),(-.58+s*.269,2.967,1.895),.026,MATTE)
    for i in range(9):
        box((.62*s+.05*i*s,3.328,1.976),(.028,.099,.009),EBONY)
    # external tubular grille protection, headlight hoops
    pipe([(s*.724,3.844,.82),(s*.724,3.909,1.611),(s*.601,3.90,1.763),(s*.53,3.89,1.786)],.039,MATTE)
    pipe([(s*.724,3.91,1.167),(s*1.181,3.90,1.167),(s*1.24,3.843,1.268),(s*1.24,3.819,1.689),(s*.724,3.909,1.689)],.024,DARK)
    for j in range(4):
        x=s*(.778+j*.123)
        rod((x,3.901,1.167),(x,3.901,1.689),.009,MATTE)
    # tow clevis
    box((s*.391,3.906,.862),(.119,.058,.101),EBONY,.009)
    band((s*.391,3.941,.815),(0,1,0),0,.043,.061,STOP,20)
    disk((s*.391,3.936,.867),(1,0,0),.019,.146,PEWTER,10)
    # roof strapped rolls and raised lamp housings
    disk((s*.853,-1.72,3.489),(1,0,0),.142,.52,PACK,22)
    for j in [-1,1]:
        disk((s*.853+j*.159,-1.72,3.489),(1,0,0),.148,.036,LEATHER,22)
        box((s*.853+j*.159,-1.853,3.535),(.055,.034,.061),METAL,.003)
    disk((s*1.116,-1.72,3.489),(1,0,0),.113,.008,CLOTH,22)
    for y in [-3.54,-.96]:
        box((s*1.21,y,3.56),(.113,.213,.145),TIRE,.014)
        box((s*1.27,y,3.56),(.014,.16,.089),LIGHT,.003)
    for y in [-3.51,-2.6,-1.9,-1.05]:
        for z in [1.385,1.598]:
            disk((s*1.379,y,z),(1,0,0),.014,.028,PEWTER,6)
rod((-.55,3.89,1.786),(.55,3.89,1.786),.039,MATTE)
rod((-.72,3.91,1.064),(.72,3.91,1.064),.031,MATTE)
# raised air intake/cleaner aligned to passenger pillar
pipe([(1.268,3.272,1.237),(1.39,3.263,1.454),(1.39,3.229,1.813),(1.355,2.975,2.71),(1.334,2.789,3.04)],.062,EBONY)
for z in [1.505,1.579,1.653,1.727]:disk((1.39,3.251,z),Z,.073,.029,DARK)
disk((1.332,2.785,3.082),Z,.111,.099,MATTE,20)
lathe((1.332,2.785,3.119),Z,[(0,.122),(.047,.12),(.066,.071)],METAL,24)
for i in range(8):
    a=i*pi/4
    rod((1.332+.111*cos(a),2.785+.111*sin(a),3.04),(1.332+.111*cos(a),2.785+.111*sin(a),3.12),.006,DARK)
# Central transfer case, driveshaft, ribbed final drives, leaf springs and twin dampers
rod((0,-2.47,.506),(0,2.47,.506),.056,DARK)
box((0,.43,.608),(.56,.843,.337),MATTE,.036)
for j in range(7):box((0,.13+j*.094,.437),(.509,.045,.043),METAL,.005)
for axle in (-2.47,2.47):
    lathe((0,axle,.518),(1,0,0),[(-.33,.113),(-.217,.124),(-.143,.192),(0,.206),(.16,.189),(.248,.102),(.34,.103)],MATTE,24)
    for a in [-1,1]:
        for i in range(4):
            disk((a*(.151+.032*i),axle,.518),(1,0,0),.191-i*.018,.016,METAL,16)
        x=.791*a
        for i in range(4):
            extent=.704-i*.102
            pts=[(x,axle+extent*j/4,.393-.022*i+.185*(extent*j/4)**2) for j in range(-4,5)]
            for p1,p2 in zip(pts,pts[1:]):beam(p1,p2,.069,TREAD if i%2 else METAL,0,.022)
        for t in (-1,1):
            box((x,axle+.135*t,.466),(.116,.033,.312),MATTE,.003)
            disk((x,axle+.135*t,.307),Z,.031,.019,PEWTER,6)
            bottom=(x,axle+.296*t,.401)
            top=(x,axle+.604*t,.803)
            rod(bottom,top,.024,BRIGHT)
            rod(bottom,(x,axle+.452*t,.621),.045,TERRA)
            disk(bottom,(1,0,0),.041,.082,DARK,12)
        # side fender protective band and fasteners
        for j in range(5):
            box((a*1.119,axle-.662,.314+.04*j),(.371,.018,.014),TREAD)
        box((a*1.119,axle-.662,.258),(.4,.022,.048),PEWTER,.004)
    for t in (-1,1):
        disk((0,axle+.255*t,.506),Y,.097,.053,PEWTER,12)
# Abbreviated service ladder, driver's side only, no infringement of the side entrance
for y in (-.563,.139):
    pipe([(-1.318,y,1.142),(-1.431,y,1.142),(-1.431,y,3.256),(-1.332,y,3.41),(-1.211,y,3.41)],.021,METAL)
    for zz in (1.142,1.968,2.986):
        rod((-1.329,y,zz),(-1.428,y,zz),.027,EBONY)
        disk((-1.448,y,zz),(1,0,0),.012,.014,BRIGHT,6)
for j in range(8):
    z=1.165+j*.274
    rod((-1.431,-.563,z),(-1.431,.139,z),.024,PEWTER)
    rod((-1.431,-.421,z),(-1.431,-.003,z),.026,GOLD if j in (0,7) else TREAD)
# twin recovery boards, cross cleats and retaining loops on the front roof behind the turret
for s in (-1,1):
    x=s*.866
    box((x,1.867,3.031),(.342,1.77,.085),TERRA,.019)
    box((x,1.867,3.08),(.305,1.73,.046),SUN,.012)
    for j in range(16):
        y=1.124+j*.1
        for i in range(3):
            disk((x+.098*(i-1),y,3.113),Z,.022,.039,MATTE,6)
    for y in [1.377,2.423]:
        box((x,y,3.158),(.437,.069,.038),EBONY,.003)
        for side in [-1,1]:
            box((x+side*.20,y,3.061),(.04,.069,.213),DARK,.006)
            disk((x+side*.20,y,3.187),Z,.018,.018,PEWTER,6)
# passenger grab bar, radio receiver and punched speaker grilles
pipe([(.435,2.986,1.917),(.435,2.872,1.919),(.492,2.834,1.919),(.906,2.834,1.919),(.959,2.872,1.919),(.959,2.986,1.917)],.017,GOLD)
rod((.501,2.834,1.919),(.889,2.834,1.919),.024,TREAD)
for i in range(8):
    disk((.533+i*.045,2.834,1.919),(1,0,0),.0245,.007,MATTE,16)
box((-.118,3.093,2.654),(.551,.221,.079),MATTE,.011)
box((-.145,2.976,2.657),(.298,.02,.053),GLASS,.004)
for j in range(9):
    box((-.265+j*.021,2.964,2.659),(.012,.005,.009+.003*j),GOLD if j<6 else STOP)
for j in range(2):
    disk((.037+j*.067,2.981,2.656),Y,.028,.036,DARK,20)
    disk((.037+j*.067,2.958,2.656),Y,.022,.02,METAL,20)
for s in [-1,1]:
    # rolled weather seals, inner door armrests and triangular quarter-window frames
    box((s*1.173,2.447,1.707),(.127,.634,.092),TREAD,.016)
    rod((s*1.147,2.293,1.773),(s*1.147,2.623,1.773),.021,METAL)
    for y in [2.293,2.623]:
        rod((s*1.148,y,1.733),(s*1.147,y,1.779),.016,MATTE)
    for j in range(4):
        box((s*1.131,2.705-.044*j,1.754),(.057,.027,.016),DARK,.003)
    box((s*1.186,1.832,2.337),(.056,.008,.738),TIRE)
    # low toe board
    for j in range(7): box((s*.606,2.742+j*.046,1.024),(.518,.029,.03),TIRE)
for i,x in enumerate([-.752,-.586,-.432]):
    beam((x,3.066,1.427),(x,2.892,1.11),.034,PEWTER)
    box((x,2.885,1.128),(.103,.059,.164),MATTE,.008)
    for j in range(5):box((x,2.853,1.073+.028*j),(.083,.012,.01),TREAD)
models.append(end())
b.ops.object.select_all(action='DESELECT')
for obj in models:obj.select_set(True)
b.context.view_layer.objects.active=models[-1]
b.ops.export_scene.fbx(filepath=str(base/'Assets/Resources/Models/Car.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_space_transform=True,add_leaf_bones=False,bake_anim=False)
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(base/'Art/Expedition.blend'))
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(base/'Assets/Resources/Models/Car.fbx'))
for o in b.context.selected_objects:print(o.name, o.location, o.dimensions)



