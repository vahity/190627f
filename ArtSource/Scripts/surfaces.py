"""Deterministic CPU texture baker. Only Blender's bundled numpy is required."""
import numpy as np
from pathlib import Path
import zlib, struct, math
from random import Random

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Materials'
def png(path, data):
    h,w,c = data.shape
    def chunk(key, value):
        return struct.pack('>I',len(value))+key+value+struct.pack('>I',zlib.crc32(key+value))
    rows = np.zeros((h,w*c+1),np.uint8)
    rows[:,1:] = np.uint8(np.clip(data[::-1],0,1)*255+.5).reshape(h,-1)
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,2 if c==3 else 6,0,0,0))+chunk(b'IDAT',zlib.compress(rows.tobytes(),4))+chunk(b'IEND',b''))

def noise(rng,n,x,y=None):
    """Cubic interpolation on a periodic lattice."""
    def grid(k):
        a=np.arange(n,dtype='f')*(k/n)
        j=a.astype('i')
        t=a-j.astype('f')
        return j,(j+1)%k,t*t*(3-2*t)
    a,b,u=grid(x)
    c,d,v=grid(y or x)
    r=rng.standard_normal((y or x,x),dtype='f')
    t=r[:,a]*(1-u)+r[:,b]*u
    return t[c]*(1-v[:,None])+t[d]*v[:,None]
def sat(x):
    return np.clip(x,0,1)
def mix(a,b,x):
    return a+(b-a)*x[...,None]
def color(*c):
    return np.array(c,dtype='f')/255.

def faults(n,seed,shaft):
    rng=Random(seed)
    field=np.zeros((n,n),'f')
    def edge(p,q,w,jitter):
        x,y=p
        a,b=q
        if math.hypot(a-x,b-y)>5:
            j=rng.uniform(-jitter,jitter)
            mid=((x+a)*.5+(y-b)*j,(y+b)*.5+(a-x)*j)
            edge(p,mid,w,jitter*.93)
            edge(mid,q,w*rng.uniform(.8,1.08),jitter*.93)
            return
        r=math.ceil(2*w+2)
        i=np.arange(int(min(x,a))-r,int(max(x,a))+r+1)
        k=np.arange(int(min(y,b))-r,int(max(y,b))+r+1)[:,None]
        t=sat(((i-x)*(a-x)+(k-y)*(b-y))/((a-x)**2+(b-y)**2+.00001))
        dist=np.hypot(i-x-t*(a-x),k-y-t*(b-y))
        idx=(k%n,i%n)
        field[idx]=np.maximum(field[idx],sat(1-dist/(w+.6))**.6+.18*sat(1-dist/(2*w+1.5)))
    def branch(x,y,theta,size,w,depth):
        for j in range(6):
            theta+=rng.uniform(-.72,.72)
            length=size*rng.uniform(.08,.26)
            a,b=x+length*math.cos(theta),y+length*math.sin(theta)
            edge((x,y),(a,b),w*(1-j*.144),.28)
            if depth and j in (1,3):
                branch(a,b,theta+rng.choice([-1,1])*rng.uniform(.65,1.35),size*.52,w*.58,depth-1)
            x,y=a,b
    if shaft:
        for x,y,t,s,w in [(.42,.996,-1.23,.38,4),(.56,.02,1.87,.29,3.8),(.76,.97,-2.14,.36,3),(.11,.01,1.28,.34,4),(.34,.48,-.5,.15,1.8),(.82,.43,1.5,.16,2),(.04,.94,-1.4,.15,2.4)]:
            branch(x*n,y*n,t,s*n,w,2)
    else:
        for i in range(6):
            branch(rng.random()*n,rng.random()*n,rng.random()*6.28,n*.26,rng.uniform(1,2.35),2)
    return field

def bake(name,n,seed):
    print('Baking',name,n,flush=True)
    rng=np.random.default_rng(seed)
    def N(x,y=None):
        return noise(rng,n,x,y)
    shaft=name=='Drum'
    k=n//512
    grain=rng.standard_normal((n,n),dtype='f')
    broad=.68*N(3*k)+.43*N(7*k)+.29*N(17*k)+.19*N(39*k)+.12*N(84*k)
    fine=.55*N(68*k)+.42*N(130*k)+.37*N(256*k)+.25*grain
    pores=sat((-fine-1.09)*2.1)*sat(.58+.48*broad+.32*N(20*k))
    patina=.43*N(9*k)+.36*N(24*k)+.3*N(47*k)+.22*fine
    if name=='Electrum':
        tarnish=sat((patina+.55*broad-.23)*1.3)
        rgb=mix(color(219,166,83),color(99,67,35),tarnish)
        oxide=sat((patina+.46*broad-.93)*3)
        rgb=mix(rgb,color(56,95,85),oxide)
        rgb+=(fine*.043+grain*.022-pores*.12)[...,None]
        rough=.32+.29*tarnish+.08*fine+.1*oxide
        metal=.97-.86*oxide-.21*tarnish
        height=.15*fine-.42*pores+.13*N(6,140)
    elif name=='Lichen':
        rgb=mix(color(39,44,23),color(141,150,71),sat(.45+.28*broad+.37*fine))
        rough=.89+.06*fine
        metal=grain*0
        height=fine*1.25+.46*grain+.39*N(34)
    else:
        u=np.arange(n,dtype='f')/n
        v=u[:,None]
        strata=N(7*k,52*k)
        drip=N(57*k,4*k)*.4+N(127*k,7*k)*.23
        vein=np.exp(-np.abs(broad+strata*.052+fine*.045)*22)*sat(patina+.33)
        fissure=faults(n,seed,shaft)
        pock=sat((-patina-.86)*2.5)*sat(fine+.57)
        soil=sat(.235+.24*broad+.21*patina+.06*strata+.12*drip)
        if shaft:
            # Flute bottoms, run-off at the neck and capillary staining at the foot.
            valley=(.5-.5*np.cos(2*np.pi*20*u))**2
            wet=sat(1-v*6)+sat(v*9-8)
            soil=sat(soil+.18*valley+wet*(.49+.43*drip))
            moss=sat((wet*.92+.48*patina+.19*drip+.19*fine+.15*valley-.84)*4)
        else:
            moss=sat((patina+.26*broad+.19*fine-1.32)*3)
        rgb=mix(color(224,214,190),color(128,108,80),soil)
        rgb+=(.041*fine+.023*grain+.019*strata-.27*pores-.17*pock-.085*vein)[...,None]
        rgb=mix(rgb,color(45,35,25),sat(fissure*(1.38 if shaft else .84)))
        rgb=mix(rgb,mix(color(48,55,26),color(115,119,51),sat(.62+fine*.45)),moss)
        rough=.71+soil*.12+fine*.065+moss*.07
        metal=grain*0
        height=broad*1.6+.29*fine+.085*grain-.93*pores-.75*pock-(2.8 if shaft else 1.65)*fissure+.67*moss-.13*vein
    dx,dy=[(np.roll(height,1,axis=i)-np.roll(height,-1,axis=i))*.5 for i in (1,0)]
    normal=np.stack([dx,dy,np.ones_like(dy)],axis=2)
    normal*=.5/np.linalg.norm(normal,axis=2)[...,None]
    png(OUT/f'T_{name}_BaseColor.png',rgb)
    png(OUT/f'T_{name}_Normal.png',normal+.5)
    png(OUT/f'T_{name}_MetallicSmoothness.png',np.stack([metal,metal,metal,1-rough],axis=2))

if __name__=='__main__':
    for job in [('Ivory',1024,432),('Electrum',512,772),('Lichen',512,111),('Drum',2048,865)]:
        bake(*job)

