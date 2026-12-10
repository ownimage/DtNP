"""Blender: derive a carved stone portal from the preserved regular snowman.
blender -b --python Tools/Art/build_stone_snowman.py -- PROJECT_ROOT
Writes a native-import mesh input, texture, editable .blend and preview.
"""
import bpy, math, struct, sys, random
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1])
out=root/'Assets/Buildings/StoneSnowman';out.mkdir(parents=True,exist_ok=True)
art=root/'ArtSource/StoneSnowman';art.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
data=(root/'Assets/Characters/SnowmanTextured/Source/Snowman.meshdata').read_bytes()
magic,n,ni=struct.unpack_from('<III',data);assert magic==0x534e4f57
raw=[struct.unpack_from('<8f',data,12+i*32) for i in range(n)]
lo=[min(p[k] for p in raw) for k in range(3)];hi=[max(p[k] for p in raw) for k in range(3)]
scale=9/(hi[1]-lo[1]);cx=(hi[0]+lo[0])/2;cz=(hi[2]+lo[2])/2
# Source nose faces +Z in Unity (same calibration as SnowmanTexturedImport).
verts=[((p[0]-cx)*scale,-(p[2]-cz)*scale,(p[1]-lo[1])*scale) for p in raw]
idx=struct.unpack_from('<'+'I'*ni,data,12+n*32)
# This axis mapping is a proper rotation (positive determinant).
# Preserve winding so face cross products agree with outward normals.
faces=[(idx[i],idx[i+1],idx[i+2]) for i in range(0,ni,3)]
mesh=bpy.data.meshes.new('Stone regular snowman');mesh.from_pydata(verts,[],faces);mesh.update()
obj=bpy.data.objects.new('Giant carved regular snowman',mesh);bpy.context.collection.objects.link(obj)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
rem=obj.modifiers.new('Solid carved stone','REMESH');rem.mode='VOXEL';rem.voxel_size=.065
bpy.ops.object.modifier_apply(modifier=rem.name)
# A blind tunnel reaches behind centre, with chipped jambs and lintel.
# Cross section stays wider than the full rotating regular snowman.
random.seed(1512)
profile=[(-1.85,-.4),(-1.9,1),(-1.77,2.3),(-1.91,3.55),(-1.7,4.5),(-.75,4.57),(.3,4.43),(1.65,4.53),(1.87,3.6),(1.76,2.2),(1.9,.8),(1.82,-.4)]
cv=[(x,y,z) for y in [-6,1.55] for x,z in profile];num=len(profile)
cf=[tuple(reversed(range(num))),tuple(range(num,num*2))]
cf += [(i,(i+1)%num,(i+1)%num+num,i+num) for i in range(num)]
cm=bpy.data.meshes.new('Rough rectangular tunnel cutter');cm.from_pydata(cv,[],cf);cm.update()
cut=bpy.data.objects.new('Tunnel cutter',cm);bpy.context.collection.objects.link(cut)
mod=obj.modifiers.new('Actual hollow front tunnel','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=cut
bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(cut,do_unlink=True)
dec=obj.modifiers.new('Low poly carved facets','DECIMATE');dec.ratio=.32;bpy.ops.object.modifier_apply(modifier=dec.name)
tri=obj.modifiers.new('Native triangles','TRIANGULATE');bpy.ops.object.modifier_apply(modifier=tri.name)
# Box-projected UVs make stone grain consistent across the statue and cut surfaces.
bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(island_margin=.015);bpy.ops.object.mode_set(mode='OBJECT')
tex=bpy.data.images.new('Granite stone grain',width=512,height=512)
from mathutils import noise
pixels=[]
for y in range(512):
    for x in range(512):
        v=Vector((x/36,y/36,1.7));a=noise.noise_vector(v)[0];b=noise.noise_vector(v*5)[1]
        c=.43+a*.15+b*.065+random.uniform(-.035,.035)
        if random.random()<.035:c-=.13
        pixels.extend((c*.96,c,c*1.035,1))
tex.pixels=pixels;tex.filepath_raw=str(out/'Granite.png');tex.file_format='PNG';tex.save()
mat=bpy.data.materials.new('Weathered grey granite');mat.use_nodes=True
nodes=mat.node_tree.nodes;bs=nodes.get('Principled BSDF');bs.inputs['Roughness'].default_value=.96
im=nodes.new('ShaderNodeTexImage');im.image=tex;mat.node_tree.links.new(im.outputs['Color'],bs.inputs['Base Color'])
bump=nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.25;bump.inputs['Distance'].default_value=.075
mat.node_tree.links.new(im.outputs['Color'],bump.inputs['Height']);mat.node_tree.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
obj.data.materials.clear();obj.data.materials.append(mat)
# Export per corner to retain UV seams and flat carved normals.
m=obj.data;m.calc_loop_triangles();vs=[];uvs=m.uv_layers.active.data
for t in m.loop_triangles:
    for li in t.loops:
        p=m.vertices[m.loops[li].vertex_index].co;normal=t.normal;uv=uvs[li].uv
        vs.append((p.x,p.z,-p.y,normal.x,normal.z,-normal.y,uv.x,uv.y))
with (out/'StoneSnowman.meshdata').open('wb') as f:
    f.write(struct.pack('<III',0x534e4f57,len(vs),len(vs)))
    for v in vs:f.write(struct.pack('<8f',*v))
    for i in range(0,len(vs),3):f.write(struct.pack('<III',i,i+1,i+2))
bpy.ops.wm.save_as_mainfile(filepath=str(art/'StoneSnowman.blend'))
# Include an ordinary snowman-sized silhouette to establish entrance scale.
s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.use_denoising=True;s.world.color=(.35,.35,.35)
bpy.ops.mesh.primitive_plane_add(size=200);floor=bpy.context.object;floor.name='Preview snow'
fm=bpy.data.materials.new('Preview snow');fm.diffuse_color=(.8,.9,.98,1);floor.data.materials.append(fm)
for pos,power in [((-7,-9,14),2400),((8,-4,9),1800),((0,6,12),2200)]:
    bpy.ops.object.light_add(type='AREA',location=pos);light=bpy.context.object;light.data.energy=power;light.data.size=7;light.rotation_euler=(Vector((0,0,4))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(12,-19,11));cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=14;cam.rotation_euler=(Vector((0,0,4))-cam.location).to_track_quat('-Z','Y').to_euler();s.camera=cam
s.render.resolution_x=960;s.render.resolution_y=960;s.render.resolution_percentage=100;s.render.filepath=str(art/'StoneSnowman-preview.png');bpy.ops.render.render(write_still=True)
print('STONE_SNOWMAN_EXPORTED',len(vs)//3,'triangles')
