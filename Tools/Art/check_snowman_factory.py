"""Validate the delivered GLB itself using only Python's standard library."""
import json, struct, math
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'ArtSource/SnowmanFactory'
blob=(OUT/'SnowmanFactory.glb').read_bytes()
assert struct.unpack_from('<III',blob)==(0x46546c67,2,len(blob))
chunks={};offset=12
while offset<len(blob):
    n,t=struct.unpack_from('<II',blob,offset);chunks[t]=blob[offset+8:offset+8+n];offset+=8+n
d=json.loads(chunks[0x4e4f534a]);data=chunks[0x004e4942]
def read(i):
    a=d['accessors'][i];v=d['bufferViews'][a['bufferView']]
    n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
    fmt='<'+{5126:'f',5125:'I',5123:'H',5121:'B'}[a['componentType']]*n
    start=v.get('byteOffset',0)+a.get('byteOffset',0);stride=v.get('byteStride',struct.calcsize(fmt))
    assert start+(a['count']-1)*stride+struct.calcsize(fmt)<=len(data)
    values=[struct.unpack_from(fmt,data,start+k*stride) for k in range(a['count'])]
    assert all(math.isfinite(x) for row in values for x in row)
    return values
for i in range(len(d['accessors'])):read(i)
for m in d['meshes']:
    for p in m['primitives']:
        n=len(read(p['attributes']['POSITION']));assert all(0<=a[0]<n for a in read(p['indices']))
assert all('uri' not in i and 'bufferView' in i for i in d['images'])
assert all('uri' not in b for b in d['buffers'])
assert len(d['animations'])==1
animation=d['animations'][0];tracks={}
for c in animation['channels']:
    sampler=animation['samplers'][c['sampler']];times=[x[0] for x in read(sampler['input'])]
    assert all(a<b for a,b in zip(times,times[1:]))
    assert abs(times[-1]-times[0]-8)<1e-5
    assert abs(times[0])<1e-6
    tracks[(d['nodes'][c['target']['node']]['name'],c['target']['path'])]=read(sampler['output'])
for name in ['Flywheel_Axle','Vertical_Slider','Connecting_Rod_Pivot','Door_L_Hinge','Door_R_Hinge','Press_Ram']:
    assert any(n==name for n,p in tracks),name
rod=tracks['Connecting_Rod_Pivot','translation'];slider=tracks['Vertical_Slider','translation']
wheel=tracks['Flywheel_Axle','rotation']
pin_errors=[]
for p,q in zip(rod,wheel):
    x,y,z,w=q
    px=-3.08+.48*(1-2*(y*y+z*z));py=2.1+.48*2*(x*y+z*w)
    pin_errors.append(math.hypot(p[0]-px,p[1]-py))
print('EXPORTED_CRANK_PIN_MAX_ERROR',max(pin_errors))
assert max(pin_errors)<1e-5
rod_rotations=tracks['Connecting_Rod_Pivot','rotation'];slider_errors=[]
for p,q,s in zip(rod,rod_rotations,slider):
    x,y,z,w=q
    ex=p[0]+1.35*(1-2*(y*y+z*z));ey=p[1]+1.35*2*(x*y+z*w)
    slider_errors.append(math.hypot(ex-s[0],ey-s[1]))
assert max(slider_errors)<1e-5
# Blender X/Y/Z exports to glTF X/Z/-Y; axle cap outer face is Z=0.15.
clearance=min(p[2]-.095-(-.25+.33+.07) for p in rod)
stroke=max(p[1] for p in slider)-min(p[1] for p in slider)
assert clearance>.39 and abs(stroke-.96)<1e-5
names={n['name']:n for n in d['nodes'] if 'name' in n}
assert sum(n.get('name')=='Eccentric crank pin' for n in d['nodes'])==1
# The only projecting eccentric pin must be a child of the rotating wheel.
pin_index=next(i for i,n in enumerate(d['nodes']) if n.get('name')=='Eccentric crank pin')
assert pin_index in names['Flywheel_Axle']['children']
hat=names['Game_TopHatSnowman_Hat']['mesh']
def triangles(i):return sum(d['accessors'][p['indices']]['count']//3 for p in d['meshes'][i]['primitives'])
assert triangles(hat)==6274
for j in range(3):assert triangles(names['Dispenser_Game_Hat_%02d'%j]['mesh'])==6274
assert triangles(names['Game_TopHatSnowman_Body']['mesh'])==21757
report={'glb_bytes':len(blob),'animation_name':animation.get('name'),'animation_seconds':8,'animated_channels':len(tracks),'embedded_images':len(d['images']),'nodes':len(d['nodes']),'verified_exported_rod_axle_clearance_m':clearance,'verified_exported_slider_stroke_m':stroke,'max_exported_pin_to_rod_alignment_error_m':max(pin_errors),'game_body_triangles':21757,'each_game_hat_triangles':6274,'checks':'GLB structure, finite accessors, index bounds, embedded resources, exact authored source split, baked animation, rod/axle depth separation'}
(OUT/'validation-report.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
