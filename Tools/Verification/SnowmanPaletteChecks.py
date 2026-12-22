"""Check the calibrated coat/button atlas samples without opening a desktop window.

Run from the repository: python Tools/Verification/SnowmanPaletteChecks.py
An optional first argument saves the compact JSON report. This checks texels,
not rendered appearance or physical-device acceptance.
"""
from pathlib import Path
from PIL import Image
import struct,json,sys

root=Path(__file__).resolve().parents[2];report={}
for rigged in [False,True]:
    folder=root/('Assets/Characters/TopHatSnowman/Source' if rigged else 'Assets/Characters/SnowmanTextured/Source')
    if rigged:
        raw=(folder/'TopHatSnowman.rigdata').read_bytes();_,n,ni,*_=struct.unpack_from('<6i',raw)
        verts=[struct.unpack_from('<8f4i4f',raw,24+i*64) for i in range(n)]
        points=list(struct.iter_unpack('<3f',(folder/'TopHatSnowman.restpose').read_bytes()))
    else:
        raw=(folder/'Snowman.meshdata').read_bytes();_,n,ni=struct.unpack_from('<3i',raw)
        verts=[struct.unpack_from('<8f',raw,12+i*32) for i in range(n)];points=[v[:3] for v in verts]
    original=Image.open(folder/('TopHatSnowman-BaseColor.png' if rigged else 'Snowman-BaseColor.png')).convert('RGB')
    changed=Image.open(root/'Assets/Resources'/('NorthPoleTopHatOpponent.png' if rigged else 'NorthPoleSnowmanOpponent.png')).convert('RGB')
    assert original.size==changed.size
    low=min(p[1] for p in points);high=max(p[1] for p in points);left=min(p[0] for p in points);right=max(p[0] for p in points)
    groups={'coat':[],'buttons':[]} if rigged else {'lower_button':[],'upper_button':[]}
    for p,v in zip(points,verts):
        y=(p[1]-low)/(high-low);x=abs(p[0]-(left+right)/2)/(right-left)
        uv=(min(original.width-1,max(0,int(v[6]*original.width))),min(original.height-1,max(0,int((1-v[7])*original.height))))
        r,g,b=original.getpixel(uv);after=changed.getpixel(uv)
        gold=r>g*.8 and g>b*1.25 and max(r,g,b)-min(r,g,b)>35
        if rigged:
            if .12<y<.66 and x<.23 and gold:groups['buttons'].append(after)
            if .12<y<.66 and b>r*1.2 and b>g*1.1 and b-min(r,g)>30:groups['coat'].append(after)
        elif x<.15 and gold:
            if .12<y<.20:groups['lower_button'].append(after)
            if .32<y<.44:groups['upper_button'].append(after)
    report['top_hat' if rigged else 'normal']={name:{'samples':len(values),'dark':sum(max(v)<64 for v in values),'max_channel':max((max(v) for v in values),default=0)} for name,values in groups.items()}
print(json.dumps(report))
if len(sys.argv)>1:Path(sys.argv[1]).write_text(json.dumps(report,indent=2))
assert all(v['samples']>0 and v['dark']==v['samples'] for group in report.values() for v in group.values()),'A calibrated coat/button sample remains coloured'
