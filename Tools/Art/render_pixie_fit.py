import bpy
from mathutils import Vector
from pathlib import Path
root=Path(r'P:/git/DtNP');out=Path(r'C:/Users/Keith/.codex/visualizations/2026/12/18/01a28a7b-3f27-7952-9da5-a45f8191ec36')
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtSource/Pixie/Pixie.blend'))
scene=bpy.context.scene;scene.render.engine='BLENDER_WORKBENCH';scene.display.shading.color_type='TEXTURE';scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
bpy.ops.object.camera_add();cam=bpy.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=.65;scene.camera=cam;target=Vector((-.015,.05,-.13))
for label,pos in [('back',(0,3,-.3)),('under',(0,-2,-2)),('side',(3,0,-.5))]:
 cam.location=pos;cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(out/('fit-painted-'+label+'.png'));bpy.ops.render.render(write_still=True)
