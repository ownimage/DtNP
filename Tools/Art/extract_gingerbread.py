"""Run with Blender --background --python this_file (no Unity import packages).

Extracts supplied world-space surfaces, UV seams, textures, skin and collision.
The original Raw Images files are never edited. Unity authoring is explicit.
"""
import bpy
import bmesh
import hashlib
import json
import struct
import math
import sys
from pathlib import Path
from mathutils import Matrix

ROOT = Path(__file__).resolve().parents[2]
C = Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
TREE_TRUNK_BOTTOM = -.458

def remove_tree_base(obj):
    # This supplied asset's white disk ends below -.460; only trunk crosses
    # -.458. Keep the original files and trim the derived native-authoring mesh.
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.000001)
    cut = bmesh.ops.bisect_plane(bm, geom=list(bm.verts)+list(bm.edges)+list(bm.faces),
        plane_co=(0,0,TREE_TRUNK_BOTTOM), plane_no=(0,0,1), clear_inner=True, dist=.0000001)
    edges = [e for e in cut['geom_cut'] if isinstance(e,bmesh.types.BMEdge) and e.is_boundary]
    caps = bmesh.ops.holes_fill(bm, edges=edges, sides=0)['faces']
    uv = bm.loops.layers.uv.active
    for face in caps:
        # Copy a trunk-edge UV for the hidden bottom cap, not the white base.
        sample = next((loop[uv].uv.copy() for edge in face.edges for adjacent in edge.link_faces
            if adjacent not in caps for loop in adjacent.loops if loop.vert in face.verts), None)
        if sample is not None:
            for loop in face.loops: loop[uv].uv = sample
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()

def remove_tree_collision_base(obj):
    # Preserve the coarse supplied upper hull. Replace its disk-wide bottom
    # ring with a narrow trunk ring, so no invisible pedestal remains.
    points = [v.co.copy() for v in obj.data.vertices if v.co.z > TREE_TRUNK_BOTTOM]
    bm = bmesh.new()
    for point in points: bm.verts.new(point)
    for i in range(12):
        angle = i * math.tau / 12
        bm.verts.new((.071*math.cos(angle), .071*math.sin(angle), TREE_TRUNK_BOTTOM))
    hull = bmesh.ops.convex_hull(bm, input=list(bm.verts))
    unused = [v for v in hull.get('geom_unused',[]) if isinstance(v,bmesh.types.BMVert)]
    if unused: bmesh.ops.delete(bm, geom=unused, context='VERTS')
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()

def load(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path = str(ROOT / 'Raw Images' / name)
    if name.endswith('.glb'):
        bpy.ops.import_scene.gltf(filepath=path)
    else:
        bpy.ops.import_scene.fbx(filepath=path)

def write_mesh(f, obj, bones):
    mesh = obj.data
    mesh.calc_loop_triangles()
    matrix = C @ obj.matrix_world
    normal = matrix.to_3x3().inverted().transposed()
    loops = list(mesh.loops)
    f.write(struct.pack('<ii', len(loops), len(mesh.loop_triangles)*3))
    for loop in loops:
        v = mesh.vertices[loop.vertex_index]
        p, n = matrix @ v.co, (normal @ loop.normal).normalized()
        uv = mesh.uv_layers.active.data[loop.index].uv if mesh.uv_layers.active else (0,0)
        weights = sorted([(bones.index(obj.vertex_groups[g.group].name),g.weight) for g in v.groups if obj.vertex_groups[g.group].name in bones], key=lambda x:-x[1])[:4]
        if bones and not weights:
            raise ValueError('Unweighted source vertex')
        total = sum(w for _,w in weights) or 1
        weights += [(0,0)]*(4-len(weights))
        f.write(struct.pack('<8f4i4f',*p,*n,*uv,*[i for i,w in weights],*[w/total for i,w in weights]))
    for tri in mesh.loop_triangles:
        a,b,c = tri.loops
        f.write(struct.pack('<3i',a,c,b))

def extract(name, source, collision=None):
    out = ROOT / 'Assets' / 'ImportedChristmas' / name / 'Source'
    out.mkdir(parents=True,exist_ok=True)
    load(source)
    objects = [o for o in bpy.context.scene.objects if o.type=='MESH']
    if name == 'Tree_02':
        for obj in objects: remove_tree_base(obj)
    rig = next((o for o in bpy.context.scene.objects if o.type=='ARMATURE'),None)
    bones = list(rig.data.bones) if rig else []
    names = [b.name for b in bones]
    with (out / (name+'.christmasdata')).open('wb') as f:
        f.write(struct.pack('<iii',0x584D4153,len(bones),len(objects)))
        for b in bones:
            text=b.name.encode('utf8')
            f.write(struct.pack('<ii',names.index(b.parent.name) if b.parent else -1,len(text)))
            f.write(text)
            world = C @ rig.matrix_world @ b.matrix_local @ C
            f.write(struct.pack('<16f',*[world[r][c] for r in range(4) for c in range(4)]))
        for o in objects:
            write_mesh(f,o,names)
    visual_triangles = sum(len(o.data.loop_triangles) for o in objects)
    # Preserve the actual packed source maps; do not bake lighting into them.
    material=objects[0].data.materials[0]
    images=[]
    for node in material.node_tree.nodes:
        if node.type=='TEX_IMAGE' and node.image:
            im=node.image
            labels=[link.to_socket.name for link in node.outputs[0].links]
            filename='BaseColor.png' if 'Base Color' in labels else 'Map_'+str(len(images))+'.png'
            im.filepath_raw=str(out/filename)
            im.file_format='PNG'
            im.save()
            images.append(dict(file=filename,connections=labels))
    if collision:
        load(collision)
        objects=[o for o in bpy.context.scene.objects if o.type=='MESH']
        if name == 'Tree_02':
            for obj in objects: remove_tree_collision_base(obj)
        with (out/(name+'.collisiondata')).open('wb') as f:
            f.write(struct.pack('<i',len(objects)))
            for o in objects: write_mesh(f,o,[])
    report=dict(source=source,sha256=hashlib.sha256((ROOT/'Raw Images'/source).read_bytes()).hexdigest(),collision=collision,bones=names,textures=images)
    if name == 'Tree_02':
        report.update(visualTriangles=visual_triangles, collisionTriangles=sum(len(o.data.loop_triangles) for o in objects),
            customization='White base removed; trunk bottom capped and lower collision hull narrowed', trunkBottom=TREE_TRUNK_BOTTOM)
    (out/'Source.json').write_text(json.dumps(report,indent=2)+'\n')
    print('EXTRACTED',name,json.dumps(report))

if '--tree-only' not in sys.argv:
    extract('Gingerbread_house','Gingerbreadhouse_mesh.glb','Gingerbreadhouse_mesh_collision.glb')
    extract('Gingerbread_man','Gingerbreadman_mesh.fbx','Gingerbreadman_mesh_collision.fbx')
    extract('Santas_Workshop','SantaWorkshop_mesh.glb','SantaWorkshop_meshcollision.glb')
extract('Tree_02','Textured_mesh.glb','Textured_mesh_collision.glb')

