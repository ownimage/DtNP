"""Reimport the exported GLB and render a linkage turntable strip."""
import bpy,sys
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtSource/SnowmanFactory'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.import_scene.gltf(filepath=str(out/'SnowmanFactory.glb'))
s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=8;s.cycles.use_denoising=True
s.render.fps=30;s.world.color=(.4,.4,.4);s.view_settings.view_transform='AgX'
for pos,power in [((-5,-8,8),1600),((5,-4,7),1000),((0,5,8),1700)]:
    bpy.ops.object.light_add(type='AREA',location=pos);o=bpy.context.object;o.data.energy=power;o.data.size=6;o.rotation_euler=(Vector((0,0,2))-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(-5,-11,4.4));cam=bpy.context.object;s.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=4.3
cam.rotation_euler=(Vector((-2.65,-1.65,2.15))-cam.location).to_track_quat('-Z','Y').to_euler()
s.render.resolution_x=600;s.render.resolution_y=500;s.render.resolution_percentage=100
for i in range(16):
    s.frame_set(1+round(i*60/16));s.render.filepath=str(out/('crank-%02d.png'%i));bpy.ops.render.render(write_still=True)
print('EXPORTED_GLB_LINKAGE_RENDER_OK')
