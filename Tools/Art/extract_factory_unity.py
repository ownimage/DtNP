"""Extract the authored factory GLB into native Unity authoring inputs (no plugin)."""
import json,struct,hashlib
from pathlib import Path
root=Path(__file__).resolve().parents[2]
source=root/'ArtSource/SnowmanFactory/SnowmanFactory.glb';blob=source.read_bytes()
out=root/'Assets/Buildings/SnowmanFactory/Source';out.mkdir(parents=True,exist_ok=True)
chunks={};at=12
while at<len(blob):
    n,t=struct.unpack_from('<II',blob,at);chunks[t]=blob[at+8:at+8+n];at+=8+n
d=json.loads(chunks[0x4e4f534a]);binary=chunks[0x004e4942]
def read(i):
    a=d['accessors'][i];v=d['bufferViews'][a['bufferView']];n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
    f='<'+{5126:'f',5125:'I',5123:'H',5121:'B'}[a['componentType']]*n
    offset=v.get('byteOffset',0)+a.get('byteOffset',0);stride=v.get('byteStride',struct.calcsize(f))
    return [struct.unpack_from(f,binary,offset+k*stride) for k in range(a['count'])]
parents={c:i for i,n in enumerate(d['nodes']) for c in n.get('children',[])}
skip=set()
def discard(i):
    skip.add(i)
    for c in d['nodes'][i].get('children',[]):discard(c)
for i,n in enumerate(d['nodes']):
    if n.get('name') in ['Demo_Snowman_Output','Output_Spawn_Point']:discard(i)
nodes=[];used=set()
for i,n in enumerate(d['nodes']):
    if i in skip:continue
    assert 'matrix' not in n
    p=n.get('translation',[0,0,0]);q=n.get('rotation',[0,0,0,1]);m=n.get('mesh',-1)
    nodes.append({'id':i,'parent':parents.get(i,-1),'name':n.get('name',str(i)),'mesh':m,'p':[-p[0],p[1],p[2]],'q':[q[0],-q[1],-q[2],q[3]],'s':n.get('scale',[1,1,1])})
    if m>=0:used.add(m)
meshes=[]
for i in sorted(used):
    primitive,=d['meshes'][i]['primitives'];a=primitive['attributes'];p=read(a['POSITION']);normal=read(a['NORMAL']);uv=read(a['TEXCOORD_0']) if 'TEXCOORD_0' in a else [(0,0)]*len(p)
    ids=[v[0] for v in read(primitive['indices'])]
    with (out/('Mesh%03d.meshdata'%i)).open('wb') as f:
        f.write(struct.pack('<3i',0x4d494e45,len(p),len(ids)))
        for v,n,t in zip(p,normal,uv):f.write(struct.pack('<8f',-v[0],v[1],v[2],-n[0],n[1],n[2],t[0],1-t[1]))
        for k in range(0,len(ids),3):f.write(struct.pack('<3i',ids[k],ids[k+2],ids[k+1]))
    meshes.append({'id':i,'material':primitive['material']})
materials=[]
for i,m in enumerate(d['materials']):
    p=m.get('pbrMetallicRoughness',{})
    materials.append({'name':m.get('name',str(i)),'color':p.get('baseColorFactor',[1,1,1,1]),'metallic':p.get('metallicFactor',1),'roughness':p.get('roughnessFactor',1),'gameTexture':'baseColorTexture' in p})
tracks=[]
for c in d['animations'][0]['channels']:
    node=c['target']['node']
    if node in skip:continue
    s=d['animations'][0]['samplers'][c['sampler']];path=c['target']['path'];values=[]
    for row in read(s['output']):
        if path=='translation':row=(-row[0],row[1],row[2])
        elif path=='rotation':row=(row[0],-row[1],-row[2],row[3])
        values.extend(row)
    tracks.append({'node':node,'property':path,'times':[v[0] for v in read(s['input'])],'values':values})
manifest={'sha256':hashlib.sha256(blob).hexdigest(),'nodes':nodes,'meshes':meshes,'materials':materials,'tracks':tracks}
(out/'Factory.json').write_text(json.dumps(manifest,separators=(',',':')))
print('FACTORY_UNITY_EXTRACTED',len(nodes),'nodes',len(meshes),'meshes',len(tracks),'tracks')
