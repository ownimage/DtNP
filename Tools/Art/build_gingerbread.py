"""Build the low-poly Christmas helper with Blender 4.4 in background mode.
Run this script, then use Import Christmas Models in Unity. Coordinates are in
Unity model space (Y up, front -Z), height one before prefab scaling.
"""
from pathlib import Path
import json
import math
import random
import struct
import zlib
import bpy
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.geometry import delaunay_2d_cdt

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'Assets/ImportedChristmas/Gingerbread_man/Source'
ART = ROOT / 'ArtSource/Gingerbread'
ART.mkdir(exist_ok=True, parents=True)
rng = random.Random(1709)
pi, sin, cos = math.pi, math.sin, math.cos
V = Vector
X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
# Retain animation paths for the builder, with new joints fitted to the cookie.
bones = [
    ('Hips',-1,0,.295), ('LeftUpLeg',0,.087,.269), ('LeftLeg',1,.158,.148),
    ('RightUpLeg',0,-.087,.269), ('RightLeg',3,-.158,.148),
    ('Spine',0,0,.383), ('LeftForeArm',5,.176,.533), ('LeftHand',6,.304,.632),
    ('RightForeArm',5,-.176,.533), ('RightHand',8,-.304,.632),
    ('Spine1',5,0,.528), ('Neck',10,0,.650), ('Head',11,0,.718)]
names = ['mixamorig:'+b[0] for b in bones]
parents = [b[1] for b in bones]
joints = [V((x,y,0)) for _,_,x,y in bones]
faces = []
points = []
weights = []
# Colours occupy the right-hand swatches in a single texture atlas.
palette = dict(edge='b15720', rim='e58a33', back='c86a25', toast='c36620',
               white='fff9ed', black='07050a', red='cd0314', scarlet='ff3042',
               green='25c32c', lime='74e52d', pine='0c9027', yellow='ff9d03',
               honey='ffdd36', shine='ffffff')

def ease(a,b,x):
    t = min(1,max(0,(x-a)/(b-a)))
    return t*t*(3-2*t)

def skin(p):
    x,y,_ = p
    s = abs(x)
    if y < .36:
        hip = 1 if x > 0 else 3
        leg = ease(.345,.213,y) * ease(0,.075,s)
        knee = ease(.21,.105,y)
        return {0:1-leg,hip:leg*(1-knee),hip+1:leg*knee}
    # Follow the diagonal notches below the cheeks so raised arms never grab the head.
    if y > .64 and s < .129 + .87*(y-.646):
        neck = ease(.632,.674,y)
        head = ease(.657,.711,y)
        return {10:1-neck,11:neck*(1-head),12:neck*head}
    arm = ease(.108,.247,s+.24*(y-.56))*ease(.387,.492,y) * (1-ease(.644,.703,y)*(1-ease(.138,.225,s)))
    wrist = ease(.249,.327,s)
    i = 6 if x > 0 else 8
    chest = ease(.397,.516,y)
    return {5:(1-chest)*(1-arm),10:chest*(1-arm),i:arm*(1-wrist),i+1:arm*wrist}

def vertex(p, owner=None):
    p = V(p)
    w = skin(p) if owner is None else ({owner:1} if isinstance(owner,int) else owner)
    w = {i:q for i,q in w.items() if q>1e-6}
    points.append(p)
    weights.append({i:q/sum(w.values()) for i,q in w.items()})
    return len(points)-1

def tri(a,b,c,colour,out):
    n = (points[b]-points[a]).cross(points[c]-points[a])
    assert n.length > 1e-10
    if n.dot(out)<0:
        b,c = c,b
    faces.append(((a,b,c),colour))

def quad(a,b,c,d,colour,out):
    tri(a,b,c,colour,out)
    tri(a,c,d,colour,out)

# One continuous cookie outline. Mirror the right half from crown to crotch.
half = [(0,1),(.051,.992),(.096,.974),(.139,.945),(.172,.902),(.19,.856),
        (.194,.812),(.186,.768),(.164,.724),(.132,.69),(.124,.672),(.135,.658),
        (.162,.667),(.226,.696),(.283,.723),(.319,.727),(.352,.714),(.38,.687),
        (.395,.65),(.398,.615),(.385,.579),(.361,.552),(.328,.534),(.268,.505),
        (.21,.477),(.182,.454),(.17,.424),(.171,.388),(.18,.345),(.201,.306),
        (.238,.255),(.269,.212),(.306,.208),(.343,.197),(.374,.174),(.39,.14),
        (.391,.106),(.375,.077),(.343,.048),(.304,.024),(.253,.004),(.215,0),
        (.18,.012),(.154,.035),(.124,.077),(.088,.126),(.045,.179),(.022,.193),(0,.197)]
outline = [V(p) for p in half + [(-x,y) for x,y in half[-2:0:-1]]]

def inset(poly, distance):
    result = []
    for i,p in enumerate(poly):
        u = (p-poly[i-1]).normalized()
        v = (poly[(i+1)%len(poly)]-p).normalized()
        n = V((u.y+v.y,-u.x-v.x))/(1+u.dot(v))
        result.append(p+n*distance)
    return result

def cap(poly,z,colour,grid):
    # Interior triangles carry smoothly blended skin weights across the joints.
    samples = list(poly)
    if grid:
        for j in range(1,27):
            for i in range(-10,11):
                p = V((i*.038+rng.uniform(-.006,.006),j*.037+rng.uniform(-.005,.005)))
                if min((a-p).length for a in poly) > .021:
                    samples.append(p)
    verts,_,tris,*_ = delaunay_2d_cdt(samples,[],[list(range(len(poly)))],2,1e-6)
    used = {}
    for face in tris:
        for i in face:
            if i not in used:
                used[i] = vertex((*verts[i],z))
        tri(*(used[i] for i in face),colour,Z*z)

def biscuit(poly,detail=True):
    rings = [(.021,-.073),(.005,-.059),(0,-.04),(0,.040),(.006,.059),(.021,.073)] if detail else [(0,-.07),(0,.07)]
    rows = []
    for d,z in rings:
        boundary = inset(poly,d)
        rows.append([vertex((*p,z)) for p in boundary])
    for j,(a,b) in enumerate(zip(rows,rows[1:])):
        for i,p in enumerate(poly):
            u = p-poly[i-1]
            colour = ['rim','toast','edge','toast','rim'][j]
            quad(a[i-1],a[i],b[i],b[i-1],colour,V((-u.y,u.x,0)))
    cap(inset(poly,rings[0][0]),rings[0][1],'cookie',detail)
    cap(inset(poly,rings[-1][0]),rings[-1][1],'back',detail)

def dome(origin,radii,colour,owner,segments=10,steps=4,facets=None):
    o = V(origin)
    rx,ry,rz = radii
    rows = []
    for j in range(steps):
        a = j*pi/(2*steps)
        row = []
        for i in range(segments):
            t = (i+.35*(j%2))*2*pi/segments
            row.append(vertex(o+V((rx*cos(t)*cos(a),ry*sin(t)*cos(a),-rz*sin(a))),owner))
        rows.append(row)
    tip = vertex(o-Z*rz,owner)
    for j,row in enumerate(rows):
        for i in range(segments):
            shade = rng.choice(facets) if facets else colour
            if j==steps-1:
                tri(row[i-1],row[i],tip,shade,-Z)
            else:
                r = rows[j+1]
                quad(row[i-1],row[i],r[i],r[i-1],shade,-Z)
    # The base of a dome is embedded in its backing surface.

def pipe(path,r,colour,owner):
    pts = [V(p) for p in path]
    rings = []
    for j,p in enumerate(pts):
        t = (pts[min(j+1,len(pts)-1)]-pts[max(0,j-1)]).normalized()
        n = Z.cross(t).normalized()
        row = [vertex(p+r*(n*cos(k*pi/4)+Z*sin(k*pi/4)),owner) for k in range(8)]
        if rings:
            prev = rings[-1]
            for k in range(8):
                normal = points[row[k]]+points[row[k-1]]-2*p
                quad(prev[k-1],prev[k],row[k],row[k-1],colour,normal)
        rings.append(row)
    for p in [pts[0],pts[-1]]:
        dome(p,(r,r,r),colour,owner,8,3)

def bow(side):
    shape = [(.006,.621),(.08,.661),(.09,.657),(.09,.574),(.082,.57),(.006,.606)]
    back = [vertex((side*x,y,-.071),10) for x,y in shape]
    front = [vertex((side*x,y,-.102),10) for x,y in shape]
    centre = vertex((side*.063,.615,-.119),10)
    for i,(x,y) in enumerate(shape):
        tri(front[i-1],front[i],centre,['green','lime','green','green','pine','green'][i],-Z)
        quad(back[i-1],back[i],front[i],front[i-1],'pine',points[front[i]]+points[front[i-1]]-2*points[centre])

def wave(start,end,owner):
    a,b = V(start),V(end)
    normal = Z.cross(b-a).normalized()
    path = []
    for j in range(29):
        t = j/28
        path.append(a.lerp(b,t)+normal*.009*sin(t*5*pi)-Z*(.073-.007*abs(2*t-1)**8))
    pipe(path,.0105,'white',owner)

def decorate():
    for sign in (-1,1):
        x = .052*sign
        dome((x,.836,-.072),(.024,.032,.018),'black',12,12)
        dome((x-.006,.847,-.088),(.005,.006,.003),'shine',12,8,2)
        pipe([(sign*(.027+.061*t),.885+.016*(1-(2*t-1)**2)+.008*(1-t),-.074)
              for t in np.linspace(0,1,10)],.009,'white',12)
        bow(sign)
        wave((sign*.247,.695,0),(sign*.32,.545,0),7 if sign>0 else 9)
        wave((sign*.144,.092,0),(sign*.263,.202,0),2 if sign>0 else 4)
    pipe([(.078*t,.718+.046*t*t,-.074) for t in np.linspace(-1,1,21)],.012,'red',12)
    dome((0,.615,-.098),(.021,.023,.025),'green',10,8,3)
    for y,col,bright,owner in [(.519,'red','scarlet',10),(.403,'green','lime',5),(.287,'yellow','honey',0)]:
        dome((0,y,-.072),(.051,.051,.047),col,owner,12,4,[col,col,col,bright])
        # Small crystalline sugar flecks sit on the domed sweets.
        for _ in range(13):
            u = rng.uniform(-.68,.65)
            v = rng.uniform(.2,.86)
            if u*u+v*v>.79: continue
            p = V((u*.051,y+v*.051,-.072-.047*math.sqrt(1-u*u-v*v)))
            radius = rng.uniform(.0013,.0027)
            tri(vertex(p-X*radius,owner),vertex(p+X*radius,owner),vertex(p+Y*radius*1.7,owner),'shine',-Z)

def atlas():
    # A single sRGB atlas keeps the cookie and its ornaments in one draw call.
    noise = np.random.default_rng(1225)
    size = 1024
    y,x = np.mgrid[:size,:size]/size
    x = (x-.3125)/.73
    y = (y-.02)/.96
    grain = noise.normal(0,4,x.shape)
    for width,contrast in [(4,2.7),(16,1.5)]:
        grain += noise.normal(0,contrast,(size//width,size//width)).repeat(width,0).repeat(width,1)
    grain += 5*y - 8*x + np.where(noise.random(x.shape)<.022,-19,0)
    # Soft baked contact under the raised details for the distant game camera.
    for y0,r in [(.519,.055),(.403,.055),(.287,.055)]:
        grain -= 42*np.exp(-(x*x+(y-y0+.008)**2)/r**2)
    grain -= 26*np.exp(-(x/.087)**4-((y-.604)/.04)**2)
    rgb = np.clip(np.array([207,103,25])+grain[:,:,None],0,255).astype('uint8')
    for i,hexcode in enumerate(palette.values()):
        left = 640+(i%4)*96
        bottom = (i//4)*256
        rgb[bottom:bottom+256,left:left+96] = list(bytes.fromhex(hexcode))
    def chunk(tag,data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data))
    scan = b''.join(b'\0'+row.tobytes() for row in rgb[::-1])
    (SOURCE/'BaseColor.png').write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',size,size,8,2,0,0,0))
                                       +chunk(b'IDAT',zlib.compress(scan))+chunk(b'IEND',b''))

def uv(p,colour,i):
    if colour=='cookie': return (.3125+p.x*.73,.02+p.y*.96)
    k = list(palette).index(colour)
    return ((688+(k%4)*96)/1024+(-.012,.012,0)[i],(.5+k//4)/4+(-.012,-.012,.012)[i])

def write_mesh(f,skinned,first=0):
    count = (len(faces)-first)*3
    f.write(struct.pack('<ii',count,count))
    for indices,col in faces[first:]:
        a,b,c = [points[i] for i in indices]
        normal = (b-a).cross(c-a).normalized()
        for j,i in enumerate(indices):
            w = sorted(weights[i].items(),key=lambda item:-item[1]) if skinned else []
            assert len(w)<=4
            w += [(0,0)]*(4-len(w))
            f.write(struct.pack('<8f4i4f',*points[i],*normal,*uv(points[i],col,j),*[k for k,_ in w],*[v for _,v in w]))
    f.write(np.arange(count,dtype='<i4').tobytes())

def write_unity():
    with (SOURCE/'Gingerbread_man.christmasdata').open('wb') as f:
        f.write(struct.pack('<iii',0x584D4153,len(names),1))
        for name,parent,p in zip(names,parents,joints):
            f.write(struct.pack('<ii',parent,len(name))+name.encode())
            f.write(struct.pack('<16f',*[x for row in Matrix.Translation(p) for x in row]))
        write_mesh(f,True)
    # Four static silhouette pieces for reuse outside gameplay. The moving
    # builder uses its own controller capsule, and the gallery disables collisions.
    shapes = [half[:11]+[(-x,y) for x,y in half[10:0:-1]],
              half[10:28]+[(-x,y) for x,y in half[27:9:-1]],
              [(0,.388)]+half[27:], [(-x,y) for x,y in half[27:][::-1]]+[(0,.388)]]
    with (SOURCE/'Gingerbread_man.collisiondata').open('wb') as f:
        f.write(struct.pack('<i',len(shapes)))
        for shape in shapes:
            start = len(points)
            count = len(faces)
            biscuit([V(p) for p in shape],False)
            write_mesh(f,False,count)
            del faces[count:]
            del points[start:],weights[start:]

def rotations(t):
    wave = sin(2*pi*t)
    qs = [Quaternion() for _ in bones]
    for side,hip,arm in [(1,1,6),(-1,3,8)]:
        swing = side*wave
        passing = max(0,side*cos(2*pi*t))
        # Rotate the splayed legs inwards before swinging them along the route.
        qs[hip] = Quaternion(X,math.radians(19*swing+11*passing)) @ Quaternion(Z,math.radians(-side*24))
        qs[hip+1] = Quaternion(X,math.radians(-26*passing))
        qs[arm] = Quaternion(X,math.radians(-27*swing)) @ Quaternion(Z,math.radians(-side*61))
    qs[12] = Quaternion(Z,math.radians(3*wave))
    return qs

def walk():
    samples = []
    verts = np.array(points)
    for frame in range(31):
        t = frame/30
        qs = rotations(t)
        pose = []
        coords = np.zeros_like(verts)
        for i,q in enumerate(qs):
            base = Matrix.Translation(joints[i])
            matrix = base @ q.to_matrix().to_4x4() @ base.inverted()
            if parents[i]>=0: matrix = pose[parents[i]] @ matrix
            pose.append(matrix)
            coords += (verts @ np.array(matrix)[:3,:3].T+np.array(matrix)[:3,3])*np.array([w.get(i,0) for w in weights])[:,None]
        # Plant the supporting foot. The other foot rises as its knee bends.
        lift = -coords[:,1].min()
        samples.append(dict(hip=[.012*sin(2*pi*t),joints[0].y+lift,0],
                            rotations=[value for q in qs for value in (q.x,q.y,q.z,q.w)]))
    samples[-1] = samples[0]
    (SOURCE/'Source.json').write_text(json.dumps(dict(bones=names,triangles=len(faces),fps=30,walk=samples),
                                                 separators=(',',':'))+'\n')
    return samples

def blender_model(samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.frame_start,scene.frame_end,scene.render.fps = 1,31,30
    def link(data):
        obj = bpy.data.objects.new(data.name,data)
        scene.collection.objects.link(obj)
        return obj
    # Swap native Y and Z. Reverse the face winding as this changes handedness.
    convert = Matrix(((1,0,0),(0,0,1),(0,1,0)))
    mesh = bpy.data.meshes.new('Gingerbread')
    mesh.from_pydata([convert@v for v in points],[],[indices[::-1] for indices,_ in faces])
    mesh.update()
    actor = link(mesh)
    layer = mesh.uv_layers.new(name='Sugar and spice')
    for i,(indices,col) in enumerate(faces):
        for j,k in enumerate(indices):
            layer.data[i*3+2-j].uv = uv(points[k],col,j)
    mat = bpy.data.materials.new('Baked gingerbread')
    mat.use_nodes = True
    tex = mat.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image = bpy.data.images.load(str(SOURCE/'BaseColor.png'))
    tex.image.pack()
    shader = mat.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Roughness'].default_value = .55
    mat.node_tree.links.new(tex.outputs['Color'],shader.inputs['Base Color'])
    mesh.materials.append(mat)
    arm = bpy.data.armatures.new('Gingerbread rig')
    rig = link(arm)
    actor.parent = rig
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for i,name in enumerate(names):
        bone = arm.edit_bones.new(name)
        bone.head = convert@joints[i]
        target = next((joints[k] for k,parent in enumerate(parents) if parent==i and (k not in (1,3,6,8))),None)
        if target is None:
            target = joints[i]+{2:V((.07,-.12,0)),4:V((-.07,-.12,0)),7:V((.09,.038,0)),9:V((-.09,.038,0))}.get(i,Y*.23)
        bone.tail = convert@target
        if parents[i]>=0: bone.parent = arm.edit_bones[names[parents[i]]]
    bpy.ops.object.mode_set(mode='OBJECT')
    mod = actor.modifiers.new('Cookie rig','ARMATURE')
    mod.object = rig
    for i,name in enumerate(names):
        group = actor.vertex_groups.new(name=name)
        for k,w in enumerate(weights):
            if i in w: group.add([k],w[i],'REPLACE')
    for frame,sample in enumerate(samples,1):
        for i,name in enumerate(names):
            pb = rig.pose.bones[name]
            axes = arm.bones[name].matrix_local.to_3x3()
            x,y,z,w = sample['rotations'][i*4:i*4+4]
            q = Quaternion((w,x,y,z))
            pb.rotation_quaternion = (axes.transposed()@convert@q.to_matrix()@convert@axes).to_quaternion()
            pb.keyframe_insert('rotation_quaternion',frame=frame)
            if i==0:
                pb.location = axes.transposed()@convert@(V(sample['hip'])-joints[0])
                pb.keyframe_insert('location',frame=frame)
    rig.animation_data.action.name = 'GingerbreadWalk'
    scene.frame_set(1)
    return scene,rig,actor

biscuit(outline)
decorate()
atlas()
write_unity()
samples = walk()
scene,rig,actor = blender_model(samples)
print('COOKIE',len(points),'vertices',len(faces),'triangles')

# Keep only the character and armature in the editable source and portable export.
# Display the packed atlas immediately when the source is opened.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            space.shading.color_type = 'TEXTURE'
            space.overlay.show_overlays = False
            space.region_3d.view_distance = 1.7
            space.region_3d.view_location = V((0,0,.5))
            space.region_3d.view_rotation = Quaternion(X,pi/2)
            space.region_3d.view_perspective = 'ORTHO'
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'GingerbreadMan.blend'))
bpy.ops.export_scene.gltf(filepath=str(ART/'GingerbreadMan.glb'), export_format='GLB',
                          export_animations=True, export_force_sampling=True)

