"""TITAN | metric mesh strips, PBR hookup, selection-only export and QA."""
import bpy, math, sys, json
from pathlib import Path
from mathutils import Vector
from math import sin, cos, pi, tau
from mathutils.noise import noise

ROOT=Path(__file__).resolve().parents[1]
assert ROOT == Path(r'D:\Projet\190627f\ArtSource')
ID='SM_ARC_SunfallPillar_A'
MATERIALS={}
TILE={'Ivory':1.62,'Electrum':.54,'Lichen':.45,'Drum':3.04}
def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    bpy.context.preferences.filepaths.file_preview_type='NONE'
    bpy.context.scene.unit_settings.system='METRIC'
    bpy.context.scene.unit_settings.scale_length=1
def material(key):
    if key in MATERIALS: return MATERIALS[key]
    m=bpy.data.materials.new('M_ARC_'+key)
    m.use_nodes=True
    tree=m.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.location=(140,240)
    tree.nodes.get('Material Output').location=(495,245)
    def node(t,x,y):
        a=tree.nodes.new('ShaderNode'+t)
        a.location=(x,y)
        return a
    link=tree.links.new
    def tex(s,y):
        a=node('TexImage',-660,y)
        a.image=bpy.data.images.load(str(ROOT/'Materials'/f'T_{key}_{s}.png'),check_existing=True)
        a.label=s
        if s!='BaseColor':
            a.image.colorspace_settings.name='Non-Color'
            a.image.alpha_mode='CHANNEL_PACKED'
        return a
    base=tex('BaseColor',440)
    link(base.outputs[0],bs.inputs['Base Color'])
    ms=tex('MetallicSmoothness',125)
    inv=node('Math',-245,75)
    inv.operation='SUBTRACT'
    inv.inputs[0].default_value=1
    link(ms.outputs[1],inv.inputs[1])
    link(inv.outputs[0],bs.inputs['Roughness'])
    link(ms.outputs[0],bs.inputs['Metallic'])
    bump=node('NormalMap',-210,-195)
    bump.inputs['Strength'].default_value=.84
    link(tex('Normal',-200).outputs[0],bump.inputs['Color'])
    link(bump.outputs[0],bs.inputs['Normal'])
    MATERIALS[key]=m
    return m

Z=Vector((0,0,1))
def rad(t): return Vector((sin(t),-cos(t),0))
def tan(t): return Vector((cos(t),sin(t),0))
def pt(t,r,z): return rad(t)*r+Z*z

class Part:
    def __init__(self,name,mat='Ivory'):
        self.name,self.mat,self.tile=name,mat,TILE[mat]
        self.v,self.f,self.uv,self.smooth=[],[],[],[]
        self.phase=0
    def vert(self,p):
        self.v.append(Vector(p))
        return len(self.v)-1
    def face(self,ids,uv,smooth=True):
        self.f.append(ids)
        self.uv.extend(uv)
        self.smooth.append(smooth)
    def grid(self,rows,wrap=True,drum=False,smooth=True):
        """U across each row. V by arc length. Duplicate seam UVs without splitting vertices."""
        nv=len(rows)
        nu=len(rows[0])
        base=len(self.v)
        width=nu if wrap else nu-1
        dist=[0.]
        for i in range(width):
            dist.append(dist[-1]+sum((r[(i+1)%nu]-r[i]).length for r in rows)/nv/self.tile)
        def idx(i,j): return base+j*nu+i%nu
        for row in rows: self.v.extend(row)
        self.phase+=1
        dv=(self.phase*.381966+sum(map(ord,self.name))*.1732)%1.
        for j in range(nv-1):
            step=sum((p-q).length for p,q in zip(rows[j],rows[j+1]))/nu/self.tile
            for i in range(width):
                corners=((i,j),(i+1,j),(i+1,j+1),(i,j+1))
                uv=[(x/width,(rows[y][x%nu].z-.72)/3.03) if drum else (dist[x],dv+(y-j)*step) for x,y in corners]
                self.face([idx(x,y) for x,y in corners],uv,smooth)
            dv+=step
        return [idx(i,0) for i in range(nu)],[idx(i,nv-1) for i in range(nu)]
    def lid(self,ids,top=True):
        if not top: ids=ids[::-1]
        self.face(ids,[(self.v[i].x/self.tile,(1 if top else -1)*self.v[i].y/self.tile) for i in ids],False)
    def pipe(self,points,radii,sides=7,capped=True):
        """Transport a circular section down an arbitrary centreline."""
        rows=[]
        axis=None
        for i,p in enumerate(points):
            d=(points[min(i+1,len(points)-1)]-points[max(i-1,0)]).normalized()
            if axis is None: axis=Z if abs(d.z)<.88 else Vector((1,0,0))
            b=d.cross(axis).normalized()
            axis=b.cross(d)
            r=radii[i] if isinstance(radii,list) else radii
            rows.append([p+r*(axis*cos(tau*k/sides)+b*sin(tau*k/sides)) for k in range(sides)])
        low,high=self.grid(rows)
        if capped:
            for ids,p,sign in [(low,points[0],-1),(high,points[-1],1)]:
                if sign<0: ids=ids[::-1]
                end_radius=radii[0 if sign<0 else -1] if isinstance(radii,list) else radii
                self.face(ids,[(end_radius/self.tile*cos(tau*k/sides),end_radius/self.tile*sin(tau*k/sides)) for k in range(sides)],False)
    def finish(self,collection):
        if not self.v: return
        mesh=bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.v,[],self.f)
        mesh.update()
        assert not mesh.validate(),self.name
        layer=mesh.uv_layers.new(name='UV0')
        layer.uv.foreach_set('vector',[c for pt in self.uv for c in pt])
        mesh.polygons.foreach_set('use_smooth',self.smooth)
        mesh.materials.append(material(self.mat))
        obj=bpy.data.objects.new(self.name,mesh)
        collection.objects.link(obj)
        return obj

def collection(name,parent=None):
    c=bpy.data.collections.new(name)
    (parent or bpy.context.scene.collection).children.link(c)
    return c

def metrics(objects):
    import numpy as np
    stats={}
    bounds=[]
    for o in objects:
        if o.type!='MESH': continue
        me=o.data
        me.calc_loop_triangles()
        count=len(me.loop_triangles)
        areas=np.empty(count,dtype='f')
        me.loop_triangles.foreach_get('area',areas)
        loops=np.empty(count*3,dtype='i')
        me.loop_triangles.foreach_get('loops',loops)
        uv=np.empty(len(me.loops)*2,dtype='f')
        me.uv_layers.active.uv.foreach_get('vector',uv)
        assert np.isfinite(uv).all()
        a,b,c=uv.reshape(-1,2)[loops].reshape(count,3,2).transpose(1,0,2)
        x,y=(b-a).T
        u,v=(c-a).T
        det=(x*v-y*u)*.5
        stats[o.name]=dict(triangles=count,zeroArea=int((areas<1e-12).sum()),zeroUV=int((abs(det)<1e-13).sum()),mirrored=int((det<0).sum()),uvMin=round(float(uv.min()),3),uvMax=round(float(uv.max()),3))
        bounds.extend([tuple(o.matrix_world@Vector(p)) for p in o.bound_box])
    b=np.array(bounds)
    return dict(triangles=sum(d['triangles'] for d in stats.values()),bounds=[b.min(0).round(5).tolist(),b.max(0).round(5).tolist()],parts=stats)

def export(asset):
    """Make an evaluated copy, consolidate by material and discard copies after FBX export."""
    bpy.context.view_layer.update()
    report=metrics(asset.all_objects)
    print(json.dumps(report),flush=True)
    (ROOT/'Logs'/'source.json').write_text(json.dumps(report,indent=2))
    bpy.ops.object.select_all(action='DESELECT')
    copies=[]
    for o in asset.all_objects:
        other=o.copy()
        other.data=o.data.copy()
        bpy.context.scene.collection.objects.link(other)
        other.select_set(True)
        copies.append(other)
    bpy.context.view_layer.objects.active=copies[0]
    bpy.ops.object.join()
    single=bpy.context.object
    single.name=ID
    bpy.ops.export_scene.fbx(filepath=str(ROOT/'Exports'/(ID+'.fbx')),use_selection=True,object_types={'MESH'},use_triangles=True,mesh_smooth_type='OFF',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,path_mode='RELATIVE',colors_type='NONE')
    bpy.data.objects.remove(single,do_unlink=True)
    bpy.data.orphans_purge(do_recursive=True)

