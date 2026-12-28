import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from pillar import build
from studio import studio,render
from pipeline import *
args=sys.argv[sys.argv.index('--')+1:]
clear()
asset=build()
if 'draft' not in args: export(asset)
studio()
if 'draft' not in args:
    for img in bpy.data.images:
        if img.source=='FILE' and img.filepath: img.pack()
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Blender'/'Architecture'/(ID+'.blend')),compress=True,relative_remap=True)
if args: render(args[0],'draft' in args)

