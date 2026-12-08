"""Blender 4.4: build the standalone animated factory; never edits Unity assets.
Run: blender -b --python Tools/Art/build_snowman_factory.py -- <project root>
"""
import bpy, math, json, struct, sys, hashlib, re
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi, sqrt

ROOT = Path(sys.argv[sys.argv.index('--')+1])
OUT = ROOT/'ArtSource/SnowmanFactory'
OUT.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 32
scene.render.resolution_x = 1400; scene.render.resolution_y = 1200
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
scene.render.fps = 30; scene.frame_start = 1; scene.frame_end = 241
scene.world.color = (.28,.28,.28)
scene.view_settings.view_transform = 'AgX'

def mat(name, color, metal=0, rough=.55):
    m=bpy.data.materials.new(name); m.diffuse_color=(*color,1); m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF'); p.inputs['Base Color'].default_value=(*color,1)
    p.inputs['Metallic'].default_value=metal; p.inputs['Roughness'].default_value=rough
    return m
cream=mat('Warm ivory enamel',(.71,.53,.29),.12)
red=mat('Oxblood red enamel',(.38,.035,.022),.12)
green=mat('Forest green enamel',(.075,.16,.085),.12)
brass=mat('Aged brass',(.59,.32,.085),.7,.32)
steel=mat('Brushed piston steel',(.36,.42,.43),.8,.3)
rubber=mat('Charcoal conveyor rubber',(.035,.042,.04),0,.85)
snow=mat('Fresh snow',(.92,.96,1),0,.8)
stone=mat('Sandstone foundation',(.46,.40,.31))
dark=mat('Dark chamber interior',(.065,.052,.032),.1,.8)
orange=mat('Carrot orange',(.9,.19,.015))
leaf=mat('Carrot leaves',(.12,.29,.035))
parts=[]
def finish(o,name,material,parent=None,bevel=0):
    o.name=name
    if material:o.data.materials.append(material)
    if parent:o.parent=parent
    if bevel:
        b=o.modifiers.new('Soft cast edges','BEVEL'); b.width=bevel; b.segments=3
        bpy.context.view_layer.objects.active=o
        bpy.ops.object.modifier_apply(modifier=b.name)
    if o.type=='MESH':
        for p in o.data.polygons:p.use_smooth=True
        n=o.modifiers.new('Weighted corner normals','WEIGHTED_NORMAL'); n.keep_sharp=True
    parts.append(o);return o
def empty(name,pos=(0,0,0),parent=None):
    o=bpy.data.objects.new(name,None);scene.collection.objects.link(o);o.location=pos;o.parent=parent;parts.append(o);return o
root=empty('SnowmanFactory')
def box(name,pos,size,material,parent=root,bevel=.06):
    bpy.ops.mesh.primitive_cube_add(size=1,location=pos);o=bpy.context.object
    o.scale=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,name,material,parent,bevel)
def sphere(name,pos,size,material,parent=root):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,location=pos)
    o=bpy.context.object;o.scale=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,name,material,parent)
def cyl(name,pos,r,depth,material,parent=root,axis='Z',verts=32):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=pos)
    o=bpy.context.object
    if axis=='Y':o.rotation_euler.x=pi/2
    if axis=='X':o.rotation_euler.y=pi/2
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return finish(o,name,material,parent,.025)
def rod(name,a,b,r,material,parent=root):
    a,b=Vector(a),Vector(b);o=cyl(name,(a+b)/2,r,(b-a).length,material,parent)
    o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
def torus(name,pos,major,minor,material,parent=root,axis='Z'):
    bpy.ops.mesh.primitive_torus_add(major_segments=48,minor_segments=8,location=pos,major_radius=major,minor_radius=minor)
    o=bpy.context.object
    if axis=='Y':o.rotation_euler.x=pi/2
    return finish(o,name,material,parent)
def mesh(name,verts,faces,material,parent=root):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    return linkmesh(name,m,material,parent)
def linkmesh(name,m,material,parent):
    o=bpy.data.objects.new(name,m);scene.collection.objects.link(o);return finish(o,name,material,parent)
def lathe(name,pos,profile,material,parent=root,n=48):
    vs=[(pos[0]+r*cos(i*2*pi/n),pos[1]+r*sin(i*2*pi/n),pos[2]+z) for z,r in profile for i in range(n)]
    fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(profile)-1) for i in range(n)]
    return mesh(name,vs,fs,material,parent)
def pipe(name,points,r,material,parent=root):
    c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.bevel_depth=r;c.bevel_resolution=3;c.resolution_u=12
    s=c.splines.new('BEZIER');s.bezier_points.add(len(points)-1)
    for p,v in zip(s.bezier_points,points):p.co=v;p.handle_left_type='AUTO';p.handle_right_type='AUTO'
    o=bpy.data.objects.new(name,c);scene.collection.objects.link(o);o.parent=parent;o.data.materials.append(material)
    bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.convert(target='MESH');o.select_set(False);parts.append(o);return o

# Foundation, raised work floor and visible feet.
box('One-piece foundation',(0,-.3,.16),(8.7,5.9,.32),stone,bevel=.16)
for x in (-3.7,3.7):
    for y in (-2.5,1.9):
        box('Green cast foot',(x,y,.4),(.75,.65,.27),green)
        box('Red foot cap',(x,y,.57),(.85,.72,.13),red)
box('Chamber plinth',(0,0,.6),(3.1,2.7,.55),green)
box('Chamber interior rear',(0,.99,2.15),(2.6,.22,2.8),dark)
box('Chamber floor',(0,-.05,.87),(2.65,2.4,.14),steel)
for x in (-1.39,1.39):
    box('Enamel chamber side',(x,.1,2.17),(.3,2.3,2.82),cream,bevel=.13)
    box('Door jamb brass',(x,-1.13,2.2),(.16,.15,2.9),brass)
box('Enamel arch header',(0,0,3.62),(3.1,2.6,.43),cream,bevel=.18)
sphere('Domed pressure vessel roof',(0,.08,3.75),(1.54,1.28,.48),cream)
torus('Roof brass flange',(0,.08,3.74),1.3,.065,brass)
for i in range(13):
    a=2*pi*i/13
    sphere('Roof rivet',(1.42*cos(a),.08+1.14*sin(a),3.87),(.065,.065,.065),brass)
for side in (-1,1):
    hinge=empty('Door_L_Hinge' if side<0 else 'Door_R_Hinge',(side*1.31,-1.26,2.2),root)
    cx=-side*.64
    box('Red hinged door',(cx,0,0),(1.25,.15,2.65),red,hinge,.14)
    box('Door inset panel',(cx,-.09,0),(1.03,.05,2.39),red,hinge,.1)
    for z in (-.88,.88):cyl('Brass hinge barrel',(0,0,z),.09,.3,brass,hinge)
    rod('Brass pull handle',(cx-side*.37,-.21,-.12),(cx-side*.37,-.21,.18),.045,brass,hinge)
    for z in (-1.11,1.11):
        for xx in (cx-.43,cx+.43):sphere('Door rivet',(xx,-.13,z),(.045,.03,.045),brass,hinge)

# Exposed press gantry. Piston and platen are one animation root.
for x in (-.83,.83):
    cyl('Polished press guide',(x,.06,5.37),.105,3.4,steel)
    cyl('Guide collar',(x,.06,3.93),.17,.2,brass)
crosshead=box('Green press crosshead',(0,.06,7.21),(2.18,.63,.36),green)
# A true through-bore clears the red .23-radius piston; the raised bridge
# also clears the wide slide underneath at the top of the stroke.
bpy.ops.mesh.primitive_cylinder_add(vertices=48,radius=.27,depth=1,location=crosshead.location)
cutter=bpy.context.object
bore=crosshead.modifiers.new('Piston through-bore','BOOLEAN')
bore.operation='DIFFERENCE';bore.solver='EXACT';bore.object=cutter
bpy.context.view_layer.objects.active=crosshead
bpy.ops.object.modifier_move_up(modifier=bore.name)
bpy.ops.object.modifier_apply(modifier=bore.name)
bpy.data.objects.remove(cutter,do_unlink=True)
for x in (-.82,.82):cyl('Crosshead bolt',(x,.06,7.45),.12,.14,brass)
ram=empty('Press_Ram',(0,.06,4.65),root)
cyl('Red ram cylinder',(0,0,1.72),.23,1.0,red,ram)
cyl('Steel ram shaft',(0,0,1.01),.13,.65,steel,ram)
# At both stroke extremes this long cylinder straddles the cream roof:
# bottom 1.25..3.25, top 4.35..6.35, roof bounds 3.27..4.23.
cyl('Compression platen',(0,0,-.65),.82,3.1,steel,ram)
box('Ram cross slide',(0,0,1.44),(1.95,.35,.23),red,ram)

hopper_start=len(parts)
# Left snow hopper: open double-walled bowl, visible snow and brass feed pipe.
for x in (-3.55,-2.55):box('Hopper support',(x,.5,2.17),(.18,.25,3.7),green)
lathe('Open snow hopper',(-3.05,.45,3.8),[(0,.27),(.12,.42),(.3,.69),(.65,.98),(1.12,1.12),(1.2,1.12),(1.2,1.02),(.68,.88),(.33,.58),(.15,.25),(0,.27)],cream)
torus('Hopper red rim',(-3.05,.45,5),1.075,.1,red)
cyl('Hopper neck',(-3.05,.45,3.67),.25,.35,brass)
pipe('Sweeping snow feed',[(-3.05,.45,3.7),(-3.05,.45,3.3),(-2.4,.45,3.2),(-1.55,.45,3.3)],.19,brass)
for i in range(15):
    a=i*2.399;r=.71*sqrt((i+.5)/15)
    sphere('Hopper snow',(-3.05+r*cos(a),.45+r*sin(a),4.98+.28*(1-r)),(.36,.33,.29),snow)
for i in range(10):
    a=2*pi*i/10;sphere('Hopper rivet',(-3.05+1.07*cos(a),.45+1.07*sin(a),4.75),(.055,.055,.055),brass)

# Move the intact hopper back to clear the upright drive and its upper cover.
for o in parts[hopper_start:]:
    o.location.y+=.55

# Wheel lies in the X/Z plane. The crank pin is deliberately eccentric.
wheel_center=Vector((-3.08,.25,2.1));radius=.48;rod_length=1.35
drive_depth=wheel_center.y-.89
for x in (-3.08,):
    box('Wheel pedestal',(x,.54,1.02),(.45,.65,1.4),green)
    box('Wheel pedestal foot',(x,.54,.51),(1.15,.85,.25),green)
    cyl('Stationary axle bearing',(x,.55,2.1),.24,.9,brass,axis='Y')
wheel=empty('Flywheel_Axle',wheel_center,root)
torus('Flywheel red rim',(0,0,0),1.23,.16,red,wheel,'Y')
torus('Flywheel brass rim',(0,-.12,0),1.23,.045,brass,wheel,'Y')
cyl('Flywheel hub',(0,0,0),.27,.38,red,wheel,'Y')
for i in range(6):
    a=2*pi*i/6
    o=box('Flywheel spoke',(.65*cos(a),0,.65*sin(a)),(1.02,.2,.17),red,wheel,.045);o.rotation_euler.y=-a
pin=cyl('Eccentric crank pin',(.48,-.62,0),.115,1.06,brass,wheel,'Y')
pin['eccentric_radius_m']=radius
cyl('Fixed axle cap',tuple(wheel_center+Vector((0,-.33,0))),.18,.14,brass,axis='Y')
slider=empty('Vertical_Slider',(-3.08,drive_depth,3.45),root)
box('Brass sliding block',(0,0,0),(.4,.28,.4),brass,slider)
for z in (2.7,4.23):box('Upright guide mounting bracket',(-2.37,-.29,z),(2.05,.3,.16),green)
for x in (-3.39,-2.77):rod('Vertical guide rail',(x,drive_depth,2.64),(x,drive_depth,4.25),.055,steel)
rodpivot=empty('Connecting_Rod_Pivot',(-2.6,drive_depth,2.1),root)
box('Connecting rod beam',(rod_length/2,0,0),(rod_length,.14,.15),brass,rodpivot,.055)
for x in (0,rod_length):cyl('Rod big end',(x,0,0),.16,.19,brass,rodpivot,'Y')

# Conveyor with roller pivots; ribbed belt is rigid, drive rollers animate.
box('Conveyor dark belt',(0,-2.21,.88),(2.52,3.05,.18),rubber)
rollers=[]
for j,y in enumerate((-3.68,-3.05,-2.4,-1.75,-1.1)):
    r=empty('Conveyor_Roller_%02d'%j,(0,y,.77),root);rollers.append(r)
    cyl('Rubber roller',(0,0,0),.24,2.5,rubber,r,'X')
    for x in (-1.31,1.31):cyl('Brass roller end',(x,0,0),.17,.1,brass,r,'X')
for x in (-1.4,1.4):
    box('Conveyor side rail',(x,-2.37,.66),(.15,3.3,.37),green)
    for y in (-3.65,-1.15):box('Conveyor foot',(x,y,.42),(.35,.4,.39),red)
for j in range(15):box('Belt raised tread',(0,-3.58+j*.17,.984),(2.4,.025,.018),rubber,bevel=.006)

# Actual game mesh: use its evaluated source-pose and EXACT Unity hat split.
src=ROOT/'Assets/Characters/TopHatSnowman/Source'
raw=(src/'TopHatSnowman.rigdata').read_bytes()
magic,nv,ni,nn,nj,mn=struct.unpack_from('<6i',raw)
assert magic==0x44574152
uv=[struct.unpack_from('<2f',raw,24+i*64+24) for i in range(nv)]
indices=struct.unpack_from('<%di'%ni,raw,24+nv*64)
rest=list(struct.iter_unpack('<3f',(src/'TopHatSnowman.restpose').read_bytes()))
assert len(rest)==nv
texture=bpy.data.images.load(str(src/'TopHatSnowman-BaseColor.png'));texture.pack()
texpixels=list(texture.pixels);tw,th=texture.size
def is_skin(i):
    u,v=uv[i];xx=int((u%1)*(tw-1));yy=int((v%1)*(th-1));k=4*(yy*tw+xx)
    r,g,b=texpixels[k:k+3];return r>.4 and g>.4 and b>.4 and r>b*.9
skin=[is_skin(i) for i in range(nv)]
up=Vector((0,cos(math.radians(12.2)),-sin(math.radians(12.2))))
# Read the already-authored Unity split to avoid texture-sampling edge differences.
authored=(ROOT/'Assets/Characters/TopHatSnowman/TopHatSnowmanMesh.asset').read_text()
ib=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-fA-F]+)',authored).group(1))
bodyids=list(struct.iter_unpack('<3I',ib));bodyset=set(bodyids)
bodyfaces=[];hatfaces=[]
for k in range(0,ni,3):
    ids=indices[k:k+3];c=sum((Vector(rest[i]) for i in ids),Vector())/3;p=c.dot(up)
    hat=tuple(ids) not in bodyset
    (hatfaces if hat else bodyfaces).append(tuple(ids))
assert 1000<len(hatfaces)*3<ni/2
snowmat=mat('Original game snowman texture',(1,1,1))
nodes=snowmat.node_tree.nodes;links=snowmat.node_tree.links;bs=nodes.get('Principled BSDF')
tn=nodes.new('ShaderNodeTexImage');tn.image=texture;links.new(tn.outputs['Color'],bs.inputs['Base Color'])
mr=bpy.data.images.load(str(src/'TopHatSnowman-MetallicRoughness.png'));mr.colorspace_settings.name='Non-Color';mr.pack()
mt=nodes.new('ShaderNodeTexImage');mt.image=mr;sep=nodes.new('ShaderNodeSeparateColor');links.new(mt.outputs['Color'],sep.inputs['Color'])
links.new(sep.outputs['Green'],bs.inputs['Roughness']);links.new(sep.outputs['Blue'],bs.inputs['Metallic'])
lo=[min(p[i] for p in rest) for i in range(3)];hi=[max(p[i] for p in rest) for i in range(3)]
s=2.45/(hi[1]-lo[1]);cx=(lo[0]+hi[0])/2;cz=(lo[2]+hi[2])/2
verts=[((x-cx)*s,-(z-cz)*s,(y-lo[1])*s) for x,y,z in rest]
def sourcepart(name,faces,parent):
    remap={};vs=[];uvs=[];fs=[]
    for face in faces:
        ids=[]
        for i in face:
            if i not in remap:remap[i]=len(vs);vs.append(verts[i]);uvs.append(uv[i])
            ids.append(remap[i])
        fs.append(tuple(reversed(ids))) # Unity reflection -> Blender right handed.
    m=bpy.data.meshes.new(name);m.from_pydata(vs,[],fs);m.update();layer=m.uv_layers.new(name='Source UV')
    for p in m.polygons:
        for l in p.loop_indices:layer.data[l].uv=uvs[m.loops[l].vertex_index]
    return linkmesh(name,m,snowmat,parent)
output=empty('Demo_Snowman_Output',(0,0,.96),root)
body=sourcepart('Game_TopHatSnowman_Body',bodyfaces,output)
hat=sourcepart('Game_TopHatSnowman_Hat',hatfaces,output)
# Upright reusable dispenser hats use inverse of the source's tilted brim plane.
hc=Vector((.025,0,-.025));hc+=up*(.21-hc.dot(up))
hp=Vector(((hc.x-cx)*s,-(hc.z-cz)*s,(hc.y-lo[1])*s))
hatdata=hat.data.copy();hatdata.name='Actual game hat upright - linked dispenser copies'
from mathutils import Matrix
un=Matrix.Rotation(math.radians(12.2),4,'X')
for v in hatdata.vertices:v.co=un.to_3x3()@(v.co-hp)

# A cutaway magazine shows the actual source hats rather than generic cylinders.
stack_x=2.72;stack_y=.32
box('Hat magazine back',(stack_x,stack_y+.49,3.17),(1.75,.13,2.8),cream)
box('Hat magazine base',(stack_x,stack_y,1.8),(1.82,1.25,.22),red)
box('Hat magazine roof',(stack_x,stack_y,4.57),(1.82,1.25,.25),red)
for x in (stack_x-.84,stack_x+.84):
    box('Hat magazine side',(x,stack_y,3.17),(.13,1.15,2.8),cream)
    rod('Magazine brass front rail',(x,stack_y-.63,1.92),(x,stack_y-.63,4.45),.045,brass)
for j in range(3):
    o=bpy.data.objects.new('Dispenser_Game_Hat_%02d'%j,hatdata);scene.collection.objects.link(o);o.parent=root;o.location=(stack_x,stack_y,1.99+j*.83);parts.append(o)
    box('Hat shelf',(stack_x,stack_y,1.92+j*.83),(1.6,1.1,.055),brass,bevel=.015)
pipe('Hat delivery chute',[(stack_x,.3,1.9),(2.3,.3,1.65),(1.55,.3,1.65)],.18,brass)
# Carrot feed sits beside hat stack, with individually modeled carrots.
box('Carrot magazine backing',(1.98,.66,4.37),(.8,.6,.9),green)
for j in range(5):
    x=1.7+(j%3)*.22;y=.3+(j//3)*.21
    bpy.ops.mesh.primitive_cone_add(vertices=16,radius1=.015,radius2=.105,depth=.46,location=(x,y,4.48))
    finish(bpy.context.object,'Magazine carrot',orange,root,.015)
    for dx in (-.04,.04):rod('Carrot green stalk',(x,y,4.7),(x+dx,y,4.92),.025,leaf)
box('Carrot tray front',(1.98,.05,4.28),(.88,.14,.29),cream)
# Lever and pressure gauge.
box('Lever pedestal',(2.68,-2.85,.62),(.6,.7,.75),green)
lever=empty('Operating_Lever',(2.68,-2.85,1.02),root)
rod('Lever handle',(0,0,0),(0,0,.65),.065,brass,lever);sphere('Lever red knob',(0,0,.72),(.18,.18,.18),red,lever)
cyl('Gauge brass housing',(-1.18,-.48,4.08),.25,.16,brass,axis='Y')
cyl('Gauge ivory face',(-1.18,-.58,4.08),.21,.035,cream,axis='Y')
rod('Gauge needle',(-1.18,-.61,4.08),(-1.28,-.61,4.21),.014,red)
for i in range(9):
    a=pi*.15+i*pi*.7/8
    sphere('Gauge tick',(-1.18+.17*cos(a),-.615,4.08+.17*sin(a)),(.014,.008,.014),dark)
for x,y,z,sz in [(-1.1,.2,4.02,.3),(.7,.5,4.06,.35),(2.7,.32,4.73,.4),(-3.65,-1.2,.4,.35),(.9,-3.2,.36,.3)]:
    sphere('Snow resting cap',(x,y,z),(sz,sz*.72,sz*.2),snow)
spawn=empty('Output_Spawn_Point',(0,-4.05,.32),root)
spawn['purpose']='Engine spawn marker; demo output is cosmetic, not an enemy.'

# Bolted rear corner wing and upright side drive, based on the approved sketch.
# Append new geometry so existing source mesh identifiers remain stable.
box('Rear corner housing',(-2.125,1.1,2.1),(1.15,1.0,3.0),cream,bevel=.12)
box('Rear corner plinth',(-2.125,1.1,.6),(1.3,1.1,.35),green)
box('Rear corner cornice',(-2.125,1.1,3.63),(1.3,1.12,.18),red)
for x in (-2.63,-1.65):
    box('Corner mounting strap',(x,.57,2.1),(.12,.065,2.8),brass,root,.015)
    for z in (.85,1.55,2.65,3.35):
        cyl('Corner fixing bolt',(x,.515,z),.065,.075,brass,axis='Y',verts=6)
# Slider shaft enters a real open bushing through the side service deck.
cyl('Upright drive shaft',(0,0,.85),.085,1.6,brass,slider)
# Four deck pieces leave a square aperture, finished with a hollow round liner.
for x in (-3.38,-2.29):
    width=.28 if x<-3 else 1.24
    box('Side service deck',(x,drive_depth,4.23),(width,.66,.12),green,bevel=.025)
for y in (drive_depth-.25,drive_depth+.25):
    box('Bushing deck edge',(-3.08,y,4.23),(.34,.16,.12),green,bevel=.015)
lathe('Open brass shaft bushing',(-3.08,drive_depth,4.16),[(0,.12),(0,.27),(.14,.27),(.14,.12),(0,.12)],brass)
# Hollow square cover accepts the moving shaft without a solid cap in its path.
for x in (-3.27,-2.89):box('Upper drive cover side',(x,drive_depth,5.05),(.12,.48,1.48),green)
for y in (drive_depth-.19,drive_depth+.19):box('Upper drive cover face',(-3.08,y,5.05),(.28,.1,1.48),green)
box('Upper drive cover cap',(-3.08,drive_depth,5.83),(.5,.5,.12),red)
cyl('Upper cover bolt',(-3.08,drive_depth,5.94),.1,.12,brass,verts=6)
for x in (-3.39,-2.77):
    for z in (2.7,4.23):
        box('Rail mounting shoe',(x,-.48,z),(.16,.38,.18),green,bevel=.025)
        cyl('Rail shoe bolt',(x,-.71,z),.052,.07,brass,axis='Y',verts=6)

# Baked rigid-part animation; no constraints, drivers, bones or external files.
left=bpy.data.objects['Door_L_Hinge'];right=bpy.data.objects['Door_R_Hinge']
def smooth(a,b,t):
    t=max(0,min(1,t));return a+(b-a)*t*t*(3-2*t)
errors=[];slide=[];axle_clearances=[]
for frame in range(1,242):
    t=(frame-1)/30;theta=2*pi*t/2
    wheel.rotation_euler.y=-theta;wheel.keyframe_insert('rotation_euler',frame=frame)
    px=wheel_center.x+radius*cos(theta);pz=wheel_center.z+radius*sin(theta)
    sz=pz+sqrt(rod_length**2-(px-wheel_center.x)**2)
    slider.location.z=sz;slider.keyframe_insert('location',frame=frame)
    rodpivot.location=(px,drive_depth,pz);rodpivot.rotation_euler.y=-math.atan2(sz-pz,wheel_center.x-px)
    rodpivot.keyframe_insert('location',frame=frame);rodpivot.keyframe_insert('rotation_euler',frame=frame)
    end=Vector((px,pz))+Vector((rod_length*cos(rodpivot.rotation_euler.y),-rod_length*sin(rodpivot.rotation_euler.y)))
    errors.append((end-Vector((wheel_center.x,sz))).length);slide.append(sz)
    # Rod's thickest section is its .19m big end; compare disjoint depth slabs.
    # These disjoint depth slabs prove clearance even when the rod crosses the
    # axle in a front projection; the eccentric pin also clears the .27m hub.
    axle_clearances.append((wheel_center.y-.33-.14/2)-(rodpivot.location.y+.19/2))
    # Close, compress twice, reveal, eject and reset behind closed doors.
    opening=smooth(0,1,(t-3.4)/.8) if t<6.6 else smooth(1,0,(t-6.6)/.7)
    left.rotation_euler.z=-opening*1.65;right.rotation_euler.z=opening*1.65
    for d in (left,right):d.keyframe_insert('rotation_euler',frame=frame)
    lift=smooth(0,.8,t/.8) if t<.8 else smooth(.8,-1.2,(t-.8)/.7) if t<1.5 else smooth(-1.2,.35,(t-1.5)/.7) if t<2.2 else .35 if t<6.1 else smooth(.35,0,(t-6.1)/1.9)
    ram.location.z=4.65+lift;ram.keyframe_insert('location',frame=frame)
    lever.rotation_euler.x=.28*sin(theta/4);lever.keyframe_insert('rotation_euler',frame=frame)
    for r in rollers:r.rotation_euler.x=theta*1.5;r.keyframe_insert('rotation_euler',frame=frame)
    # The actual hat is separate and seats on the game snowman's head.
    hat.location.z=.65*(1-smooth(0,1,(t-2.5)/.7));hat.keyframe_insert('location',frame=frame)
    visible=1 if .25<t<6.5 else .001
    output.scale=(visible,)*3;output.location.y=-smooth(0,3.25,(t-4.3)/1.8)
    output.keyframe_insert('scale',frame=frame);output.keyframe_insert('location',frame=frame)
for o in parts:
    if o.animation_data and o.animation_data.action:
        for fc in o.animation_data.action.fcurves:
            for kp in fc.keyframe_points:kp.interpolation='LINEAR'
scene.frame_set(142)

# All parts export as a single named cycle, sharing mesh data where applicable.
bpy.ops.object.select_all(action='DESELECT')
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=root
bpy.ops.export_scene.gltf(filepath=str(OUT/'SnowmanFactory.glb'),export_format='GLB',use_selection=True,export_animations=True,export_animation_mode='SCENE',export_frame_range=True,export_force_sampling=True,export_apply=True,export_extras=True,export_cameras=False,export_lights=False)
# Blender 4.4 emits per-object SCENE clips. Combine their already-baked tracks
# into one engine-playable production clip without changing any binary data.
glbpath=OUT/'SnowmanFactory.glb';glb=glbpath.read_bytes();chunks=[];at=12
while at<len(glb):
    size,kind=struct.unpack_from('<II',glb,at);chunks.append((kind,glb[at+8:at+8+size]));at+=8+size
document=json.loads(chunks[0][1]);merged={'name':'ProductionCycle','samplers':[],'channels':[]}
for animation in document['animations']:
    base=len(merged['samplers']);merged['samplers']+=animation['samplers']
    for channel in animation['channels']:channel['sampler']+=base;merged['channels'].append(channel)
document['animations']=[merged]
# Normalize frame-one timestamps to zero, preserving a true eight-second loop.
binary=bytearray(chunks[1][1])
for index in {sampler['input'] for sampler in merged['samplers']}:
    accessor=document['accessors'][index];view=document['bufferViews'][accessor['bufferView']]
    start=view.get('byteOffset',0)+accessor.get('byteOffset',0);stride=view.get('byteStride',4)
    first=struct.unpack_from('<f',binary,start)[0]
    for k in range(accessor['count']):
        at=start+k*stride;value=struct.unpack_from('<f',binary,at)[0]-first;struct.pack_into('<f',binary,at,value)
    accessor['min']=[0];accessor['max']=[8]
chunks[1]=(chunks[1][0],bytes(binary))
encoded=json.dumps(document,separators=(',',':')).encode();encoded+=b' '*((-len(encoded))%4)
chunks[0]=(0x4e4f534a,encoded)
payload=b''.join(struct.pack('<II',len(content),kind)+content for kind,content in chunks)
glbpath.write_bytes(struct.pack('<III',0x46546c67,2,12+len(payload))+payload)

# Studio-only objects are not included in the exported asset.
floor=box('PREVIEW ONLY studio floor',(0,0,-.12),(200,200,.15),mat('Studio backdrop',(.29,.33,.36)),None,.01)
def area(name,pos,power,size):
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.name=name;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((0,0,2))-o.location).to_track_quat('-Z','Y').to_euler()
area('Studio key',(-4,-8,11),1800,8);area('Studio fill',(7,-3,7),1300,7);area('Studio rim',(1,6,10),2200,6)
bpy.ops.object.camera_add(location=(-10,-14,9));cam=bpy.context.object;cam.name='PREVIEW camera';cam.data.type='ORTHO';cam.data.ortho_scale=12
cam.rotation_euler=(Vector((-.4,-.55,2.65))-cam.location).to_track_quat('-Z','Y').to_euler();scene.camera=cam
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'SnowmanFactory.blend'))
for f,name in [(142,'SnowmanFactory-preview.png'),(40,'SnowmanFactory-closed.png')]:
    scene.frame_set(f);scene.render.filepath=str(OUT/name);bpy.ops.render.render(write_still=True)
triangles=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in parts if o.type=='MESH')
report={'source_snowman_sha256':hashlib.sha256((src/'Rigged_mesh.glb').read_bytes()).hexdigest(),'source_triangles':ni//3,'body_triangles':len(bodyfaces),'hat_triangles':len(hatfaces),'machine_including_demo_and_hat_copies_triangles':triangles,'crank_radius_m':radius,'crank_pin_length_m':1.06,'connecting_rod_length_m':rod_length,'slider_axis':'vertical','flywheel_rearward_move_m':1.71,'measured_slider_stroke_m':max(slide)-min(slide),'max_linkage_endpoint_error_m':max(errors),'minimum_rod_to_axle_depth_clearance_m':min(axle_clearances),'minimum_eccentric_pin_to_hub_radial_clearance_m':radius-.115-.27,'cycle_seconds':8,'fps':30,'note':'Standalone art asset. No Unity runtime or scenes changed. Source-pose snowman is a rigid demonstration prop, not the gameplay enemy rig.'}
(OUT/'build-report.json').write_text(json.dumps(report,indent=2))
assert max(errors)<1e-6 and abs(max(slide)-min(slide)-2*radius)<1e-6
assert min(axle_clearances)>.09 and radius-.115-.27>.09
print('FACTORY_BUILD_OK',json.dumps(report))
