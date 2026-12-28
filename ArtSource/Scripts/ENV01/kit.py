"""Meter-scale mesh patches. Analytical UV0 and padded UV1 shelves per surface."""
from pathlib import Path
import bpy,math,json,sys
import numpy as np
from mathutils import Vector
from math import pi,tau,sin,cos,sqrt
ROOT=Path(__file__).resolve().parents[2]
assert ROOT==Path(r'D:\Projet\190627f\ArtSource')
OUT=ROOT/'Exports/ENV01'
BLEND=ROOT/'Blender/Environment/SM_ARC_Shafaq_A.blend'
LOG=ROOT/'Logs'
MAP=ROOT/'Materials/ENV01'
REND=ROOT/'Renders/ENV01'
OUT.mkdir(exist_ok=True)
REND.mkdir(exist_ok=True)
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.context.preferences.filepaths.file_preview_type='NONE'
    bpy.context.scene.unit_settings.system='METRIC'
def mat(key):
    name='M_ARC_'+key
    if name in bpy.data.materials:return bpy.data.materials[name]
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    t=m.node_tree
    bs=t.nodes.get('Principled BSDF')
    bs.location=(400,230)
    t.nodes.get('Material Output').location=(740,230)
    def node(k,x,y):
        a=t.nodes.new('ShaderNode'+k)
        a.location=(x,y)
        return a
    link=t.links.new
    def load(ch,y):
        a=node('TexImage',-840,y)
        a.image=bpy.data.images.load(str(MAP/f'T_{key}_{ch}.png'),check_existing=True)
        a.label=ch
        if ch!='BaseColor':
            a.image.colorspace_settings.name='Non-Color'
            a.image.alpha_mode='CHANNEL_PACKED'
        return a.outputs
    base=load('BaseColor',420)
    normal=load('Normal',-206)
    mask=load('MetalAO',102)
    sep=node('SeparateColor',-480,54)
    link(mask[0],sep.inputs[0])
    link(sep.outputs[0],bs.inputs['Metallic'])
    mul=node('MixRGB',-60,390)
    mul.blend_type='MULTIPLY'
    mul.inputs[0].default_value=.84
    link(base[0],mul.inputs[1]);link(sep.outputs[1],mul.inputs[2])
    link(mul.outputs[0],bs.inputs['Base Color'])
    inv=node('Math',-188,76); inv.operation='SUBTRACT'; inv.inputs[0].default_value=1
    link(mask[1],inv.inputs[1]);link(inv.outputs[0],bs.inputs['Roughness'])
    nm=node('NormalMap',-180,-208); nm.inputs[0].default_value=.86
    link(normal[0],nm.inputs['Color']);link(nm.outputs[0],bs.inputs['Normal'])
    return m

def pack(sizes):
    # Rotate for horizontal shelves. Bisect texel density with fixed UV-space gutters.
    items=sorted([(min(w,h),max(w,h),i,w<h) for i,(w,h) in enumerate(sizes)],reverse=True)
    gap=.0046
    lo,hi=0,1
    best=None
    for _ in range(24):
        k=(lo+hi)*.5
        rect=[None]*len(items)
        shelves=[]
        y=gap
        for h,w,i,rot in items:
            a,b=w*k,h*k
            if a>1-2*gap:break
            for line in shelves:
                if line[0]+a+gap<=1:break
            else:
                line=[gap,y]
                shelves.append(line)
                y+=b+gap
            if y>1:break
            rect[i]=(*line,k,rot)
            line[0]+=a+gap
        else:
            lo=k;best=rect;continue
        hi=k
    assert best
    return best
def area(p):
    return sum(a[0]*b[1]-b[0]*a[1] for a,b in zip(p,p[1:]+p[:1]))
def circle(n,r,z,cx=0,cy=0,shift=0):
    return [(cx+r*sin(tau*i/n+shift),cy-r*cos(tau*i/n+shift),z) for i in range(n)]
class Mesh:
    def __init__(self,lod):
        self.l=lod
        self.v=[];self.faces=[];self.charts=[];self.data=[]
        self.off=0
    def add(self,verts):
        i=len(self.v)
        self.v.extend([(x+self.off,y,z) for x,y,z in verts])
        return list(range(i,len(self.v)))
    def face(self,ids,xy,style=0,smooth=False,custom=None,chart=None):
        if chart is None:
            chart=len(self.charts)
            self.charts.append([])
        self.charts[chart].extend(xy)
        if custom is not None: uv=custom
        elif style:
            w=max(x for x,y in xy)-min(x for x,y in xy)
            h=max(y for x,y in xy)-min(y for x,y in xy)
            if style==4:
                uv=[(.006+.238*(x-min(a for a,b in xy))/w,.756+.238*(y-min(b for a,b in xy))/h) for x,y in xy]
            else:
                uv=[(x/(2.4 if style==1 else 4),(style-1)*.25+.012+.226*(y-min(b for a,b in xy))/h) for x,y in xy]
        else:
            uv=[(x/3.2,y/3.2) for x,y in xy]
        self.faces.append(ids)
        self.data.append((chart,xy,uv,style,smooth))
    def patch(self,rows,style=0,loop=True,smooth=False,custom=None):
        # Rows increase along V. Each strip has a continuous lightmap rectangle.
        nr,n=len(rows),len(rows[0])
        verts=[self.add(row) for row in rows]
        m=n if loop else n-1
        chart=len(self.charts);self.charts.append([])
        u=[0.];v=[0.]
        for i in range(m):
            u.append(u[-1]+sum(math.dist(row[i],row[(i+1)%n]) for row in rows)/nr)
        for a,b in zip(rows,rows[1:]):
            v.append(v[-1]+sum(math.dist(x,y) for x,y in zip(a,b))/n)
        for j in range(nr-1):
            for i in range(m):
                ij=[(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
                xy=[(u[x],v[y]) for x,y in ij]
                uv=None
                if custom:uv=[custom(x,y) for x,y in ij]
                elif style:uv=[(a/(2.4 if style==1 else 4),(style-1)*.25+.01+.23*b/v[-1]) for a,b in xy]
                self.face([verts[y][x%n] for x,y in ij],xy,style,smooth,uv,chart)
    def cap(self,row,top,style=0,stone=False):
        if not top:row=row[::-1]
        xy=[(x,y if top else -y) for x,y,z in row]
        if stone:
            ids=self.add(row)
            center=self.add([(0,0,sum(p[2] for p in row)/len(row))])[0]
            ch=len(self.charts);self.charts.append([])
            for i in range(len(row)):
                tri=[(0,0),xy[i-1],xy[i]]
                self.face([center,ids[i-1],ids[i]],tri,custom=[(.5+x*.34,.937+y*.052) for x,y in tri],chart=ch)
        else:self.face(self.add(row),xy,style)
    def solid(self,rows,style=0,smooth=False):
        self.patch(rows,style,True,smooth)
        self.cap(rows[0],False,style)
        self.cap(rows[-1],True,style)
    def box(self,x,y,z,w,d,h,style=0,b=0):
        def row(z,s):
            a,c=w/2-s,d/2-s
            return [(x-a,y-c,z),(x+a,y-c,z),(x+a,y+c,z),(x-a,y+c,z)]
        if b and self.l==0:
            b=min(b,h*.31,w*.24,d*.24)
            rows=[row(z,b),row(z+b,0),row(z+h-b,0),row(z+h,b)]
        else:rows=[row(z,0),row(z+h,0)]
        self.solid(rows,style)
    def prism(self,p,y1,y2,style=0,ends=True):
        # Counter-clockwise profile in XZ. Front normal -Y.
        if area(p)<0:p=p[::-1]
        a=[(x,y1,z) for x,z in p];b=[(x,y2,z) for x,z in p]
        self.face(self.add(a),p,style)
        self.face(self.add(b[::-1]),[(-x,z) for x,z in p[::-1]],style)
        if ends:self.patch([b,a],style)
    def disc(self,x,y,z,r,side,n=24):
        ring=[(cos(i*tau/n),sin(i*tau/n)) for i in range(n)]
        row=[(x-side*r*a,y,z+r*b) for a,b in ring]
        self.face(self.add(row),ring,4)
    def finish(self,name,coll,key='Shafaq',collision=False):
        me=bpy.data.meshes.new(name)
        me.from_pydata(self.v,[],self.faces);me.update()
        assert not me.validate(),name
        if not collision:
            boxes=[]
            for ch in self.charts:
                xs,ys=zip(*ch)
                boxes.append((min(xs),min(ys),max(xs)-min(xs),max(ys)-min(ys)))
            coords=pack([(w,h) for x,y,w,h in boxes])
            tex=[];lm=[];mi=[];sm=[]
            for ch,xy,uv,style,smooth in self.data:
                x,y,w,h=boxes[ch]
                a,b,k,rot=coords[ch]
                tex.extend(uv)
                lm.extend([(a+k*(v-y),b+k*(w-u+x)) if rot else (a+k*(u-x),b+k*(v-y)) for u,v in xy])
                mi.append(int(bool(style)));sm.append(smooth)
            for title,points in [('UV0',tex),('Lightmap',lm)]:
                me.uv_layers.new(name=title).uv.foreach_set('vector',np.array(points,'f').ravel())
            me.uv_layers.active_index=0
            me.uv_layers[0].active_render=True
            me.materials.append(mat(key))
            if any(mi):me.materials.append(mat('Kashi'))
            me.polygons.foreach_set('material_index',mi)
            me.polygons.foreach_set('use_smooth',sm)
        obj=bpy.data.objects.new(name,me);coll.objects.link(obj)
        return obj

