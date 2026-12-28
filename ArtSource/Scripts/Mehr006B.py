# Blender 5.2. Source space is x/right, y/forward, z/up in metres.
import bpy, math, random, struct, wave, bmesh
from math import sin,cos,pi,sqrt,exp
from mathutils import Vector
from pathlib import Path
base=Path(r'D:\Projet\190627f')
art=base/'ArtSource'
out=art/'Exports/Colossus'
stem='SM_COL_Mehr_A'
master=art/'Blender/Colossus'/(stem+'.blend')
assert not master.exists() and not (out/(stem+'.bin')).exists(), 'Preserve master'
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(628)
R=random.uniform
V=Vector
stone=0xb69274
pale=0xd4b487
brown=0x775541
dark=0x312431
hair=0x443336
depth=0x190f1b
gold=0xe6a13d
jade=0x198991
fire=0xff7900
eye=0xffd75a
parts={}
def part(name,pivot,parent=''):
    global verts,faces,cols,active
    verts=[];faces=[];cols=[]
    parts[name]=(V(pivot),parent,verts,faces,cols)
    active=name
def point(p):
    verts.append(V(p))
    return len(verts)-1
def face(ids,c):
    faces.append(ids);cols.append(c)
def link(prev,row,c):
    for i in range(len(row)):
        face([prev[i-1],prev[i],row[i],row[i-1]],c)
def loft(profile,c,n=22,chip=.014,flat=1.0,adjust=None):
    prev=None
    for j,(z,x,y,w,d) in enumerate(profile):
        row=[]
        for i in range(n):
            t=i*pi*2/n
            a,b=sin(t),cos(t)
            q=1+R(-chip,chip)
            p=V((x+w*math.copysign(abs(a)**flat,a)*q,y+d*math.copysign(abs(b)**flat,b)*q,z+R(-chip,chip)*min(w,d)*.38))
            if adjust: p=adjust(p,b)
            row.append(point(p))
        if prev is None: face(row[::-1],c)
        else: link(prev,row,c)
        prev=row
    face(prev,c)
def ball(p,r,c,n=14,h=8,chip=.02):
    x,y,z=p; w,d,l=r
    loft([(z+l*sin(t),x,y,w*cos(t),d*cos(t)) for t in [-1.52+3.04*i/h for i in range(h+1)]],c,n,chip)
def tube(path,r,c,n=8):
    prev=None
    for j,a in enumerate(path):
        axis=(V(path[min(len(path)-1,j+1)])-V(path[max(0,j-1)])).normalized()
        side=axis.cross(V((0,1,0)))
        if side.length<.05:side=axis.cross(V((1,0,0)))
        side.normalize(); ortho=axis.cross(side).normalized()
        radius=r[j] if isinstance(r,list) else r
        row=[point(V(a)+radius*(cos(i*2*pi/n)*side+sin(i*2*pi/n)*ortho)) for i in range(n)]
        if not prev:face(row[::-1],c)
        else:link(prev,row,c)
        prev=row
    face(row,c)
def band(x,y,z,w,d,h,c,n=26):
    loft([(z-h/2,x,y,w*.962,d*.962),(z-h*.34,x,y,w,d),(z+h*.34,x,y,w,d),(z+h/2,x,y,w*.96,d*.96)],c,n,.004)
def badge(x,y,z,r):
    for s,k in [(1,gold),(.85,jade),(.52,gold),(.37,fire)]:
        path=[(x+r*s*(1 if i%2==0 else .7)*sin(i*pi/8),y+.08*(1-s),z+r*s*(1 if i%2==0 else .7)*cos(i*pi/8)) for i in range(17)]
        tube(path,.039*r if k!=fire else .10*r,k,5)
    ball((x,y+.09,z),(.23*r,.13*r,.23*r),fire,8,4)
def scar(path,width=.032):
    tube(path,width*1.72,dark,5)
    tube([(x,y+width*1.42,z) for x,y,z in path],width,fire,5)

# Pelvis, belly weight, paired pectoral slabs and engraved torque.
part('Torso',(0,0,12))
loft([(10.3,0,-.2,3.8,2.25),(11.3,0,-.3,4.7,3.4),(13.2,0,.2,5.25,4.35),(14.6,0,.93,5.86,5.27),(16.6,0,1.08,6.12,5.36),(18.3,0,.73,6.07,5.08),(20,0,.34,6.25,4.82),(22,0,-.1,7.14,4.45),(23.6,0,-.3,7.42,3.94),(24.8,0,-.35,5.68,3.37),(25.84,0,.12,3,2.53),(27.5,0,.5,2.32,2.25)],stone,40,.017,.89)
for s in [-1,1]:
    ball((s*3.03,3.33,21.74),(3.45,1.55,2.08),pale,18,8,.041)
    for i in range(4):
        z=14.5+1.37*i
        loft([(z-.88,4.58*s,2.49,.62,1.13),(z-.34,4.64*s,2.71,1.2,1.78),(z+.75,4.72*s,2.62,1.26,1.72),(z+1,4.8*s,2.58,.85,1.53)],brown if i==0 else stone,10,.055)
    scar([(s*.81,4.95,21.4),(s*1.8,5.02,21.14),(s*2.13,4.97,21.48),(s*2.34,4.96,21.17),(s*3.65,4.94,21.63)])
    tube([(s*.25,5,21.4),(s*2,4.96,22.64),(s*4,4.37,23.5),(s*5.64,3.05,24.4),(s*5.7,.3,25.15)],.26,gold)
    for j in range(4):
        badge(s*(1.9+j*.96),4.97-j*.21,22.54+.43*j,.51)
for i in range(15):
    a=2*pi*i/15
    x,y=4.64*sin(a),3.49*cos(a)
    loft([(9.3+R(-.66,.25),x*1.08,y*1.11,.84,.74),(11.2,x,y,1.26,.98),(12.48,x*.96,y*.94,1.32,.81)],jade if i%3==0 else brown,8,.03)
band(0,0,12.42,5.43,4.53,1.12,brown)
for z in [12,12.83]:band(0,0,z,5.55,4.56,.235,gold)
badge(0,4.66,12.39,1.19)
ball((0,4.89,21.58),(1.4,.51,1.45),dark)
badge(0,5.39,21.59,1.53)
scar([(.07,5.99,19.1),(.48,6.2,18.1),(.19,6.56,17.04),(.58,6.54,16.56),(.37,6.43,15.7),(.72,6.27,15.17)],.059)
scar([(.28,6.56,17.1),(-.86,6.48,16.65),(-1.26,6.45,16.84),(-1.98,6.24,16.38)])
for s,label in [(-1,'L'),(1,'R')]:
    x=3.15*s
    part('Thigh'+label,(x,0,12),'Torso')
    loft([(5.78,x,.1,1.66,1.84),(6.9,x,.24,2.15,2.13),(9,x,0,2.53,2.64),(11.36,x,0,2.44,2.69),(12.34,x,0,1.79,1.92)],stone,18,.03)
    part('Shin'+label,(x,0,6.5),'Thigh'+label)
    loft([(1,x,0,1.47,1.52),(2.4,x,-.32,1.63,1.79),(4.5,x,-.4,2.18,2.09),(6.4,x,0,1.99,1.81),(7.16,x,0,1.55,1.46)],stone,16,.042)
    ball((x,1.72,6.41),(1.61,.91,1.49),brown,10,5)
    badge(x,2.65,6.33,1.01)
    for j in range(3):band(x,0,1.84+.48*j,1.86,2.13,.45,gold if j%2==0 else jade)
    part('Foot'+label,(x,0,1.5),'Shin'+label)
    loft([(.01,x,1.14,2,3.04),(.64,x,1.16,2.24,3.24),(1.43,x,.61,2.02,2.46),(2.31,x,-.17,1.62,1.61)],brown,16,.027,.75)
    for j in range(5):ball((x+s*(j*.78-1.6),4-j*.16,.63),(.57-.037*j,1.12-.07*j,.63-.043*j),stone,9,5)
    x=7.1*s
    part('Upper'+label,(x,0,23),'Torso')
    loft([(15.9,x,0,1.6,1.63),(17.16,x,-.13,2.14,2.17),(19.6,x,0,2.44,2.71),(21.5,x,-.2,2.2,2.52),(23,x,0,2.91,2.88),(24.51,x,0,2.14,2.25),(25,x,0,1.17,1.35)],stone,18,.035)
    ball((x+.4*s,1.38,19.46),(1.8,1.37,2.51),pale,14,7,.034)
    for j in range(2):band(x,0,17.24+j*.49,2.33,2.44,.36,jade if j else gold)
    part('Plate'+label,(x,0,23),'Upper'+label)
    for j in range(3):
        w=3.36-j*.22
        band(x+.32*s,0,22.66+j*.93,w,w*.98,.22,gold)
        loft([(22.77+j*.93,x+.32*s,0,w,w*.98),(23.48+j*.93,x+.16*s,0,w-.16,w*.91),(23.84+j*.93,x+.12*s,0,w-.71,w*.71)],jade if j==1 else brown,14,.034)
    badge(x,3.51,23.71,1.07)
    part('Lower'+label,(x,0,16.5),'Upper'+label)
    loft([(9.48,x,0,1.63,1.59),(11,x,0,1.88,1.91),(13.18,x,.14,2.56,2.45),(15,x,.17,2.46,2.48),(16.71,x,0,1.99,1.95),(17.36,x,0,1.51,1.43)],stone,16,.039,.84)
    for i in range(4):band(x,0,10.43+.58*i,2.18+i*.105,2.22+i*.13,.47,[gold,brown,jade,gold][i])
    scar([(x,2.13,16.51),(x-.66,2.64,15),(x+.11,2.71,14.61),(x-.22,2.71,13.4)])
    part('Hand'+label,(x,0,10),'Lower'+label)
    loft([(5.91,x,.08,1.57,1.74),(6.55,x,.14,2.06,2.28),(8.36,x,0,2.24,2.36),(9.63,x,0,1.86,1.72),(10.53,x,0,1.66,1.63)],stone,16,.038,.7)
    for j in range(4):
        f=x+s*(j*1.02-1.54)
        ball((f,1.68,7.29+j*.08),(.67,1.18,1.34-j*.07),pale,9,5,.05)
        ball((f,1.18,6.06+j*.12),(.63,1.16,.85),stone,9,5,.04)
        ball((f,.07,5.96+j*.13),(.59,.87,.62),brown,9,4)
    tube([(x-1.42*s,.77,8.85),(x-2.06*s,1.77,8.39),(x-1.34*s,2.7,7.2),(x-.31*s,2.84,6.99)],[.91,1.02,.86,.54],stone,10)

part('Head',(0,.52,26),'Torso')
def facial(p,b):
    if b<0:return p
    x=abs(p.x); z=p.z
    def bulge(u,v,w,h):
        return exp(-((x-u)/w)**2-((z-v)/h)**2)
    p.y+=b*(.19*bulge(1.16,28.95,.49,.39)-.33*bulge(.81,29.52,.62,.32)+.23*bulge(.66,30,.8,.29)+.17*bulge(.28,28.27,.91,.32))
    return p
loft([(27.34,0,.67,1.56,1.92),(27.88,0,.74,1.96,2.1),(28.51,0,.79,2.18,2.24),(28.95,0,.81,2.21,2.26),(29.27,0,.83,2.19,2.29),(29.54,0,.83,2.17,2.3),(29.79,0,.85,2.15,2.29),(30.04,0,.79,2.21,2.38),(30.38,0,.65,2.19,2.36),(30.91,0,.5,2.07,2.27),(31.37,0,.46,1.8,2.04),(31.83,0,.42,1.16,1.47),(32.02,0,.4,.35,.5)],stone,48,.007,.84,facial)
# Receding hairline, close cropped graphite basalt.
loft([(30.99,0,.37,2.18,2.38),(31.34,0,.42,1.98,2.21),(31.83,0,.48,1.41,1.65),(32.13,0,.51,.73,.96),(32.18,0,.49,.2,.24)],hair,34,.022)
for i in range(40):
    a=2*pi*i/40
    tube([(2.17*sin(a),.38+2.38*cos(a),30.98+R(-.12,.09)),(1.9*sin(a),.36+2.23*cos(a),31.47),(1.4*sin(a),.38+1.6*cos(a),31.86)],[.08,.14,.045],hair,5)
# Projecting nose with rounded tip and deep nostrils.
loft([(28.31,0,3.21,.17,.24),(28.47,0,3.37,.46,.53),(28.7,0,3.46,.44,.61),(28.97,0,3.29,.34,.47),(29.61,0,3.11,.29,.39),(30.06,0,3.06,.21,.23)],pale,19,.012,.89)
for s in [-1,1]:
    def path(seq):return [(s*x,y,z) for x,y,z in seq]
    ball((.439*s,3.31,28.53),(.33,.384,.26),stone)
    ball((.41*s,3.61,28.44),(.175,.09,.099),depth,10,5)
    ball((2.17*s,.9,28.92),(.42,.39,.82),stone)
    ball((2.33*s,1.19,28.93),(.18,.12,.43),brown)
    tube(path([(2.1,1.21,29.39),(2.4,1.26,29.58),(2.56,1.18,29.26),(2.49,1.19,28.78),(2.34,1.2,28.57)]),.085,pale)
    # socket, glowing almond, kohl outline, lids and carved orbital folds
    ball((s*.91,2.975,29.50),(.718,.161,.337),depth,18,8)
    ball((s*.91,3.098,29.49),(.505,.111,.156),fire,17,7)
    ball((s*.829,3.21,29.47),(.134,.063,.149),eye,11,6)
    tube(path([(.33,3.19,29.48),(.68,3.21,29.59),(1.13,3.13,29.66),(1.5,2.95,29.55)]),[.076,.103,.119,.078],brown)
    tube(path([(.32,3.13,29.46),(.76,3.15,29.31),(1.18,3.09,29.33),(1.56,2.88,29.48)]),[.06,.112,.12,.044],stone)
    tube(path([(.49,3.1,29.21),(1,3.068,29.085),(1.59,2.76,29.24)]),[.012,.045,.009],brown)
    tube(path([(.18,3.22,29.78),(.48,3.21,29.89),(1.13,3.086,30.095),(1.58,2.779,30.091),(1.94,2.18,29.87)]),[.167,.284,.293,.223,.079],stone)
    tube(path([(.18,3.429,29.781),(.47,3.48,29.871),(1.14,3.34,30.10),(1.6,2.95,30.06),(1.87,2.58,29.93)]),[.11,.169,.149,.117,.028],hair)
    tube(path([(.148,3.39,29.94),(.181,3.208,30.22),(.26,3.021,30.52)]),[.044,.049,.008],brown,6)
    tube(path([(.68,3.345,28.56),(.92,3.152,28.36),(1.17,2.957,28.02),(1.19,2.91,27.73)]),[.045,.061,.054,.01],brown)
    # Short faded beard, upper lip and moustache
    tube(path([(2.112,1.55,30.98),(2.17,1.49,29.89),(2.1,1.625,28.74),(1.87,1.99,27.98),(1.38,2.48,27.51)]),[.166,.149,.18,.29,.311],hair)
    for j in range(10):
        a=j/10
        x=1.28+.76*a
        tube(path([(x,2.66-.92*a,28.03+.74*a),(x-.08,2.69-.93*a,27.59+.42*a),(x-.22,2.61-.84*a,27.18+.28*a)]),[.039,.169,.14],hair,6)
    tube(path([(.02,3.388,28.19),(.32,3.445,28.234),(.676,3.351,28.153),(.962,3.143,27.99),(1.078,3.013,27.677)]),[.131,.196,.23,.186,.08],hair)
    for j in range(9):
        x=.106*j+.09
        tube(path([(x,3.49-.34*x*x,28.315-.125*x),(x+.081,3.651-.32*x*x,28.18-.21*x*x),(x+.13,3.534-.35*x*x,28.0-.17*x*x)]),[.026,.061,.024],hair,5)
scar([(1.73,2.61,29.34),(1.51,2.97,29.04),(1.649,2.85,28.87),(1.376,2.94,28.701),(1.32,2.91,28.36)],.021)
scar([(-.45,3.06,30.36),(-.83,3,30.61),(-.79,2.97,30.74),(-1.04,2.73,30.91)],.024)
ball((0,2.943,27.61),(1.04,.245,.572),depth,22,10)
for j in range(-4,5):
    x=.21*j
    ball((x,3.25-.36*x*x,27.94-.14*x*x),(.117,.126,.159 if abs(j)!=3 else .224),pale,8,4)
part('Jaw',(0,.92,28.38),'Head')
loft([(26.33,0,1.47,.73,1.53),(26.53,0,1.45,1.15,1.96),(26.89,0,1.23,1.62,2.27),(27.33,0,1,1.96,2.23),(27.68,0,.77,2.06,2.16)],hair,28,.026)
ball((0,3.036,27.51),(.977,.318,.24),brown,18,6)
for i in range(-4,5):
    x=.19*i
    ball((x,3.18-.34*x*x,27.686),(.107,.126,.131),stone,8,4)
for i in range(-14,15):
    x=i/9; u=abs(x)
    tube([(x,3.289-.374*x*x,27.29+.17*u),(x*.95,3.45-.372*x*x,26.99+.11*u),(x*.8,3.389-.32*x*x,26.55+.18*u),(x*.68,3.21-.25*x*x,26.19+.23*u+R(-.08,.12))],[.065,.164,.155,.029],hair if i%4 else 0x564038,6)

out.mkdir(exist_ok=True)
collection=bpy.data.collections.new('Mehr | articulated stone')
bpy.context.scene.collection.children.link(collection)
mats={}
def material(rgb):
    if rgb not in mats:
        m=bpy.data.materials.new('Mineral_%06x'%rgb)
        m.diffuse_color=tuple((((rgb>>k)&255)/255)**2.2 for k in (16,8,0))+(1,)
        m.roughness=.38 if rgb in (gold,jade) else .83
        m.metallic=.67 if rgb==gold else 0
        mats[rgb]=m
    return mats[rgb]
objects={}
total=0
with open(out/(stem+'.bin'),'wb') as stream:
    def write(fmt,*args):stream.write(struct.pack('<'+fmt,*args))
    def word(s):write('B',len(s));stream.write(s.encode())
    write('i',len(parts))
    for name,(origin,parent,vs,fs,cs) in parts.items():
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata([(x,-y,z) for x,y,z in (p-origin for p in vs)],[],fs)
        keys=sorted(set(cs))
        for c in keys:mesh.materials.append(material(c))
        for f,c in zip(mesh.polygons,cs):f.material_index=keys.index(c)
        bm=bmesh.new();bm.from_mesh(mesh)
        bmesh.ops.triangulate(bm,faces=list(bm.faces))
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
        bm.to_mesh(mesh);bm.free()
        mesh.update()
        obj=bpy.data.objects.new(name,mesh);collection.objects.link(obj)
        objects[name]=obj
        p=origin
        if parent:
            obj.parent=objects[parent]
            p=origin-parts[parent][0]
        obj.location=(p.x,-p.y,p.z)
        obj['articulation']=name
        word(name);word(parent);write('fff',p.x,p.z,-p.y)
        total+=len(mesh.polygons)
        write('i',len(mesh.polygons)*3)
        for f in mesh.polygons:
            rgb=keys[f.material_index]
            for i in reversed(f.vertices):
                v=mesh.vertices[i];x,y,z=v.co
                n=v.normal.lerp(f.normal,.23 if name in ('Head','Jaw') else .68).normalized()
                write('ffffffI',x,z,y,n.x,n.z,n.y,rgb)
bpy.context.scene.unit_settings.system='METRIC'
bpy.ops.wm.save_as_mainfile(filepath=str(master),compress=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.duplicate(linked=False)
bpy.ops.export_scene.fbx(filepath=str(out/(stem+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',use_triangles=True,bake_anim=False,apply_unit_scale=True)
print('MEHR',len(parts),'segments',total,'triangles',flush=True)
# Original nonverbal vocal tract and stone transients, no sampled material.
import array
for name,length in [('Roar',3.65),('Stone',1.14),('Rumble',4.4)]:
    pcm=array.array('h'); rate=24000;phase=lp=high=low=0
    for i in range(int(length*rate)):
        t=i/rate; u=t/length
        noise=R(-1,1);lp+=.048*(noise-lp);low+=.013*(noise-low);high+=.319*(noise-high)
        if name=='Roar':
            hz=39+28*sin(pi*u)+4*sin(t*16)+2.5*sin(t*38)+lp*10
            phase+=2*pi*hz/rate
            growl=.55*sin(phase)+.31*sin(phase*.5)+.28*sin(phase*2+.4)+.24*sin(phase*5+sin(7*t))+.17*sin(phase*11)
            val=(growl*(.82+.19*sin(phase*.254))+lp*1.7+high*.26)*min(1,t*5)*(1-u**2)**1.35
        elif name=='Stone':
            val=(.6*sin(2*pi*(88*t-24*t*t))+2.7*lp)*exp(-6*t)+high*1.25*exp(-20*t)
            for k in (0,.075,.156,.29,.45,.52,.71):
                if t>k:val+=noise*exp(-64*(t-k))*.41
        else:val=(low*5+.42*sin(t*195+.8*sin(9*t))+lp*.48)*sin(pi*u)**.61
        pcm.append(int(30900*math.tanh(val*1.28)*min(1,t*180,(length-t)*45)))
    with wave.open(str(out/(name+'.wav')),'wb') as wav:
        wav.setparams((1,2,rate,len(pcm),'NONE','not compressed'));wav.writeframes(pcm.tobytes())
