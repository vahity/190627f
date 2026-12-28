"""Reopen the source, then import the FBX into an empty Blender session."""
from pathlib import Path
import sys,struct
sys.path.insert(0,str(Path(__file__).resolve().parent))
from pipeline import *
import numpy as np
from studio import VIEWS
def check_report(report):
    assert report['triangles']>0
    assert all(v['zeroArea']==0 and v['zeroUV']==0 for v in report['parts'].values())
    assert abs(report['bounds'][0][2])<.0001

bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Blender'/'Architecture'/(ID+'.blend')),load_ui=False)
src=metrics(bpy.data.collections['ARC | Sunfall'].all_objects)
check_report(src)
assert src==json.loads((ROOT/'Logs'/'source.json').read_text())
imgs={}
for img in bpy.data.images:
    if img.source!='FILE' or not img.filepath: continue
    path=ROOT/'Materials'/img.name
    assert img.packed_file and img.packed_file.data==path.read_bytes(),img.name
    assert img.colorspace_settings.name==('sRGB' if 'BaseColor' in img.name else 'Non-Color')
    size=2048 if 'Drum' in img.name else 1024 if 'Ivory' in img.name else 512
    assert tuple(img.size)==(size,size)
    assert path.read_bytes()[25]==(6 if 'MetallicSmoothness' in img.name else 2)
    imgs[img.name]=size
assert len(imgs)==12
frames=[]
for name,*_ in VIEWS:
    f=ROOT/'Renders'/(ID+'_'+name+'.png')
    image=bpy.data.images.load(str(f))
    assert tuple(image.size)==(1920,1080)
    frames.append(f.name)
clear()
file=ROOT/'Exports'/(ID+'.fbx')
bpy.ops.wm.fbx_import(filepath=str(file),use_anim=False)
bpy.context.view_layer.update()
objects=list(bpy.context.scene.objects)
dst=metrics(objects)
print('ROUNDTRIP',dst,flush=True)
materials=[m.name for m in objects[0].data.materials]
print('MATERIALS',materials,flush=True)
assert len(objects)==1 and len(materials)==4
assert set(materials)=={'M_ARC_'+m for m in TILE}
assert dst['triangles']==src['triangles']
assert np.allclose(dst['bounds'],src['bounds'],atol=.0002)
check_report(dst)
me=objects[0].data
assert len(me.uv_layers)==1
me.calc_tangents()
tangents=np.empty((len(me.loops)*3,),dtype='f')
me.loops.foreach_get('tangent',tangents)
assert np.isfinite(tangents).all()
report=dict(version=bpy.app.version_string,packed=imgs,renders=frames,sourceParts=len(src['parts']),materials=materials,fbx=dst)
(ROOT/'Logs'/'verified.json').write_text(json.dumps(report,indent=2))
print('PASS | source, maps, three PNGs, FBX mesh, UVs, tangents, materials and bounds')

