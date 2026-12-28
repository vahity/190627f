"""Bake original Sunfall relief and shared stone and mosaic trim maps."""
import bpy,sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from surfaces import png,noise,sat,ROOT,faults
from mathutils.bvhtree import BVHTree
import numpy as np
out=ROOT/'Materials/ENV01'
out.mkdir(exist_ok=True)
def write(key,base,h,m,s,ao,normal=None):
    slope=[]
    for ax in (1,0):
        slope.append((np.roll(h,1,ax)-np.roll(h,-1,ax))*.5)
    vec=np.stack((*slope,np.ones_like(h)),axis=2)
    if normal is not None: vec[:,:,:2]+=normal[:,:,:2]*.74
    vec/=np.linalg.norm(vec,axis=2)[...,None]
    for ch,a in [('BaseColor',base),('Normal',vec*.5+.5),('MetalAO',np.stack([m,ao,h*0,s],axis=2))]:
        png(out/f'T_{key}_{ch}.png',a)
def read(key,ch):
    img=bpy.data.images['T_'+key+'_'+ch+'.png']
    a=np.empty(img.size[0]*img.size[1]*4,dtype='f')
    img.pixels.foreach_get(a)
    return a.reshape(img.size[1],img.size[0],4)
def pillar():
    bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Blender/Architecture/SM_ARC_SunfallPillar_A.blend'),load_ui=False)
    verts=[]; tris=[]; coords=[]; mats=[]
    names=['Ivory','Electrum','Drum','Lichen']
    for obj in bpy.data.collections['ARC | Sunfall'].all_objects:
        me=obj.data
        me.calc_loop_triangles()
        off=len(verts)
        verts.extend([tuple(v.co) for v in me.vertices])
        uv=me.uv_layers[0].data
        for tri in me.loop_triangles:
            tris.append([i+off for i in tri.vertices])
            coords.append([tuple(uv[i].uv) for i in tri.loops])
            mats.append(names.index(me.materials[0].name[6:]))
    assert len(tris)==156198
    tree=BVHTree.FromPolygons(verts,tris,all_triangles=True)
    fac=np.array(verts,'f')[tris]
    coords=np.array(coords,'f')
    mats=np.array(mats)
    n=2048
    # Reserve the top eighth for a planar cap and unbroken stone along the crown.
    rows=1792
    t=((np.arange(n,dtype='f')+.5)/n-.5)*np.pi*2
    dx,dy=np.sin(t),-np.cos(t)
    rays=[(1.43*x,1.43*y,(-x,-y,0)) for x,y in zip(dx.tolist(),dy.tolist())]
    idx=np.zeros((rows,n),'i')
    r=np.zeros((rows,n),'f')
    for j in range(rows):
        z=4.09*(j+.5)/rows
        if j%256==0: print('Relief row',j,flush=True)
        for i,(x,y,d) in enumerate(rays):
            _,_,k,dist=tree.ray_cast((x,y,z),d,1.43)
            if k is None: k,dist=0,.88
            idx[j,i]=k
            r[j,i]=1.43-dist
    np.save(ROOT/'Temp/ENV01-depth.npy',r)
    uv=np.zeros((n,n,2),'f')
    mat=np.zeros((n,n),'i')
    mat[:rows]=mats[idx]
    for j in range(0,rows,64):
        sel=idx[j:j+64]
        z=4.09*(np.arange(j,j+64,dtype='f')+.5)/rows
        p=np.stack([r[j:j+64]*dx,r[j:j+64]*dy,np.broadcast_to(z[:,None],sel.shape)],axis=2)
        a,b,c=fac[sel].transpose(2,0,1,3)
        dot=lambda x,y:(x*y).sum(2)
        u,v,w=b-a,c-a,p-a
        det=np.cross(u,v)
        den=np.maximum(1e-22,dot(det,det))
        l=dot(np.cross(w,v),det)/den
        m=dot(np.cross(u,w),det)/den
        uv[j:j+64]=(coords[sel]*np.stack([1-l-m,l,m],axis=2)[...,None]).sum(2)
    uv[rows:,:,0]=np.arange(n)/512
    uv[rows:,:,1]=np.arange(n-rows)[:,None]/256
    base=np.empty((n,n,3),'f')
    normal=np.empty_like(base)
    metal=np.zeros((n,n),'f')
    smooth=metal.copy()
    for i,name in enumerate(names):
        valid=(mat==i)
        al=read(name,'BaseColor')
        x,y=((uv[valid]%1*al.shape[0]).astype('i')%al.shape[0]).T
        base[valid]=np.maximum(al[y,x,:3],0)**(1/2.2)
        normal[valid]=read(name,'Normal')[y,x,:3]*2-1
        mask=read(name,'MetallicSmoothness')[y,x]
        metal[valid]=mask[:,0]
        smooth[valid]=mask[:,3]
    # Horizon occlusion and residual height relative to smoothed low frequency form.
    occ=np.zeros_like(r)
    for step in (3,9,24,51):
        for axis in (0,1):
            for d in (-step,step):
                occ+=sat((np.roll(r,d,axis)-r)/(.003*step)-.12)/16
    ao=np.ones_like(metal)
    ao[:rows]=np.clip(1-1.42*occ,.32,1)
    h=np.zeros_like(metal)
    smooth_r=r.copy()
    for step in (1,2,4,8):
        for ax in (0,1):
            smooth_r=.5*smooth_r+.25*(np.roll(smooth_r,step,ax)+np.roll(smooth_r,-step,ax))
    h[:rows]=np.clip((r-smooth_r)*159,-3,3)
    write('SunfallQ',base,h,metal,smooth,ao,normal)
def bridge():
    n=1024
    rng=np.random.default_rng(744)
    def N(x,y=None): return noise(rng,n,x,y)
    y,x=np.mgrid[0:n,0:n].astype('f')/n
    broad=.65*N(7)+.39*N(16)+.28*N(31)+.145*N(82)
    fine=N(310)*.41+N(143)*.35+rng.standard_normal(x.shape,dtype='f')*.45
    pits=sat(-fine-1.03)
    yy=y*8+.007*broad+.004*fine
    xx=x*4+.5*(np.floor(yy)%2)+.003*broad+.003*fine
    dist=np.minimum(abs((xx+.5)%1-.5)*2,abs((yy+.5)%1-.5))
    joint=sat(1-dist*26)
    block=rng.random((8,4),dtype='f')[np.floor(yy).astype(int)%8,np.floor(xx).astype(int)%4]
    stain=sat(.21+.21*broad+.13*N(68,6)-.2*N(13))
    fissure=faults(n,306,False)
    drip=sat(.49*N(76,4)+.48*N(15,9)+.2*fine-.61)
    light=.98+.061*fine+.048*broad-.25*pits-.12*block-.32*joint-.27*stain-.37*fissure-.15*drip
    base=light[:,:,None]*np.array([.942,.844,.698],'f')
    h=.22*fine+.27*broad-1.45*pits-1.87*joint-.33*block-1.76*fissure
    write('Shafaq',base,h,x*0,.25+.065*fine,1-.42*joint-.38*pits-.21*fissure)
    # Trim sections from bottom to top. Star lattice, hammered gold, glazed ribs, sun.
    u=(x*4)%1-.5
    v=(y*4)%1-.5
    r=np.hypot(u,v)
    a=np.arctan2(v,u)
    star=np.minimum(np.maximum(abs(u),abs(v)),np.maximum(abs(u+v),abs(u-v))*.7071)
    edge=np.minimum(abs(star-.26),abs(star-.31))
    edge=np.minimum(edge,abs(abs(v)-.428))
    rays=r-.266-.091*np.cos(a*16)
    band=np.floor(y*4)
    glaze=(band==2)
    line=np.minimum(abs((x*32)%1-.5),abs((y*32)%1-.5))
    g=np.where(band==0,(edge<.014)|(r<.088)|(abs(v)>.466),np.where(band==1,True,np.where(glaze,False,(rays<0)|(abs(r-.41)<.017))))
    turquoise=np.where(band==0,(star<.26)^(abs(u)+abs(v)>.62),glaze|(r<.443))
    base=np.where(turquoise[...,None],[.081,.51,.53],[.046,.145,.286])
    base=np.where(((band==0)&(abs(star-.285)<.013))[...,None],[.89,.83,.68],base)
    base=np.where(g[...,None],[.872,.611,.242],base)
    groove=np.where(glaze,sat(1-line*11),np.where(band==0,sat(1-edge*39),0))
    patina=sat(-broad+fine*.4-.52)
    base*= (1+.045*fine+.075*broad-.19*pits-.29*groove-.18*patina)[...,None]
    relief=(band==3)*(.72*g+.66*sat(1-abs(r-.41)*51)+.95*sat(1-r*6))
    h=.15*fine-.48*pits+.43*g-1.36*groove+glaze*.43*np.cos(x*32*np.pi)+relief
    write('Kashi',base,h,g*.83*(1-patina*.65),.58+.056*fine-.19*patina,1-.41*groove-.29*pits-.25*(band==3)*sat(1-abs(rays-.012)*53))
pillar()
bridge()
print('MAPS READY')

