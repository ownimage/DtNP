"""Bake local opponent atlases and cloth/accessory UV masks, preserving source art.

Uses the existing approved rig data and shield triangle calibration. This creates
new derived atlases/masks, never rewrites a supplied atlas, mesh, prefab or scene.
"""
from pathlib import Path
import json, struct, sys
from PIL import Image, ImageDraw, ImageFilter

root=Path(__file__).resolve().parents[2]
source=root/'Assets/Characters/EvilDwarf/Source'
data=(source/'EvilDwarf.rigdata').read_bytes()
_,nv,ni,*_=struct.unpack_from('<6i',data)
vertices=[struct.unpack_from('<8f4i4f',data,24+i*64) for i in range(nv)]
triangles=list(struct.iter_unpack('<3i',data[24+nv*64:24+nv*64+ni*4]))
rest=list(struct.iter_unpack('<3f',(source/'EvilDwarf.restpose').read_bytes()))
shield=set(json.loads((root/'Tools/Art/dark_elf_shield_triangles.json').read_text()))
atlas=Image.open(source/'EvilDwarf-BaseColor.png').convert('RGB')
w,h=atlas.size
mask=Image.new('L',(w,h));draw=ImageDraw.Draw(mask)
cloth_count=0
for tid,indices in enumerate(triangles):
    center=[sum(rest[i][axis] for i in indices)/3 for axis in range(3)]
    u=sum(vertices[i][6] for i in indices)/3;v=sum(vertices[i][7] for i in indices)/3
    r,g,b=atlas.getpixel((min(w-1,max(0,int(u*w))),min(h-1,max(0,int((1-v)*h)))))
    # Dark, coloured torso/shoulder cloth. Exclude the boots, face and glove tips.
    cloth=(-.44<center[1]<.28 and abs(center[0])<.31 and max(r,g,b)<190
           and (center[2]<.025 or (max(r,g,b)-min(r,g,b)>18 and r>g*1.10)))
    if tid not in shield and not cloth:continue
    cloth_count+=int(cloth)
    draw.polygon([(vertices[i][6]*w,(1-vertices[i][7])*h) for i in indices],fill=255)
path=root/'Assets/Resources/NorthPoleDwarfTeamMask.png'
mask.save(path)
print(json.dumps({'shield_triangles':len(shield),'cloth_triangles':cloth_count,'selected_texels':sum(mask.histogram()[1:]),'output':str(path)}))

def accessory_mask(rigged):
    base=root/('Assets/Characters/TopHatSnowman/Source' if rigged else 'Assets/Characters/SnowmanTextured/Source')
    if rigged:
        raw=(base/'TopHatSnowman.rigdata').read_bytes();_,count,indices,*_=struct.unpack_from('<6i',raw)
        verts=[struct.unpack_from('<8f4i4f',raw,24+i*64) for i in range(count)]
        positions=list(struct.iter_unpack('<3f',(base/'TopHatSnowman.restpose').read_bytes()))
        tris=list(struct.iter_unpack('<3i',raw[24+count*64:24+count*64+indices*4]))
        texture=Image.open(base/'TopHatSnowman-BaseColor.png').convert('RGB')
    else:
        raw=(base/'Snowman.meshdata').read_bytes();_,count,indices=struct.unpack_from('<3i',raw)
        verts=[struct.unpack_from('<8f',raw,12+i*32) for i in range(count)]
        positions=[v[:3] for v in verts]
        tris=list(struct.iter_unpack('<3i',raw[12+count*32:12+count*32+indices*4]))
        texture=Image.open(base/'Snowman-BaseColor.png').convert('RGB')
    width,height=texture.size;selection=Image.new('L',texture.size);paint=ImageDraw.Draw(selection)
    low=min(p[1] for p in positions);high=max(p[1] for p in positions)
    left=min(p[0] for p in positions);right=max(p[0] for p in positions)
    angle=12.2*3.141592653589793/180
    import math
    for tri in tris:
        center=[sum(positions[i][axis] for i in tri)/3 for axis in range(3)]
        u=sum(verts[i][6] for i in tri)/3;v=sum(verts[i][7] for i in tri)/3
        r,g,b=texture.getpixel((min(width-1,max(0,int(u*width))),min(height-1,max(0,int((1-v)*height)))))
        if rigged:
            plane=center[1]*math.cos(angle)-center[2]*math.sin(angle)
            skin=r>102 and g>102 and b>102 and r>b*.9
            hat=plane>.21 and not (plane<.27 and skin)
            scarf=-.12<center[1]<.20 and abs(center[0])<.22 and r>g*.8 and g>b*1.4 and max(r,g,b)-min(r,g,b)>40
            # The blue coat includes sleeves; its two gold buttons sit on the central torso.
            y=(center[1]-low)/(high-low);x=abs(center[0]-(left+right)/2)/(right-left)
            coat=b>r*1.12 and b>g*1.04 and max(r,g,b)-min(r,g,b)>20
            buttons=.12<y<.66 and x<.25 and r>g*.8 and g>b*1.25 and max(r,g,b)-min(r,g,b)>25
            scarf=scarf or coat or buttons
        else:
            y=(center[1]-low)/(high-low);x=abs(center[0]-(left+right)/2)/(right-left)
            coloured=max(r,g,b)-min(r,g,b)>25
            hat=y>.80 and coloured and g>r*.75
            scarf=.48<y<.75 and x<.30 and coloured or .35<y<.51 and x<.22 and r>g*1.1 and coloured
            # The lower of the normal snowman's two buttons is at 15–16% of its height.
            buttons=.08<y<.60 and x<.20 and (max(r,g,b)<120 or coloured)
            scarf=scarf or buttons
        if hat or scarf:paint.polygon([(verts[i][6]*width,(1-verts[i][7])*height) for i in tri],fill=255)
    # UV seam vertices can border triangles whose centre samples a different colour.
    # Include those button/coat edge texels so neither button retains a gold rim.
    for point,vertex in zip(positions,verts):
        y=(point[1]-low)/(high-low);x=abs(point[0]-(left+right)/2)/(right-left)
        px=min(width-1,max(0,int(vertex[6]*width)));py=min(height-1,max(0,int((1-vertex[7])*height)))
        r,g,b=texture.getpixel((px,py))
        gold=r>g*.8 and g>b*1.25 and max(r,g,b)-min(r,g,b)>25
        if rigged:
            edge=.12<y<.66 and ((x<.25 and gold) or (b>r*1.12 and b>g*1.04 and max(r,g,b)-min(r,g,b)>20))
        else:
            edge=.08<y<.60 and x<.20 and gold
        if edge:paint.ellipse((px-2,py-2,px+2,py+2),fill=255)
    return selection.filter(ImageFilter.MaxFilter(3))

def alternate(source, name, kind, accessory=None):
    image=Image.open(source).convert('RGBA')
    output=[];changed=0
    selection=iter((mask if kind=='dwarf' else accessory).get_flattened_data()) if kind in ('dwarf','snowman','normal') else None
    for r,g,b,a in image.get_flattened_data():
        hi=max(r,g,b);lo=min(r,g,b)
        if kind=='santa':
            selected=r>g*1.6 and r>b*1.6 and b>=g*.65
            trim=lo>145 and hi-lo<48
            replacement=(int(hi*.18),int(hi*.19),int(hi*.21),a)
            if trim:selected=True;replacement=(int(hi*.62),int(hi*.64),int(hi*.67),a)
        elif kind=='dwarf':
            selected=next(selection)>127
            replacement=(min(255,int(hi*1.45+55)),int(hi*.16),int(hi*.19),a)
        else:
            selected=next(selection)>127
            if kind=='normal':
                orange=r>g*1.25 and g>b*1.5 and g>=r*.28
                selected=selected or g>r*1.01 and g>b*1.02 or r>g*1.15 and r>b*1.1 and not orange
            replacement=(int(hi*.07),int(hi*.075),int(hi*.085),a)
        output.append(replacement if selected else (r,g,b,a));changed+=int(selected)
    target=root/'Assets/Resources'/name
    image.putdata(output);image.save(target)
    print(json.dumps({'palette':name,'changed_texels':changed}))

only=sys.argv[1] if len(sys.argv)>1 else None
if only in (None,'santa'):alternate(root/'Assets/Characters/Santa/Imported/Source/SantaImported-BaseColor.png','NorthPoleSantaOpponent.png','santa')
if only in (None,'dwarf'):alternate(root/'Assets/Characters/EvilDwarf/Shield/EvilDwarf-ShieldBaseColor.png','NorthPoleDwarfOpponent.png','dwarf')
if only in (None,'top-hat'):alternate(root/'Assets/Characters/TopHatSnowman/Source/TopHatSnowman-BaseColor.png','NorthPoleTopHatOpponent.png','snowman',accessory_mask(True))
if only in (None,'normal'):alternate(root/'Assets/Characters/SnowmanTextured/Source/Snowman-BaseColor.png','NorthPoleSnowmanOpponent.png','normal',accessory_mask(False))
