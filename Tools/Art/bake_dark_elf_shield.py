"""Bake the generated shield artwork into this dwarf's original UV atlas.
Pillow is required. Original GLB, extracted atlas, geometry and UVs stay intact.
Run from the repository root: python Tools/Art/bake_dark_elf_shield.py
"""
from pathlib import Path
import hashlib, json, math, struct
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ASSET = ROOT / 'Assets/Characters/EvilDwarf'
SOURCE = ASSET / 'Source'
assert hashlib.sha256((SOURCE / 'Evil Dwarf.glb').read_bytes()).hexdigest() == '27fb3a16716741467c69280d1c970d6d1c253c21512fc4342417b0ac3e756403', 'Shield calibration is for the approved replacement only'
data = (SOURCE / 'EvilDwarf.rigdata').read_bytes()
_, nv, ni, *_ = struct.unpack_from('<6i', data)
vertices = [struct.unpack_from('<8f4i4f', data, 24+i*64) for i in range(nv)]
triangles = list(struct.iter_unpack('<3i', data[24+nv*64:24+nv*64+ni*4]))
rest = list(struct.iter_unpack('<3f', (SOURCE / 'EvilDwarf.restpose').read_bytes()))
ids = json.loads((ROOT / 'Tools/Art/dark_elf_shield_triangles.json').read_text())
atlas = Image.open(SOURCE / 'EvilDwarf-BaseColor.png').convert('RGB')
art = Image.open(ASSET / 'Shield/Dragon-Wood-Albedo.png').convert('RGB')
finish = Image.open(ASSET / 'EvilDwarf-MetallicSmoothness.png').convert('RGBA')
finish_pixels = finish.load()
# Source-pose shield basis and wood boundary, calibrated on an 850px
# orthographic surface projection. Leave the actual rim/rivets/boss intact.
norm = math.hypot(.66,.75); right=(.75/norm,0,.66/norm)
projected = [((sum((p[k]-[-.21,-.015,.09][k])*right[k] for k in range(3)))*850/.49+425,425-(p[1]+.015)*850/.49) for p in rest]
outline=[(398,57),(270,73),(165,145),(100,230),(68,365),(83,492),(140,600),(236,682),(362,725),(470,714),(590,655),(673,555),(717,425),(710,302),(663,192),(576,107),(467,65)]
face=Image.new('L',(850,850)); draw=ImageDraw.Draw(face);draw.polygon(outline,fill=255);draw.ellipse((269,287,511,525),fill=0)
mask=face.load(); pixels=atlas.load(); tex=art.load(); changed=set(); w,h=atlas.size; aw,ah=art.size
for tid in ids:
    idx=triangles[tid]; q=[(vertices[i][6]*w,(1-vertices[i][7])*h) for i in idx]
    den=(q[1][1]-q[2][1])*(q[0][0]-q[2][0])+(q[2][0]-q[1][0])*(q[0][1]-q[2][1])
    if abs(den)<1e-8: continue
    for y in range(max(0,math.floor(min(p[1] for p in q))),min(h,math.ceil(max(p[1] for p in q))+1)):
        for x in range(max(0,math.floor(min(p[0] for p in q))),min(w,math.ceil(max(p[0] for p in q))+1)):
            a=((q[1][1]-q[2][1])*(x+.5-q[2][0])+(q[2][0]-q[1][0])*(y+.5-q[2][1]))/den
            b=((q[2][1]-q[0][1])*(x+.5-q[2][0])+(q[0][0]-q[2][0])*(y+.5-q[2][1]))/den
            c=1-a-b
            if min(a,b,c)<-.001:continue
            sx,sy=[sum(weight*projected[i][axis] for weight,i in zip((a,b,c),idx)) for axis in range(2)]
            ix,iy=round(sx),round(sy)
            if not (0<=ix<850 and 0<=iy<850 and mask[ix,iy]):continue
            u=(sx-68)/(717-68);v=(sy-57)/(725-57)
            # Forward-facing dragon: reverse the former horizontal projection.
            tx=max(0,min(aw-1,round(u*(aw-1))));ty=max(0,min(ah-1,round(v*(ah-1))))
            pixels[x,y]=tex[tx,ty]; finish_pixels[x,y]=(0,0,0,38); changed.add((x,y))
# Fill only unused UV gutters, never another surface's atlas pixels.
occupied=Image.new('L',atlas.size);od=ImageDraw.Draw(occupied)
for tri in triangles:od.polygon([(vertices[i][6]*w,(1-vertices[i][7])*h) for i in tri],fill=255)
op=occupied.load(); gutter={}
for x,y in changed:
    for dy in (-2,-1,0,1,2):
        for dx in (-2,-1,0,1,2):
            xx,yy=x+dx,y+dy
            if 0<=xx<w and 0<=yy<h and not op[xx,yy]:gutter[xx,yy]=pixels[x,y]
for xy,color in gutter.items():
    pixels[xy]=color; finish_pixels[xy]=(0,0,0,38)
output=ASSET / 'Shield/EvilDwarf-ShieldBaseColor.png';atlas.save(output)
finish.save(ASSET / 'Shield/EvilDwarf-ShieldMetallicSmoothness.png')
print(f'Baked {len(ids)} candidate front triangles; {len(changed)} face texels and {len(gutter)} unused gutter texels. Saved {output}')
