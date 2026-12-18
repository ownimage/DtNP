"""Run in Blender 4.4 (background, factory startup) to rebuild the festive base meshes.
Coordinates below use Unity's Y up and +Z towards the courtyard. The existing
hollow collision courses are also the source blocks for the rounded ice skin.
"""
from math import cos, sin, pi, sqrt, radians
from pathlib import Path
from mathutils import Vector as V, Matrix
import bpy, bmesh, re, struct, hashlib, zlib, sys

BASE = Path(__file__).resolve().parents[2] / "Assets/BaseBuilding"
OUT = BASE / "Frost"
OUT.mkdir(exist_ok=True)
TEMPLATE = BASE / "Meshes/Igloo dome course 0.asset"
colors = "c7edff a8dcfc e4f7ff 7bbdea f9ffff 367ab2 102440 050d21 da1537 ff4250 951437 ffc038 ff901b fff4b8 006152 09b383 42e4bf ffa4a2 723024 3e2030 3468a0".split()
ice,blue,pale,aqua,snow,shadow,navy,ink,red,scarlet,wine,gold,amber,cream,pine,green,mint,rose,wood,brown,steel = range(len(colors))
tau = 2*pi

def meta(path, source):
    dest = Path(str(path)+'.meta')
    if not dest.exists():
        guid = hashlib.md5(('DtNP Frost/'+path.name).encode()).hexdigest()
        dest.write_text(re.sub(r'(?m)^guid: .*', 'guid: '+guid, source))
    return re.search(r'guid: (\w+)',dest.read_text())[1]

def palette(name='Peppermint'):
    # One texel swatch per paint, shared across the meshes of each model.
    png = OUT/(name+'.png')
    def chunk(tag, data):
        return struct.pack('>I',len(data))+tag+data+struct.pack('>I',zlib.crc32(tag+data))
    data = b''.join(bytes.fromhex(c)*8 for c in colors)
    png.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>2I5B',len(colors)*8,8,8,2,0,0,0))+
                    chunk(b'IDAT',zlib.compress((b'\0'+data)*8))+chunk(b'IEND',b''))
    cfg = (BASE.parent/'Buildings/CoalMine/WheelWood.png.meta').read_text()
    cfg = cfg.replace('enableMipMap: 1','enableMipMap: 0').replace('nPOTScale: 1','nPOTScale: 0').replace('textureCompression: 1','textureCompression: 0')
    guid = meta(png,cfg)
    mat = OUT/(name+'.mat')
    src = BASE/'Materials/Foundation ice.mat'
    data = src.read_text().replace('Foundation ice',name).replace('0.38, g: 0.64, b: 0.73','1, g: 1, b: 1')
    data = data.replace('m_EnableInstancingVariants: 0','m_EnableInstancingVariants: 1').replace('_Smoothness: 0.22','_Smoothness: 0.36')
    for key in ['_BaseMap','_MainTex']:
        data = data.replace(key+':\n        m_Texture: {fileID: 0}',key+':\n        m_Texture: {fileID: 2800000, guid: '+guid+', type: 3}')
    if name == 'Gilt steel':
        data = data.replace('_Metallic: 0','_Metallic: 0.48').replace('_Smoothness: 0.36','_Smoothness: 0.58')
    mat.write_text(data)
    meta(mat,Path(str(src)+'.meta').read_text())

# Bake a single indexed mesh per moving part or reveal step, with split normals at hard edges.
def save_mesh(mesh, name):
    mesh.calc_loop_triangles()
    lookup, indices, data = {}, [], bytearray()
    for tri in mesh.loop_triangles:
        u = (mesh.polygons[tri.polygon_index].material_index+.5)/len(colors)
        for i in tri.loops:
            v = mesh.vertices[mesh.loops[i].vertex_index].co
            normal = mesh.corner_normals[i].vector
            key = struct.pack('<8f',*v,*normal,u,.5)
            if key not in lookup:
                lookup[key] = len(lookup)
                data.extend(key)
            indices.append(lookup[key])
    source = TEMPLATE.read_text()
    for field, value in [('m_Name',name),('indexCount',len(indices)),('vertexCount',len(lookup)),
                          ('m_VertexCount',len(lookup)),('m_DataSize',len(data)),
                          ('m_IndexBuffer',struct.pack('<%dI'%len(indices),*indices).hex()),('_typelessdata',data.hex())]:
        source = re.sub(r'(?m)^  ( +)?'+field+r': .*',lambda m: '  '+(m[1] or '')+field+': '+str(value),source)
    axes = list(zip(*(v.co for v in mesh.vertices)))
    for field,sign in [('m_Center',1),('m_Extent',-1)]:
        value = ', '.join('%s: %.8g'%(k,(max(a)+sign*min(a))/2) for k,a in zip('xyz',axes))
        source = re.sub(field+r': \{.*\}',field+': {'+value+'}',source)
    channels = source.split('    - stream: 0')
    channels[5] = channels[5].replace('offset: 0','offset: 24',1).replace('dimension: 0','dimension: 2',1)
    path = OUT/(name+'.asset')
    path.write_text('    - stream: 0'.join(channels))
    meta(path,Path(str(TEMPLATE)+'.meta').read_text())
    print(name,len(indices)//3,'triangles')

bm = bmesh.new()
def part(name):
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    mesh.update()
    save_mesh(mesh,name)
    bm.clear()

def orient(angle):
    return Matrix.Rotation(angle,3,'Y')

def ball(p,scale,c,rotation=None,n=12):
    verts = bmesh.ops.create_uvsphere(bm,u_segments=n,v_segments=max(5,n//2),radius=1)['verts']
    for v in verts:
        point = V([x*y for x,y in zip(v.co,scale)])
        v.co = V(p)+(rotation @ point if rotation else point)
        for face in v.link_faces:
            face.material_index = c
            face.smooth = True

def tube(start,end,r,c,n=12,r2=None):
    a,b = V(start),V(end)
    frame = V((0,0,1)).rotation_difference(b-a).to_matrix()
    rings = [[bm.verts.new(center+frame @ V((radius*cos(tau*i/n),radius*sin(tau*i/n),0))) for i in range(n)]
             for center,radius in [(a,r),(b,r if r2 is None else r2)]]
    for ring in rings:
        bm.faces.new(ring).material_index=c
    for i in range(n):
        f=bm.faces.new([rings[0][i-1],rings[0][i],rings[1][i],rings[1][i-1]])
        f.material_index=c
        f.smooth=True

def box(points,c,bevel):
    vs=[bm.verts.new(p) for p in points]
    fs=[bm.faces.new([vs[i] for i in ids]) for ids in [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]]
    for f in fs: f.material_index=c
    bmesh.ops.recalc_face_normals(bm,faces=fs)
    if bevel:
        edges=list(dict.fromkeys(e for f in fs for e in f.edges))
        bmesh.ops.bevel(bm,geom=vs+edges,offset=bevel,segments=2,affect='EDGES',clamp_overlap=True)

def blocks(name,row):
    raw = (BASE/'Meshes'/(name+'.asset')).read_text()
    points = [V(x[:3]) for x in struct.iter_unpack('<6f',bytes.fromhex(re.search('_typelessdata: (.*)',raw)[1]))]
    for i in range(0,len(points),24):
        pts = [points[i+k] for k in (0,3,2,1,4,5,6,7)]
        color = [ice,blue,pale,ice,blue,ice,pale][(i//24*5+row)%7]
        if 'arch' in name or 'pillar' in name: color = pale if row%2 else ice
        if 'dome' in name and row>=5: color=pale if row==5 else snow
        if 'dome' in name and row==7: continue
        box(pts,color,.011 if row == 6 else .031)
    if 'dome' in name and row==7:
        ball((0,2.91,0),(.89,.16,.89),snow,n=24)
    if name=='Igloo dome course 0':
        for i in range(26):
            a=.62+(tau-1.24)*i/25
            ball(orient(a)@V((0,.04,2.03)),(.42,.17+.065*cos(i*2),.24),snow,orient(a),10)
    if name=='Igloo dome course 2':
        for angle in [60,-60,135,-135]:
            rot=orient(radians(angle))
            def w(x,y,z): return rot@V((x,y+1.23,z))
            for z,r,c in [(1.89,.49,navy),(1.97,.435,amber),(2.01,.38,gold),(2.04,.32,cream)]:
                tube(w(0,0,z-.22),w(0,0,z),r,c,24)
            tube(w(-.33,0,2.045),w(.33,0,2.045),.036,wood)
            tube(w(0,-.33,2.045),w(0,.33,2.045),.036,wood)
            ball(w(0,-.4,1.995),(.52,.1,.18),snow,rot)
    if name=='Igloo dome course 4':
        # Six scallops of evergreen cord and coloured pixie lights.
        last=None
        for j in range(81):
            a=.69+(tau-1.38)*j/80
            h=2.19-.24*abs(sin(5*pi*j/80))
            r=2.12*sqrt(1-(h/3)**2)+.064
            p=orient(a)@V((0,h,r))
            if last is not None: tube(last,p,.034,pine,6)
            if j%2==0:
                bulb=orient(a)@V((0,h-.095,r+.09))
                tube(p,bulb,.04,navy,6)
                ball(bulb,(.088,.108,.088),[red,gold,green,scarlet,mint][j//2%5],n=8)
            last=p
    if name=='Igloo arch ring 2':
        for s in [-1,1]:
            for i in range(8):
                tube((s*.965,.195*i,3),(s*.965,.195*(i+1),3),.144,red if i%2==0 else snow)
            for h in [.12,1.55]:
                tube((s*.965,h-.08,3.018),(s*.965,h+.08,3.018),.184,gold)
        # A continuous bent candy stick. No gaps between the painted sections.
        for j in range(35):
            t = pi*j/34
            ring = []
            for i in range(12):
                a = tau*i/12
                ring.append(bm.verts.new(((.965+.144*cos(a))*cos(t),1.55+(1.115+.144*cos(a))*sin(t),3.034+.144*sin(a))))
            if j:
                for i in range(12):
                    f=bm.faces.new([previous[i-1],previous[i],ring[i],ring[i-1]])
                    f.material_index = red if ((j-1)//2)%2==0 else snow
                    f.smooth=True
            previous=ring
        for s in [-1,1]:
            ball((s*.23,2.81,3.08),(.27,.195,.133),red,Matrix.Rotation(s*.4,3,'Z'))
            ball((s*.26,2.81,3.19),(.139,.093,.031),wine)
            ball((s*.18,2.61,3.09),(.103,.205,.067),scarlet,Matrix.Rotation(s*.58,3,'Z'))
        ball((0,2.8,3.21),(.17,.158,.12),gold)
    part(name)

def turned(profile, axis='Z', n=32):
    """Revolve a painted silhouette, with split normals along the stepped rims."""
    frame = V((0,0,1)).rotation_difference(V({'X':(1,0,0),'Y':(0,1,0),'Z':(0,0,1)}[axis])).to_matrix()
    for j,(d,r,paint) in enumerate(profile):
        ring = [bm.verts.new(frame @ V((r*cos(tau*i/n),r*sin(tau*i/n),d))) for i in range(n)]
        if j:
            for i in range(n):
                face = bm.faces.new((prev[i-1],prev[i],ring[i],ring[i-1]))
                face.material_index = paint
                face.smooth = True
                bm.edges.get((prev[i-1],prev[i])).smooth = False
        if j in (0,len(profile)-1):
            bm.faces.new(ring).material_index = paint
        prev = ring

def turret():
    # Steel and brass table, with an inset enamel band.
    iron,steel,edge,black,brass,light,bronze,red,lacquer = range(9)
    turned([(-.16,.68,iron),(-.075,.89,iron),(-.04,.93,brass),(.014,.93,brass),
            (.048,.885,light),(.066,.855,bronze),(.203,.855,lacquer),(.22,.89,bronze),
            (.267,.89,brass),(.29,.85,light),(.29,.76,iron),(.35,.76,steel),
            (.38,.82,iron),(.415,.82,brass),(.438,.79,light),(.438,.64,steel)],'Y',48)
    for i in range(20):
        a=orient(tau*i/20)
        tube(a@V((0,.137,.845)),a@V((0,.137,.878)),.036,brass,8,.029)
    part('Turntable')

    # Scalloped crimson side plates with raised gilded borders.
    outline=[(-.63,-.68),(-.63,-.57),(-.54,-.475),(-.454,-.26)]
    outline += [(-.413*cos(pi*i/16),.413*sin(pi*i/16)) for i in range(17)]
    outline += [(.454,-.26),(.54,-.475),(.63,-.57),(.63,-.68)]
    for side in (-1,1):
        for j,(x,k,c) in enumerate([(.592,.95,bronze),(.622,1,brass),(.763,1,red),
                                    (.785,.978,light),(.785,.878,brass),(.8,.843,bronze),(.8,.80,red)]):
            ring=[bm.verts.new((side*x,(y+.14)*k-.14,z*k)) for z,y in outline]
            if j:
                for i in range(len(ring)):
                    bm.faces.new((prev[i-1],prev[i],ring[i],ring[i-1])).material_index=c
            if j==0 or j==6:
                bm.faces.new(ring).material_index=c
            prev=ring
        for z in (-.36,.36):
            tube((side*.797,-.513,z),(side*.84,-.513,z),.05,brass,8,.038)
        # Eight-point engraved compass medallion, also visible from the rear quarter.
        for x,x2,r,r2,c in [(.79,.835,.302,.302,iron),(.835,.888,.28,.253,brass),
                            (.888,.903,.217,.208,bronze),(.903,.91,.199,.199,steel)]:
            tube((side*x,0,0),(side*x2,0,0),r,c,32,r2)
        tip=bm.verts.new((side*.965,0,0))
        rays=[]
        for i in range(16):
            r=(.186,.054,.117,.054)[i%4]
            rays.append(bm.verts.new((side*.911,r*cos(tau*i/16),r*sin(tau*i/16))))
        for i in range(16):
            bm.faces.new((rays[i-1],rays[i],tip)).material_index=light if i%2 else brass
        bm.faces.new(rays).material_index=brass
    part('Enamel carriage')

    # Rounded central drum joins all four barrel layouts to the side plates.
    turned([(-.655,.215,iron),(-.565,.215,steel),(-.565,.393,bronze),(-.522,.433,brass),
            (-.455,.433,brass),(-.433,.409,light),(.433,.409,iron),(.455,.433,light),
            (.522,.433,brass),(.565,.393,bronze),(.565,.215,iron),(.655,.215,steel)],'X')
    part('Pivot drum')

    # Dark blued metal, stepped brass mouldings and a deep inset at the lip.
    turned([(-.655,.076,brass),(-.63,.112,light),(-.56,.112,brass),(-.535,.088,bronze),
            (-.505,.088,steel),(-.476,.158,iron),(-.416,.225,steel),(-.35,.27,steel),
            (-.32,.285,brass),(-.247,.285,brass),(-.22,.264,light),(.336,.255,steel),
            (.35,.28,bronze),(.375,.289,light),(.455,.289,brass),(.48,.255,bronze),
            (.527,.255,iron),(.54,.261,brass),(.567,.261,brass),(.584,.24,bronze),
            (.77,.216,steel),(1.15,.203,steel),(1.164,.22,brass),(1.194,.22,brass),
            (1.2,.207,bronze),(1.274,.215,steel),(1.35,.25,steel),(1.387,.288,light),
            (1.415,.295,brass),(1.485,.295,brass),(1.515,.266,light),(1.515,.223,brass),
            (1.504,.21,bronze),(1.504,.187,edge),(1.478,.17,iron),(1.035,.17,black)],n=36)
    part('Gilt barrel')

bpy.ops.wm.read_factory_settings(use_empty=True)
if '--cannon-only' not in sys.argv:
    palette()
    for stem,count in [('dome course',8),('arch ring',3),('doorway pillar course',3)]:
        for row in range(count):
            blocks('Igloo '+stem+' '+str(row),row)
# Separate metal finish keeps all changes to the roof equipment independent of the ice.
colors = '162133 303f56 75879c 030714 e7a244 ffd584 94511d b21f2f 761325'.split()
palette('Gilt steel')
turret()
bm.free()
