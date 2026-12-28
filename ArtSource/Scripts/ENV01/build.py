import sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from crossing import *
from mathutils.noise import noise

def sunfall(m):
    depth=np.load(ROOT/'Temp/ENV01-depth.npy')
    l=m.l
    n=[80,40,16][l]
    levels=[
    [0,.03,.13,.175,.183,.22,.266,.303,.351,.364,.416,.432,.472,.507,.541,.575,.601,.622,.645,.692,.725,.771,.791,.828,.86,.932,1.,1.067,1.119,1.168,1.23,1.34,1.44,1.62,1.81,2.035,2.12,2.237,2.39,2.47,2.756,2.95,3.142,3.28,3.39,3.48,3.57,3.663,3.74,3.79,3.83,3.903,3.962,4.0,4.04,4.065],
    [0,.03,.14,.18,.246,.35,.404,.46,.54,.615,.69,.76,.83,.95,1.084,1.21,1.41,1.61,1.94,2.115,2.232,2.361,2.611,2.96,3.27,3.499,3.68,3.79,3.843,3.94,4.025,4.065],
    [0,.032,.162,.213,.363,.43,.603,.706,.797,1.026,1.38,1.716,2.41,3.02,3.53,3.78,3.927,4.04,4.065]][l]
    ts=[tau*(i/n-.5) for i in range(n)]
    rows=[]
    for z in levels:
        j=min(1791,int(z*1792/4.09))
        values=depth[max(j-2,0):j+3].mean(axis=0)
        if z>4.059:values=depth[1768]
        row=[]
        for i,t in enumerate(ts):
            k=round(i*2048/n)
            e=[5,14,39][l]
            radius=values[k]
            if z>=.36:
                q=values[(np.arange(k-e,k+e+1)%2048)]
                radius=.64*q.mean()+.36*np.percentile(q,75)
            if z<.36 and l==2:radius=min(radius,1.115)
            row.append((radius*sin(t),-radius*cos(t),z))
        rows.append(row)
    m.patch(rows,0,True,True,lambda i,j:(i/n,.001+levels[j]/4.09*.872))
    m.cap(rows[0],False,stone=True)
    def height(x,y):
        p=Vector((x,y,0))
        f=lambda s:noise(p*s,noise_basis='PERLIN_NEW')
        return max(4.14,4.693+.59*x+.53*y-.36*math.exp(-((x-.19*y-.135)/.092)**2)*min(1,max(0,(.26+y)*5))-.147*math.exp(-((y+.22+.58*x)/.081)**2)+.12*f(4.4)+.071*f(10.6)+.068*f(29))
    rim=[]
    for t in ts:
        r=.558+.024*cos(16*t)+.014*sin(21*t+.1)
        x,y=r*sin(t),-r*cos(t)
        rim.append((x,y,height(x,y)))
    highest=max(range(n),key=lambda i:rim[i][2])
    rim[highest]=(*rim[highest][:2],5.17959)
    rings=[rows[-1],circle(n,.57,4.07,shift=-pi)]
    if l<2:rings.append([(x*1.04,y*1.04,z-.052) for x,y,z in rim])
    rings.append(rim)
    m.patch(rings,0,True,False,lambda i,j:(i/n,.886+.10*j/(len(rings)-1)))
    top=[rim]
    for j in range(1,[8,5,3][l]):
        t=1-j/[8,5,3][l]
        top.append([(x*t,y*t,height(x*t,y*t)) for x,y,z in rim])
    m.patch(top,0,True,False,lambda i,j:(i/n,.89+j*.101/(len(top)-1)))
    m.cap(top[-1],True,stone=True)

def export(obj):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=obj
    obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUT/(obj.name+'.fbx')),use_selection=True,object_types={'MESH'},use_triangles=True,mesh_smooth_type='OFF',axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,path_mode='RELATIVE',colors_type='NONE')
def coll(name):
    c=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(c)
    return c
reset()
report={}
names=['Span','Pavilion','Terminal','Sunfall']
def emit(k,l,group,proxy=False):
    m=Mesh(l)
    if proxy:collider(m,k)
    else:dict(Span=span,Pavilion=pavilion,Terminal=terminal,Sunfall=sunfall,Skyline=distant)[k](m)
    name=('UCX' if proxy else 'SM')+'_ARC_'+k+'_A'+('' if proxy or k=='Skyline' else '_LOD'+str(l))
    obj=m.finish(name,group,'SunfallQ' if k=='Sunfall' else 'Shafaq',proxy)
    obj.data.calc_loop_triangles()
    report[name]={'tris':len(obj.data.loop_triangles),'bounds':[list(obj.bound_box[0]),list(obj.bound_box[6])],'materials':[a.name for a in obj.data.materials]}
    print('OUTPUT',name,report[name]['tris'],flush=True)
    export(obj)
    return obj
for l in range(3):
    group=coll('Quest LOD'+str(l))
    for k in names:emit(k,l,group)
    group.hide_render=group.hide_viewport=True
group=coll('Collision')
for k in names:emit(k,2,group,True)
group.hide_render=group.hide_viewport=True
group=coll('Distant silhouette')
emit('Skyline',3,group)
group.hide_render=group.hide_viewport=True
(LOG/'ENV01-source.json').write_text(json.dumps(report,indent=2))
# Editable high-detail construction meshes, independent of all Quest LODs.
group=coll('Shafaq | PC masters')
masters={}
for k,fn in [('Span',span),('Pavilion',pavilion),('Terminal',terminal)]:
    m=Mesh(0);m.master=True;fn(m)
    o=m.finish('Master | '+k,group)
    masters[k]=o
    o.data.calc_loop_triangles()
    print('MASTER',k,len(o.data.loop_triangles))
group.hide_render=group.hide_viewport=True
group=coll('Shafaq | Assembly')
for name,x in [('Pavilion',0)]+[('Span',i) for i in [-36,-28,-20,-12,12,20,28]]+[('Terminal',36)]:
    o=masters[name].copy()
    o.name='Arcade '+str(x)
    group.objects.link(o);o.location.x=x
for img in bpy.data.images:
    if img.source=='FILE' and img.filepath:img.pack()
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        sp=area.spaces.active
        sp.region_3d.view_distance=61
        sp.region_3d.view_rotation=Vector((.12,1,-.15)).to_track_quat('-Z','Y')
        sp.shading.color_type='TEXTURE'
bpy.ops.wm.save_as_mainfile(filepath=str(BLEND),compress=True,relative_remap=True)

