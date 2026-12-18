"""Build selective window / festive-bulb emission masks; preserve supplied colour atlases."""
from pathlib import Path
from PIL import Image
import re, uuid
ROOT = Path(__file__).resolve().parents[2]

def guid(path, template=None):
    meta=Path(str(path)+'.meta')
    if meta.exists():return re.search(r'guid: (\w+)',meta.read_text()).group(1)
    value=uuid.uuid4().hex
    text=Path(str(template)+'.meta').read_text() if template else 'fileFormatVersion: 2\nguid: NEW\n'
    text=re.sub(r'guid: \w+', 'guid: '+value,text,count=1)
    meta.write_text(text)
    return value

def emission(mat, texture_guid, colour='4, g: 4, b: 4'):
    s=mat.read_text()
    if '_EMISSION' not in s:
        s=s.replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _EMISSION') if 'm_ValidKeywords: []' in s else s.replace('m_ValidKeywords:\n','m_ValidKeywords:\n  - _EMISSION\n')
    s=re.sub(r'(- _EmissionMap:\n\s*m_Texture:) \{[^}]+\}',r'\1 {fileID: 2800000, guid: '+texture_guid+', type: 3}',s)
    s=re.sub(r'- _EmissionColor: \{[^}]+\}', '- _EmissionColor: {r: '+colour+', a: 1}',s)
    s=s.replace("m_LightmapFlags: 4","m_LightmapFlags: 2")
    mat.write_text(s)

# Boxes refer to the inspected 768px atlas, and only the window-colour pixels inside them emit.
regions={
 'Gingerbread_house':[(580,342,609,393),(635,332,680,417),(30,571,68,612),(77,560,119,613),(535,502,576,547),(315,356,348,413),(261,360,288,409),(349,192,375,218),(383,477,416,516),(722,331,750,380)],
 'Santas_Workshop':[(560,323,584,349),(555,385,590,413),(650,400,688,442),(677,456,703,493),(600,459,629,492),(697,539,730,567),(677,568,706,595),(247,531,270,562),(332,568,363,602),(457,575,489,611),(60,678,91,728),(40,386,71,422),(307,88,343,116),(317,35,345,61)]}
for name,boxes in regions.items():
    folder=ROOT/'Assets/ImportedChristmas'/name
    base=folder/'Source/BaseColor.png';im=Image.open(base).convert('RGB');w,h=im.size
    source=im.load();mask=Image.new('RGB',im.size);dest=mask.load();count=0
    for x0,y0,x1,y1 in boxes:
        for y in range(int(y0*h/768),int(y1*h/768)):
            for x in range(int(x0*w/768),int(x1*w/768)):
                r,g,b=[v/255 for v in source[x,y]]
                if name=='Gingerbread_house':selected=r<.19 and g<.26 and b<.25 and g>r*.72 and b>r*.6
                else:selected=r>.25 and g>.13 and r>g*1.1 and g>b*1.25
                if selected:dest[x,y]=(255,163,51);count+=1
    path=folder/'WindowEmission.png';mask.save(path)
    emission(folder/(name+'.mat'),guid(path,base))
    print(name, 'emitting pixels',count,'of',w*h)
folder=ROOT/'Assets/BaseBuilding/Frost';base=folder/'Peppermint.png';im=Image.open(base).convert('RGB')
for name,slots in [('Igloo windows',[11,12,13]),('Igloo festive bulbs',[8,9,11,15,16])]:
    mask=Image.new('RGB',im.size)
    for i in slots:mask.paste(im.crop((i*8,0,(i+1)*8,im.height)),(i*8,0))
    path=folder/(name+'.png');mask.save(path)
    mat=folder/(name+'.mat')
    if not mat.exists():mat.write_text((folder/'Peppermint.mat').read_text().replace('m_Name: Peppermint','m_Name: '+name))
    guid(mat,folder/'Peppermint.mat');emission(mat,guid(path,base))
# Keep mesh/collider IDs intact; only the two lamp-bearing renderers receive new materials.
prefab=ROOT/'Assets/BaseBuilding/Prefabs/Igloo.prefab';s=prefab.read_text();parts=re.split(r'(?=--- !u!)',s);names={}
for part in parts:
    if part.startswith('--- !u!1 '):
        key=re.search(r'&(-?\d+)',part).group(1);m=re.search(r'  m_Name: (.+)',part)
        if m:names[key]=m.group(1)
for i,part in enumerate(parts):
    if not part.startswith('--- !u!23 '):continue
    key=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',part).group(1)
    material={'Igloo dome course 2':'Igloo windows','Igloo dome course 4':'Igloo festive bulbs'}.get(names.get(key))
    if material:parts[i]=re.sub(r'(m_Materials:\n  - \{fileID: 2100000, guid: )\w+',r'\g<1>'+guid(folder/(material+'.mat')),part)
prefab.write_text(''.join(parts))
