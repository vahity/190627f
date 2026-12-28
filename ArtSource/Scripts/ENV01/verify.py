"""Independently reopen packed source and test every native FBX import."""
import sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from kit import *
from mathutils.bvhtree import BVHTree
import csv,hashlib
source=json.loads((LOG/'ENV01-source.json').read_text())
bpy.ops.wm.open_mainfile(filepath=str(BLEND),load_ui=False)
packed=[im for im in bpy.data.images if im.packed_file]
assert len(packed)==9
textures={}
for im in packed:
    data=(MAP/im.name).read_bytes()
    assert im.packed_file.data==data
    _,key,channel=im.name[:-4].split('_')
    expected=2048 if key=='SunfallQ' else 1024
    assert tuple(im.size)==(expected,expected)
    assert data[25]==(6 if channel=='MetalAO' else 2)
    assert im.colorspace_settings.name==('sRGB' if channel=='BaseColor' else 'Non-Color')
    textures.setdefault('M_ARC_'+key,{})[channel]=str((MAP/im.name).relative_to(ROOT).as_posix())
assembly={}
for obj in bpy.data.collections['Shafaq | Assembly'].objects:
    assert obj.location.y==obj.location.z==0
    key=obj.data.name.split(' | ')[-1]
    assembly.setdefault(key,[]).append(obj.location.x)
assert assembly=={'Span':[-36,-28,-20,-12,12,20,28],'Pavilion':[0],'Terminal':[36]}
assert len(source)==17
with (LOG/'ENV01-before.csv').open(encoding='utf-8-sig') as file:
    for row in csv.DictReader(file):
        assert hashlib.sha256(Path(row['Path']).read_bytes()).hexdigest().upper()==row['Hash']
print('Original files unchanged. All nine maps match the packed copies.')
report={}
fail=[]
for name,src in source.items():
    reset()
    bpy.ops.wm.fbx_import(filepath=str(OUT/(name+'.fbx')),use_anim=False)
    bpy.context.view_layer.update()
    o,=bpy.context.scene.objects
    me=o.data;me.calc_loop_triangles()
    l=int(name[-1]) if 'LOD' in name else 3
    key=name.split('_')[2]
    d=report[name]={}
    def check(value,tag):
        if not value:fail.append(name+' '+tag)
    count=len(me.loop_triangles)
    d['triangles']=count
    check(count==src['tris'],'triangles')
    d['slots']=[a.name for a in me.materials]
    check(d['slots']==src['materials'],'slots')
    if d['slots']:
        check(set(p.material_index for p in me.polygons)==set(range(len(d['slots']))),'empty slot')
        check(all(k in textures for k in d['slots']),'material maps')
    check(o.matrix_world.translation.length<.0001,'pivot')
    world=np.array([tuple(o.matrix_world@v.co) for v in me.vertices])
    bounds=np.array([world.min(0),world.max(0)])
    d['bounds']=bounds.round(5).tolist()
    check(np.allclose(bounds,src['bounds'],atol=.0002),'bounds')
    idx=np.array([tuple(t.vertices) for t in me.loop_triangles])
    a,b,c=world[idx].transpose(1,0,2)
    nn=np.cross(b-a,c-a)
    area=np.linalg.norm(nn,axis=1)
    d['zeroArea']=int((area<1e-10).sum())
    check(not d['zeroArea'],'degenerate')
    check(np.isfinite(world).all(),'NaN')
    no=np.array([tuple(n.vector) for n in me.corner_normals])
    check(np.isfinite(no).all() and np.min(np.linalg.norm(no,axis=1))>.99,'normals')
    tree=BVHTree.FromPolygons(world.tolist(),idx.tolist(),all_triangles=True)
    def ray(x,z,solid=False):
        hit=tree.ray_cast((x,-15,z),(0,1,0),30)
        check(bool(hit[0] is not None)==solid,f'cutout x{x} z{z}')
        if solid and hit[1] is not None:check(hit[1].y<-.01,'facade normal')
    if name.startswith('UCX'):
        if key!='Sunfall':
            v=tree.ray_cast((0,0,1),(0,0,-1),2)[0]
            check(v is not None and abs(v.z)<.0001,'collision floor')
        else:
            ray(0,2.4,True)
        continue
    if key=='Span':
        ray(0,-3);ray(-2,1.9);ray(2,1.9);ray(0,1,True);ray(3.74,-2,True)
    if key in ['Skyline','Pavilion']:
        ray(0,3.8);ray(0,6.53);ray(4,-3);ray(-4,-3);ray(0,-2,True)
        for x in (-6,6):ray(x,1.4);ray(x,5.25)
    if key=='Terminal':ray(-2,1.5)
    if key=='Sunfall':ray(0,2.4,True)
    if key=='Skyline':
        for x in [-36,-28,-20,-12,12,20,28]:ray(x,-3);ray(x+2,1.35)
    if key in ['Span','Pavilion','Terminal']:
        for side in ([-1] if key=='Terminal' else [-1,1]):
            x=side*((8 if key=='Pavilion' else 4)-.0002)
            for y in (-2,0,2):
                v,n,_,_=tree.ray_cast((x,y,.4),(0,0,-1),1)
                check(v is not None and abs(v.z)<.001 and n.z>.98,'deck seam')
    if l<3:
        check(count<={'Span':[5000,1500,400],'Pavilion':[20000,7000,2000],'Sunfall':[12000,4000,1000],'Terminal':[5000,1500,400]}[key][l],'budget')
    assert len(me.uv_layers)==2
    loops=np.array([tuple(t.loops) for t in me.loop_triangles])
    for i,layer in enumerate(me.uv_layers):
        uv=np.empty(len(me.loops)*2,'f')
        layer.uv.foreach_get('vector',uv)
        check(np.isfinite(uv).all(),'UV values')
        a,b,c=uv.reshape(-1,2)[loops].transpose(1,0,2)
        x,y=(b-a).T;u,v=(c-a).T
        det=x*v-y*u
        d['uv'+str(i)]={'collapsed':int((abs(det)<1e-13).sum()),'flipped':int((det<0).sum())}
        check(np.min(det)>1e-13,'UV'+str(i))
        if i:
            check(uv.min()>0 and uv.max()<1,'lightmap bounds')
            d['lightmapCoverage']=round(float(det.sum()/2),4)
    me.calc_tangents(uvmap=me.uv_layers[0].name)
    check(all(math.isfinite(x) for a in me.loops for x in a.tangent),'tangents')
    me.uv_layers.active_index=1
    bpy.context.view_layer.objects.active=o;o.select_set(True)
    bpy.context.scene.tool_settings.use_uv_select_sync=True
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_mode(type='FACE')
    bpy.ops.mesh.select_all(action='DESELECT')
    bpy.ops.uv.select_overlap(extend=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    d['overlapFaces']=sum(p.select for p in me.polygons)
    check(d['overlapFaces']==0,'UV overlap')
    print(name,d,flush=True)
(LOG/'ENV01-verified.json').write_text(json.dumps({'issues':fail,'exports':report},indent=2))
print('ISSUES',fail,flush=True)
assert not fail
manifest={'asset':'TITAN-ART-ENV-01','units':'m','deckHeight':0,'positionsX':assembly,
          'maps':textures,'packing':{'MetalAO':'Linear R metallic, G occlusion, A smoothness','Normal':'Tangent +Y','BaseColor':'sRGB'},
          'modules':{},'distant':'Exports/ENV01/SM_ARC_Skyline_A.fbx'}
for key in ('Span','Pavilion','Terminal','Sunfall'):
    objs=[f'SM_ARC_{key}_A_LOD{i}' for i in range(3)]
    manifest['modules'][key]={'levels':[dict(path=f'Exports/ENV01/{n}.fbx',triangles=report[n]['triangles']) for n in objs],
                              'slots':report[objs[0]]['slots'],'collision':f'Exports/ENV01/UCX_ARC_{key}_A.fbx'}
manifest['bridgeTotals']=[sum(len(x)*manifest['modules'][key]['levels'][i]['triangles'] for key,x in assembly.items()) for i in range(3)]
manifest['distantTriangles']=report['SM_ARC_Skyline_A']['triangles']
(OUT/'Handoff.json').write_text(json.dumps(manifest,indent=2))
print('PASS | 17 reimports, budgets, apertures, deck seams, pivots, normal and UV tests')

