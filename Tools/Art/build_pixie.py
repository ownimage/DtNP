"""Extract the pixie without modifying the supplied GLBs. Blender 5.3."""
from pathlib import Path
import bpy, struct, json, hashlib, math
from mathutils import Matrix, Vector
ROOT=Path(__file__).resolve().parents[2]
ns={"__file__":str(ROOT/"Tools/Art/extract_gingerbread.py")};exec((ROOT/'Tools/Art/extract_gingerbread.py').read_text().split("if '--tree-only'")[0],ns)
write_mesh=ns['write_mesh']
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(ROOT/'Raw Images/Textured_mesh.glb'))
o=next(o for o in bpy.context.scene.objects if o.type=='MESH')
bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
mat=o.data.materials[0];im=next(n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE' and any(l.to_socket.name=='Base Color' for l in n.outputs[0].links));pixels=list(im.pixels);w,h=im.size
m=o.data;m.calc_loop_triangles();parts=[[],[],[]]
for tri in m.loop_triangles:
 ps=[m.vertices[i].co for i in tri.vertices];uv=sum((m.uv_layers.active.data[i].uv for i in tri.loops),Vector((0,0)))/3
 x=int(uv.x*w)%w;y=int(uv.y*h)%h;r,g,b=pixels[(y*w+x)*4:(y*w+x)*4+3];p=sum(ps,Vector())/3
 wing=b>r*1.12 and b>g*.98 and p.z>-.10 and abs(p.x)>.065
 parts[1 if p.x<0 else 2 if wing else 0].append(tri) if wing else parts[0].append(tri)
import sys
sys.path.insert(0,str(ROOT/"Tools/Art"))
from paint_pixie import paint_knickers
painted=paint_knickers(m,im)
for node in mat.node_tree.nodes:
 if node.type=="TEX_IMAGE" and node.image==im:node.image=painted
im=painted
objects=[]
for i,tris in enumerate(parts):
 verts=[];faces=[];uvs=[];normals=[]
 for tri in tris:
  face=[]
  for li in tri.loops:
   face.append(len(verts));verts.append(m.vertices[m.loops[li].vertex_index].co.copy());uvs.append(m.uv_layers.active.data[li].uv.copy());normals.append(m.loops[li].normal.copy())
  faces.append(face)
 mesh=bpy.data.meshes.new('PixiePart'+str(i));mesh.from_pydata(verts,[],faces);mesh.update();layer=mesh.uv_layers.new()
 for polygon in mesh.polygons:polygon.use_smooth=True
 mesh.normals_split_custom_set(normals)
 for l in mesh.loops:layer.data[l.index].uv=uvs[l.vertex_index]
 obj=bpy.data.objects.new(mesh.name,mesh);bpy.context.collection.objects.link(obj);obj.data.materials.append(mat);objects.append(obj)
bpy.data.objects.remove(o,do_unlink=True)
out=ROOT/'Assets/ImportedChristmas/Pixie/Source';out.mkdir(parents=True,exist_ok=True)
with (out/'Pixie.christmasdata').open('wb') as f:
 f.write(struct.pack('<iii',0x584D4153,0,len(objects)))
 for obj in objects:write_mesh(f,obj,[])
for n in mat.node_tree.nodes:
 if n.type=='TEX_IMAGE' and n.image:
  filename='BaseColor.png' if any(l.to_socket.name=='Base Color' for l in n.outputs[0].links) else 'Map_1.png'
  if filename != 'BaseColor.png':
   import numpy as np
   source=n.image;mw,mh=source.size
   data=np.array(source.pixels[:],dtype=np.float32).reshape(mh,mw,4)
   duplicate=bpy.data.images.new('Pixie metallic atlas',width=mw*2,height=mh,alpha=True)
   duplicate.pixels=np.concatenate([data,data],axis=1).ravel().tolist();duplicate.update();n.image=duplicate
  n.image.filepath_raw=str(out/filename);n.image.file_format='PNG';n.image.save()
author=ROOT/'ArtSource/Pixie';author.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=str(author/'Pixie.blend'))
ns['load']('Textured_mesh_collision.glb');cols=[o for o in bpy.context.scene.objects if o.type=='MESH']
with (out/'Pixie.collisiondata').open('wb') as f:
 f.write(struct.pack('<i',len(cols)))
 for obj in cols:write_mesh(f,obj,[])
(out/'Source.json').write_text(json.dumps({'source':'Textured_mesh.glb','sha256':hashlib.sha256((ROOT/'Raw Images/Textured_mesh.glb').read_bytes()).hexdigest(),'parts':[len(t) for t in parts],'customization':'Fitted dress-matched olive green briefs painted on the original UV atlas; texture-selected left and right wing surfaces'},indent=2))
print('PIXIE_EXTRACT_OK',[len(t) for t in parts])

