"""Bake fitted opaque briefs into the existing UV atlas from model-space coverage."""
import numpy as np

def paint_knickers(mesh, image):
    w,h=image.size
    rgba=np.array(image.pixels[:],dtype=np.float32).reshape(h,w,4)
    original=rgba.copy(); dress=[]
    coverage=np.zeros((h,w),dtype=bool)
    for tri in mesh.loop_triangles:
        positions=np.array([mesh.vertices[i].co[:] for i in tri.vertices])
        midpoint=positions.mean(axis=0)
        if -.18<midpoint[2]<.02:
            uv_mid=np.array([mesh.uv_layers.active.data[i].uv[:] for i in tri.loops]).mean(axis=0)
            sample=original[int(uv_mid[1]*h)%h,int(uv_mid[0]*w)%w,:3]
            if sample[1]>sample[0]*1.12 and sample[0]>sample[2]*1.4:
                dress.append(sample.copy())
        if positions[:,2].max()<-.19 or positions[:,2].min()>-.025: continue
        uv=np.array([mesh.uv_layers.active.data[i].uv[:] for i in tri.loops])*[w,h]-.5
        lo=np.maximum(np.floor(uv.min(axis=0)).astype(int),0);hi=np.minimum(np.ceil(uv.max(axis=0)).astype(int),[w-1,h-1])
        if np.any(hi<lo):continue
        a,b,c=uv;den=(b[1]-c[1])*(a[0]-c[0])+(c[0]-b[0])*(a[1]-c[1])
        if abs(den)<1e-8:continue
        xx,yy=np.meshgrid(np.arange(lo[0],hi[0]+1),np.arange(lo[1],hi[1]+1))
        u=((b[1]-c[1])*(xx-c[0])+(c[0]-b[0])*(yy-c[1]))/den
        v=((c[1]-a[1])*(xx-c[0])+(a[0]-c[0])*(yy-c[1]))/den;t=1-u-v
        p=u[...,None]*positions[0]+v[...,None]*positions[1]+t[...,None]*positions[2]
        lower=-.165+.035*np.minimum(abs((p[...,0]+.025)/.13),1)**1.7
        region=(p[...,2]>lower)&(p[...,2]<-.025)&(abs(p[...,0]+.025)<.15)
        src=original[yy,xx,:3]
        skin=(src[...,0]>src[...,1]*1.16)&(src[...,1]>src[...,2]*1.12)
        mask=(u>=-.002)&(v>=-.002)&(t>=-.002)&region&skin
        coverage[yy[mask],xx[mask]]=True
    # A few source UV islands overlap. Give the pelvis its own atlas half so
    # recolouring it cannot also recolour the arms or waistband.
    for polygon in mesh.polygons:
        center=sum((mesh.vertices[i].co for i in polygon.vertices), __import__("mathutils").Vector())/len(polygon.vertices)
        pelvis=(-.21<center.z<-.025 and abs(center.x+.025)<.15 and center.y>-.005)
        for index in polygon.loop_indices:
            uv=mesh.uv_layers.active.data[index].uv
            uv.x=(uv.x+(1 if pelvis else 0))*.5
    # Pad the painted islands to avoid fine skin-coloured texture seams.
    for _ in range(2):
        coverage=coverage|np.roll(coverage,1,0)|np.roll(coverage,-1,0)|np.roll(coverage,1,1)|np.roll(coverage,-1,1)
    # Sample the actual olive dress paint rather than choosing a new green.
    dress_colour=np.median(np.array(dress),axis=0)
    base_shade=np.median(original[coverage,:3].mean(axis=1))
    shade=np.clip(original[:,:,:3].mean(axis=2)/base_shade,.65,1.35)
    colour=dress_colour[None,None,:]*shade[:,:,None]
    print('PIXIE_DRESS_COLOUR',dress_colour.tolist())
    rgba[coverage,:3]=colour[coverage];rgba[coverage,3]=1
    import bpy
    painted=bpy.data.images.new("Pixie fitted briefs",width=w*2,height=h,alpha=True)
    atlas=np.concatenate([original,rgba],axis=1)
    painted.pixels=atlas.ravel().tolist()
    painted.update()
    print('PIXIE_PAINTED_TEXELS',int(coverage.sum()))
    return painted
