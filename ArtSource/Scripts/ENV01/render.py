"""Render the actual runtime FBX triangles. Stage objects stay out of exports."""
import sys
from pathlib import Path
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from kit import *
from random import Random
from mathutils.noise import noise,fractal
job,views=sys.argv[-2:]
draft=job=='draft'
def spawn(name,d):
    o=bpy.data.objects.new(name,d);scene.collection.objects.link(o);return o
def look(o,target):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def setup():
    global scene,cam,rng,cache
    reset();cache={}
    rng=Random(81)
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    p=bpy.context.preferences.addons['cycles'].preferences
    p.compute_device_type='OPTIX';p.get_devices()
    for dev in p.devices:dev.use=dev.type=='OPTIX'
    if any(d.use for d in p.devices):scene.cycles.device='GPU'
    scene.cycles.samples=6 if draft else 36
    scene.cycles.use_denoising=True
    scene.cycles.adaptive_threshold=.016
    scene.cycles.max_bounces=4
    scene.cycles.volume_bounces=0
    scene.cycles.diffuse_bounces=2
    scene.render.resolution_x=1920;scene.render.resolution_y=1080
    scene.render.resolution_percentage=52 if draft else 100
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGB'
    scene.view_settings.look='AgX - Medium High Contrast'
    scene.world=bpy.data.worlds.new('Atmosphere')
    if not scene.world.node_tree:scene.world.use_nodes=True
    scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.24,.285,.44,1)
    cam=spawn('Camera',bpy.data.cameras.new('View'))
    cam.data.clip_end=600;scene.camera=cam
def place(k,l,pos,scale=1):
    name='SM_ARC_'+k+'_A'+('_LOD'+str(l) if l<3 else '')
    if name not in cache:
        bpy.ops.wm.fbx_import(filepath=str(OUT/(name+'.fbx')),use_anim=False)
        obj=bpy.context.selected_objects[0]
        for old in list(obj.data.materials):
            if old and old.name in ('M_ARC_Shafaq','M_ARC_SunfallQ','M_ARC_Kashi') and not old.get('ready'):old.name='Imported '+old.name
        for i,key in enumerate(['SunfallQ'] if k=='Sunfall' else ['Shafaq','Kashi']):
            m=mat(key);m['ready']=True;obj.data.materials[i]=m
        assert k=='Sunfall' or any(p.material_index==1 for p in obj.data.polygons)
        cache[name]=obj
    else:
        obj=cache[name].copy();scene.collection.objects.link(obj)
    obj.location=pos;obj.scale*=scale
    return obj
def light(pos,col,power,angle=.14,kind='SUN'):
    d=bpy.data.lights.new('Softbox',kind);o=spawn('Key',d)
    d.energy=power;d.color=col
    if kind=='SUN':d.angle=angle
    else:d.shape='DISK';d.size=angle
    o.location=pos;look(o,(0,0,0))
def plain(label,color,emission=False):
    m=bpy.data.materials.new(label)
    if not m.node_tree:m.use_nodes=True
    t=m.node_tree
    if emission:
        e=t.nodes.new('ShaderNodeEmission')
        e.inputs[0].default_value=(*color,1)
        t.links.new(e.outputs[0],t.nodes.get('Material Output').inputs[0])
    else:t.nodes.get('Principled BSDF').inputs[0].default_value=(*color,1)
    return m
def geo(label,v,f,m):
    me=bpy.data.meshes.new(label);me.from_pydata(v,[],f);me.update()
    o=spawn(label,me)
    me.materials.append(m)
    return o
def label(text,pos,size):
    font=bpy.data.curves.new('Legend','FONT')
    font.body=text;font.align_x='CENTER';font.align_y='CENTER';font.size=size
    font.materials.append(plain('Ink',(.91,.78,.51),True))
    o=spawn('Legend',font);o.location=pos;o.rotation_euler.x=pi/2
def render(title):
    scene.render.filepath=str((ROOT/'Temp' if draft else REND)/('ENV01_'+title+'.png'))
    print('FRAME',title,flush=True)
    bpy.ops.render.render(write_still=True)

def sky():
    t=scene.world.node_tree
    def node(k):return t.nodes.new('ShaderNode'+k)
    def link(a,b):t.links.new(a,b)
    norm=node('TexCoord').outputs['Normal']
    def subtract(a,b,op):
        m=node('VectorMath');m.operation=op
        link(a,m.inputs[0]);m.inputs[1].default_value=b
        return m.outputs[1] if op in ('DOT_PRODUCT','DISTANCE') else m.outputs[0]
    def ramp(x,items):
        r=node('ValToRGB');c=r.color_ramp
        c.elements.remove(c.elements[-1])
        for i,(p,color) in enumerate(items):
            e=c.elements.new(p) if i else c.elements[0]
            e.position=p;e.color=(*color,1)
        c.interpolation='EASE';link(x,r.inputs[0])
        return r.outputs[0]
    def mix(a,b,fac,kind='MIX'):
        m=node('MixRGB');m.blend_type=kind
        if type(fac) is float:m.inputs[0].default_value=fac
        else:link(fac,m.inputs[0])
        link(a,m.inputs[1]);link(b,m.inputs[2])
        return m.outputs[0]
    elev=subtract(norm,(0,0,-1.64),'DOT_PRODUCT')
    haze=ramp(elev,[(0,(2.21,1.16,.58)),(.12,(1.89,.878,.563)),(.35,(.62,.39,.56)),(.65,(.143,.224,.414)),(1,(.089,.168,.34))])
    wind=node('TexNoise');wind.inputs['Scale'].default_value=3.7;wind.inputs['Detail'].default_value=7
    link(subtract(norm,(1.2,1.2,7.8),'MULTIPLY'),wind.inputs['Vector'])
    clouds=ramp(wind.outputs[0],[(.36,(.39,.24,.348)),(.565,(.98,.733,.59)),(.67,(1.93,1.05,.634))])
    haze=mix(haze,clouds,.46,'MULTIPLY')
    d=subtract(norm,tuple(Vector((-6,-49,-2.95)).normalized()),'DISTANCE')
    sun=ramp(d,[(0,(44,28,12)),(.025,(42,24,8)),(.027,(3.4,1.44,.329)),(.077,(1.54,.56,.154)),(.254,(.175,.04,.019)),(.46,(0,0,0))])
    sky=mix(haze,sun,1.,'ADD')
    w=node('RGB');w.outputs[0].default_value=(.205,.218,.407,1)
    link(mix(w.outputs[0],sky,node('LightPath').outputs['Is Camera Ray']),t.nodes.get('Background').inputs[0])

def hills():
    for k,color in enumerate([(.79,.522,.532),(.475,.359,.488),(.269,.216,.334)]):
        y=114-27*k
        top=[]
        for i in range(501):
            x=(i-250)*.85
            h=(.7+.3*sin(x*.053+1))*fractal(Vector((x*.032,k*2.7,1)),.86,2.13,7)
            h=(10+16*h+6*sin(x*.077+k))*min(1,abs((x-6*y/49)/64))+(2-k*3.1)
            top.append((x,y,h))
        v=top+[(x,y,-60) for x,y,z in top]
        obj=geo('Haze',v,[(i,i+501,i+502,i+1) for i in range(500)],plain('Ridges',color,True))
        obj.visible_shadow=False;obj.visible_diffuse=False
def mist():
    # Soft low bank under the gallery and a rising cloud at the lost end.
    m=bpy.data.materials.new('Low cloud')
    if not m.node_tree:m.use_nodes=True
    t=m.node_tree;link=t.links.new
    def node(k):return t.nodes.new('ShaderNode'+k)
    def calc(op,a,b):
        n=node('Math');n.operation=op
        for i,x in enumerate((a,b)):
            if isinstance(x,(float,int)):n.inputs[i].default_value=x
            else:link(x,n.inputs[i])
        return n.outputs[0]
    p=node('NewGeometry').outputs['Position']
    xyz=node('SeparateXYZ');link(p,xyz.inputs[0])
    v=node('VectorMath');v.operation='MULTIPLY';link(p,v.inputs[0]);v.inputs[1].default_value=(.096,.084,.257)
    cloud=node('TexNoise');link(v.outputs[0],cloud.inputs[0]);cloud.inputs['Scale'].default_value=1;cloud.inputs['Detail'].default_value=5
    h=calc('MULTIPLY',calc('SUBTRACT',cloud.outputs[0],.49),17)
    end=calc('MAXIMUM',0,calc('SUBTRACT',xyz.outputs[0],26))
    level=calc('ADD',calc('MINIMUM',10,calc('MULTIPLY',end,.83)),h)
    depth=calc('SUBTRACT',level,5.6)
    depth.node.name='Mist depth'
    diff=calc('SUBTRACT',depth,xyz.outputs[2])
    density=calc('MINIMUM',.54,calc('MAXIMUM',0,calc('MULTIPLY',diff,.071)))
    vol=node('VolumePrincipled');link(density,vol.inputs['Density'])
    vol.inputs['Color'].default_value=(.94,.917,1,1)
    vol.inputs['Emission Color'].default_value=(.112,.091,.206,1)
    link(calc('MULTIPLY',density,.77),vol.inputs['Emission Strength'])
    out=t.nodes.get('Material Output')
    t.links.remove(out.inputs[0].links[0]);link(vol.outputs[0],out.inputs['Volume'])
    bpy.ops.mesh.primitive_cube_add(size=2,location=(0,8,-4))
    obj=bpy.context.object;obj.scale=(82,42,12);obj.data.materials.append(m)
    obj.visible_shadow=False
def bank():
    stone=plain('Slate',(.075,.049,.079))
    green=plain('Cypress',(.026,.078,.067))
    for sign in (-1,1):
        cx=sign*44
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=4,location=(cx,1,-11))
        obj=bpy.context.object;obj.scale=(11 if sign<0 else 6,11,12 if sign<0 else 7)
        for a in obj.data.vertices:
            a.co*=1+.105*fractal(a.co*3,.74,2.1,4)
        obj.data.materials.append(stone)
    for x,y,z,h in [(-37,3,-.6,9),(-39,2,-.4,7),(-34,4,-1.7,7),(-28,3.7,0,6.1)]:
        v=[];f=[]
        for j in range(45):
            t=j/44
            for i in range(16):
                a=tau*i/16
                r=h*.094*(.026+sin(pi*t**.66)**.7)*rng.uniform(.61,1.26)
                v.append((x+r*sin(a)+.11*sin(t*4),y+r*cos(a),z+t*h))
                b=j*16+i;c=j*16+(i+1)%16
                if j:f.append((b-16,c-16,c,b))
        geo('Cypress',v,f,green)
def dawn(far=False):
    setup();sky();hills();bank();mist()
    light((-30,-9,12),(1,.595,.305),4.56,.082)
    light((6,49,5),(1,.505,.187),6.1,.084)
    if far:place('Skyline',3,(0,0,0))
    else:
        for x in [-36,-28,-20,-12,12,20,28]:place('Span',0,(x,0,0))
        place('Pavilion',0,(0,0,0));place('Terminal',0,(36,0,0))
    cam.location=(-6,-49,1.6);look(cam,(0,0,2.7))
    cam.data.lens=18.9 if far else 22.5
    if far:render('05_Skyline');return
    if '1' in views:render('01_Rest')
    if '2' in views:
        cam.location.z+=.6;render('02_Apex')
def studio():
    setup()
    light((-4,-5,6),(1,.78,.565),3.2,.285)
    light((3,4,4),(.502,.766,1),4.61,.3)
    sweep=[(-60,-.006),(4,-.006)]+[(4+6*sin(i*pi/40),5.994-6*cos(i*pi/40)) for i in range(1,21)]+[(10,26)]
    floor=geo('Cove',[(x,y,z) for y,z in sweep for x in (-61,61)],[(j,j+1,j+3,j+2) for j in range(0,len(sweep)*2-2,2)],plain('Slate',(.019,.032,.056)))
    for p in floor.data.polygons:p.use_smooth=True
def details():
    studio()
    for i in range(3):
        o=place('Sunfall',i,((i-1)*3.32,0,0))
        o.rotation_euler.z=-pi/10
        label('LOD '+str(i)+'    /    '+['10 560','3 120','736'][i],((i-1)*3.32,-1.58,.074),.142)
    cam.location=(0,-13,4.38);look(cam,(0,0,2.39));cam.data.lens=42
    render('03_Sunfall')
def sheet():
    setup()
    scene.world.node_tree.nodes.get('Background').inputs[0].default_value=(.049,.076,.114,1)
    light((-4,-7,7),(1,.815,.634),4.53,.3);light((5,-3,1),(.64,.783,1),1.96,.28)
    cam.data.type='ORTHO';cam.data.ortho_scale=122
    cam.location=(0,-102,0);look(cam,(0,0,0))
    for i in range(3):
        z=22-22*i
        for k,x,s in [('Span',-32,1.47),('Pavilion',-6,.89),('Terminal',18,1.42),('Sunfall',42,3.24)]:
            o=place(k,i,(x,0,z+(-2.51 if k=='Pavilion' else -8 if k=='Sunfall' else 2)))
            o.scale*=s
            o.rotation_euler.z=-.16 if k!='Sunfall' else -.32
            if i==0:label(k.upper(),(x,-12,33),1.5)
        label('LOD '+str(i),(-52,-12,z),2.48)
    render('04_Comparison')
if '1' in views or '2' in views:dawn()
if '3' in views:details()
if '4' in views:sheet()
if '5' in views:dawn(True)
if '6' in views or '7' in views:
    setup();sky();hills();mist()
    light((-24,-17,13),(1,.689,.45),4.74,.19)
    light((4,18,8),(1,.614,.358),4.9,.13)
    place('Pavilion',0,(0,0,0))
    for x in [-20,-12,12,20,28]:place('Span',0,(x,0,0))
    place('Terminal',0,(36,0,0))
    if '6' in views:
        cam.location=(10,-22,2.3);look(cam,(0,-3.3,4.75));cam.data.lens=25
        render('06_Pavilion')
    if '7' in views:
        cam.location=(45,-16,3.8);look(cam,(33,-1,-.38));cam.data.lens=29
        bpy.data.materials['Low cloud'].node_tree.nodes['Mist depth'].inputs[1].default_value=12.4
        render('07_Terminal')
if '8' in views:
    studio()
    place('Sunfall',0,(0,0,0))
    cam.location=(1.34,-3.71,1.56);look(cam,(0,0,1.57));cam.data.lens=32
    render('08_Relief')
if '9' in views:
    setup();sky();hills();mist();bank()
    with bpy.data.libraries.load(str(BLEND),link=False) as (src,dst):
        dst.collections=['Shafaq | Assembly']
    scene.collection.children.link(dst.collections[0])
    light((-30,-14,19),(1,.593,.307),4.35,.13)
    light((6,49,6),(1,.512,.201),5.21,.097)
    cam.location=(-23,-30,3.8);look(cam,(-4,0,2.75));cam.data.lens=30
    render('09_Master')

