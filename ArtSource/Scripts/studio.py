"""Neutral studio and authored camera bookmarks. Excluded from export."""
from pipeline import *
VIEWS=[
    ('01_Hero',.30,2.54,3.35,11.0,35.6),
    ('02_Crown',-.59,4.14,6.86,5.95,48),
    ('03_Socle',1.08,.80,1.77,5.33,43),
]
def light(c,name,pos,target,power,size,col):
    d=bpy.data.lights.new(name,'AREA')
    o=bpy.data.objects.new(name,d)
    c.objects.link(o)
    o.location=pos
    d.energy=power
    d.shape='DISK'
    d.size=size
    d.color=col
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def studio():
    scene=bpy.context.scene
    c=collection('STUDIO | exclude from export')
    scene.world=bpy.data.worlds.new('Slate')
    scene.world.use_nodes=True
    scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.064,.099,.149,1)
    light(c,'Amber softbox',(-4.9,-3.15,7.3),(0,0,2.4),865,3.5,(1,.82,.6))
    light(c,'Sky rim',(2.4,2.9,6.1),(0,0,2.9),1140,3.0,(.56,.81,1))
    light(c,'Bounce',(5.8,-2.5,2.55),(0,0,2),185,3.1,(.78,.9,1))
    light(c,'Edge',(-2.2,2.7,3.8),(0,0,2),310,2.5,(1,.73,.46))
    mesh=bpy.data.meshes.new('Sweep')
    # Radial cyclorama, tangent to the floor at 6 m.
    profile=[(6.,-.003)]+[(6+6*sin(i*pi/32),5.997-6*cos(i*pi/32)) for i in range(1,17)]+[(12,28)]
    verts=[pt(i*tau/128,r,z) for r,z in profile for i in range(128)]
    faces=[tuple(range(128))]
    for j in range(len(profile)-1):
        for i in range(128):
            a,b=j*128+i,j*128+(i+1)%128
            faces.append((a,a+128,b+128,b))
    mesh.from_pydata(verts,[],faces)
    for poly in mesh.polygons: poly.use_smooth=True
    o=bpy.data.objects.new('Slate floor',mesh)
    c.objects.link(o)
    m=bpy.data.materials.new('Studio slate')
    m.use_nodes=True
    tree=m.node_tree
    bs=tree.nodes.get('Principled BSDF')
    bs.inputs['Base Color'].default_value=(.023,.043,.061,1)
    bs.inputs['Roughness'].default_value=.73
    tree.nodes.get('Material Output').location=(740,100)
    bs.location=(400,200)
    tex=tree.nodes.new('ShaderNodeTexNoise')
    pos=tree.nodes.new('ShaderNodeNewGeometry')
    bump=tree.nodes.new('ShaderNodeBump')
    tex.inputs['Scale'].default_value=8
    tex.inputs['Detail'].default_value=6
    bump.inputs['Strength'].default_value=.31
    bump.inputs['Distance'].default_value=.024
    tree.links.new(pos.outputs['Position'],tex.inputs['Vector'])
    tree.links.new(tex.outputs['Fac'],bump.inputs['Height'])
    tree.links.new(bump.outputs[0],bs.inputs['Normal'])
    mesh.materials.append(m)
    for name,t,z,h,d,lens in VIEWS:
        cam=bpy.data.cameras.new(name)
        cam.lens=lens
        o=bpy.data.objects.new(name,cam)
        c.objects.link(o)
        o.location=pt(t,d,h)
        o.rotation_euler=(Vector((0,0,z))-o.location).to_track_quat('-Z','Y').to_euler()
    scene.camera=bpy.data.objects[VIEWS[0][0]]
    scene.render.engine='CYCLES'
    scene.cycles.samples=64
    scene.cycles.adaptive_threshold=.012
    scene.cycles.use_denoising=True
    scene.cycles.max_bounces=5
    scene.cycles.diffuse_bounces=2
    scene.cycles.glossy_bounces=3
    scene.render.resolution_x=1920
    scene.render.resolution_y=1080
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGB'
    scene.view_settings.exposure=-.32
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.render.filepath='//../../Renders/'
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            sp=area.spaces.active
            sp.region_3d.view_perspective='CAMERA'
            sp.overlay.show_overlays=False
            sp.shading.color_type='TEXTURE'
def render(which,draft):
    s=bpy.context.scene
    p=bpy.context.preferences.addons['cycles'].preferences
    p.compute_device_type='OPTIX'
    p.get_devices()
    for dev in p.devices: dev.use=dev.type=='OPTIX'
    if any(d.use for d in p.devices): s.cycles.device='GPU'
    if draft:
        s.render.resolution_percentage=55
        s.cycles.samples=6
    for name,*_ in VIEWS:
        if name[1] not in which: continue
        s.camera=bpy.data.objects[name]
        s.render.filepath=str(ROOT/('Temp' if draft else 'Renders')/(ID+'_'+name+'.png'))
        bpy.ops.render.render(write_still=True)
