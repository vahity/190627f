import bpy,bmesh,math,random,struct
from math import *
from mathutils import Vector
from pathlib import Path
art=Path(r'D:\Projet\190627f\ArtSource')
stem='SM_COL_Mehr_B'
out=art/'Exports/MehrB'
master=art/'Blender/Colossus'/(stem+'.blend')
assert not master.exists()
out.mkdir(exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(master.with_name('SM_COL_Mehr_A.blend')),load_ui=False)
src=(art/'Scripts/Mehr006B.py').read_text(encoding='utf-8-sig')
exec(src[src.index('random.seed'):src.index('# Pelvis')])
exec(src[src.index('mats={}'):src.index('objects={}')])
random.seed(707)
skin=0xe6c9a1
beard=0x88664f
lip=0xb48b70
shade=0x966f54
shadow=0x554035
hair=0x755b49
ink=0x372a27
def mix(a,b,u):return a+(b-a)*u
def sat(x):return min(1,max(0,x))
def ga(x,w):return exp(-(x/w)**2)
def hermite(table,z):
    j=0
    while j<len(table)-2 and table[j+1][0]<z:j+=1
    a,b,c,d=table[max(j-1,0)],table[j],table[j+1],table[min(len(table)-1,j+2)]
    t=sat((z-b[0])/(c[0]-b[0]))
    return [b[i]+.5*t*(c[i]-a[i]+t*(2*a[i]-5*b[i]+4*c[i]-d[i]+t*(3*(b[i]-c[i])+d[i]-a[i]))) for i in range(1,len(a))]
def sweep(fn,w,c,n=18,k=7):
    path=[fn(j/n) for j in range(n+1)]
    tube(path,[max(.002,w(j/n)) for j in range(n+1)],c,k)
def sheet(fn,w,h,c):
    for j in range(h+1):
        row=[point(fn(i/w,j/h)) for i in range(w+1)]
        if j:
            for i in range(w):face([prev[i],prev[i+1],row[i+1],row[i]],c)
        prev=row
def colblend(a,b,u):
    return sum(int(mix((a>>i)&255,(b>>i)&255,sat(u)))<<i for i in (0,8,16))
# Width, ear plane and anterior depth derived from the portrait and side view.
profile=[(26.63,1.08,.56,1.59),(27.22,1.88,.68,2.13),(27.71,2.06,.7,2.32),(28.34,2.20,.69,2.46),(28.99,2.27,.69,2.48),(29.54,2.22,.65,2.43),(30.14,2.24,.62,2.58),(30.76,2.17,.54,2.49),(31.27,1.99,.43,2.34),(31.77,1.47,.38,1.84),(32.09,.82,.39,1),(32.2,.03,.43,.06)]
def relief(x,z):
    u=abs(x); h=z-0.032*x
    def G(a,b,w,r):return ga(u-a,w)*ga(h-b,r)
    nose=.52*G(0,29.03,.31,.76)+.714*G(.045,28.59,.396,.259)+.399*G(.4,28.48,.232,.193)-.094*G(.66,28.43,.09,.19)
    eye=.245*G(.86,29.998,.74,.248)-.32*G(.93,29.54,.663,.256)-.098*G(1.71,29.72,.39,.41)
    cheek=.218*G(1.245,28.99,.54,.42)+.083*G(.69,29.075,.54,.2)-.08*G(1.48,28.35,.48,.41)
    smile=.83+.41*(28.28-h)
    muzzle=.238*G(.29,28.053,.75,.386)-.059*G(.05,28.26,.072,.202)-.097*G(smile,28.07,.062,.386)
    return nose+eye+cheek+muzzle+.13*G(0,29.85,.24,.42)-.035*G(.125,30.23,.036,.253)+.006*sin(114*x+z*13)*cos(z*92)
def faceY(x,z):
    w,y,d=hermite(profile,z)
    return y+d*sqrt(max(.0001,1-abs(x/w)**2.32))+relief(x,z)
def scalp(a,z):
    w,y,d=hermite(profile,z)
    x=w*sin(a)
    return V((x,faceY(x,z) if cos(a)>=0 else y+d*cos(a)*1.12,z))
part('Head',(0,.52,26),'Torso')
# Continuous facial surface with dense anterior loops, orbital hollows and nasolabial planes.
n=176
for j in range(116):
    row=[]
    for i in range(n):
        a=2*pi*i/n
        z=mix(27.84-.18*abs(sin(a))-.85*max(0,-cos(a)),32.2,j/115)
        p=scalp(a,z)
        if z<28.15:p.y-=.22*sat((28.15-z)/.31)
        row.append(point(p))
    if j:
        for i in range(n):
            x,y,z=verts[row[i]]
            t=sat((abs(x)-1.31)*1.42)*sat((28.78-z)*1.25)
            face([prev[i-1],prev[i],row[i],row[i-1]],colblend(skin,beard,t))
    else:face(row[::-1],skin)
    prev=row
face(row,skin)
# Short swept hair follows a curved receding temple and sloping nape.
def cap(a,t):
    b=cos(a)
    boundary=29.09+2.35*max(0,b)**.67-.32*ga(abs(sin(a))-.766,.125)-.09*cos(3*a)+.074*sin(4*a)
    p=scalp(a+.13*t,mix(boundary,32.2,t))
    return p+V((sin(a),cos(a),t))*(.044+.061*t+.016*sin(59*a+15*t))
sheet(lambda u,t:cap(u*2*pi,t),98,23,hair)
for j in range(390):
    a=j*2.39996; t=R(.003,.916); length=min(.998-t,R(.078,.22))
    sweep(lambda u:cap(a+.086*u,t+u*length),lambda u:.037*sin(pi*u)**.52,random.choice([0x846957,0x765844,0x957664]),6,5)
for s in [-1,1]:
    def on(x,z,h=0):return V((s*x,faceY(s*x,z)+h,z))
    # Almond-shaped eye aperture, recessed irises, tapered canthi, separate lid shelves.
    def lid(t,b=1):
        x=.39+1.068*t; z=29.486+.059*t+.029*s*x+(.148 if b==1 else -.117)*sin(pi*t)**.86
        return V((s*x,3.083-.334*t+.101*sin(pi*t),z))
    def globe(t,u):
        p=lid(t,-1).lerp(lid(t),u)
        p.y+=.105*sin(pi*t)*sin(pi*u)
        return p
    sheet(globe,32,12,0xe4cfaf)
    for sign in [1,-1]:
        def eyelid(t,u):
            p=lid(t,sign); z=p.z+sign*(.155+.056*sign)*u*(.42+.58*sin(pi*t))
            return p.lerp(on(abs(p.x),z,-.035),u)+V((0,.091*sin(u*pi),0))
        sheet(eyelid,32,8,skin)
        sweep(lambda t:lid(t,sign),lambda u:.022*sin(pi*u),shadow,25)
        sweep(lambda t:eyelid(t,.82)+V((0,.012,0)),lambda t:.019*sin(pi*t),shade,24)
    for r,col,h in [(.136,shadow,.0),(.098,0x987048,.011),(.057,ink,.021)]:
        def iris(t,u):
            x=.897+s*.019+r*u*cos(2*pi*t);z=29.529+.029*s+r*u*sin(2*pi*t)
            q=sat((x-.39)/1.068)
            v=sat((z-lid(q,-1).z)/max(.001,lid(q).z-lid(q,-1).z))
            p=globe(q,v);p.y+=.008+h;return p
        sheet(iris,26,4,col)
    for j in range(2):
        sweep(lambda t:on(.51+1.15*t,29.24-.108*sin(pi*t)+.06*t-.069*j+.025*s,.004),lambda t:.022*sin(pi*t),0xc19d80,24)
    def brow(t):
        return on(.155+1.59*t,29.927+.182*sin(pi*t*.93)+.051*s*t-.11*t*t,.034)
    sweep(brow,lambda t:.131*(sin(pi*t)**.52)*(1.36-.74*t),hair,34,11)
    for j in range(46):
        t=.92*j/46
        sweep(lambda u:brow(t+.076*u)+V((0,.106*sin(pi*(t+.06*u))**.45,.19*(u-.5))),lambda u:.02*sin(pi*u),random.choice([shadow,hair,beard]),5,4)
    for i in range(3):
        sweep(lambda u:on(.18+u*1.35,30.34+.16*i+.038*sin(u*5+i),.001),lambda u:.009*sin(pi*u),0xc29f83,21,4)
    # Columella, alar rim and hollow asymmetrical nostril.
    def nostril(t,r):
        x=.334+.171*r*cos(2*pi*t)
        z=28.421+.064*r*sin(2*pi*t)+.126*(x-.3)
        return on(x,z,.012)
    sheet(nostril,23,5,ink)
    sweep(lambda t:nostril(t,1),lambda u:.032,shade,27)
    sweep(lambda t:on(.63+.44*t,28.445-.69*t+.028*s,.011),lambda u:.02*sin(pi*u),0xb08a70,17)
    # Folded helix with concha, lobule and tragus.
    def ear(t,r):
        a=2*pi*t
        x=2.255+r*(.379+.08*sin(a))*cos(a)
        z=28.974+.839*r*sin(a)+.045*s
        y=.76+.21*r+.19*ga(r-.831,.127)+.12*cos(a*3)*r+.19*ga(r-.42,.15)
        return V((s*x,y,z))
    sheet(ear,42,15,skin)
    sheet(lambda t,r:ear(t,r*.31)+V((0,.01,0)),30,6,shade)
    sweep(lambda t:ear(t,.85),lambda u:.081+.047*sin(u*pi),skin,32)
    sweep(lambda t:ear(t*.71-.16,.48),lambda u:.058*sin(pi*u),skin,20)
    # Moustache with a central part and curved grain, carved rather than pasted.
    def moust(t):
        z=28.133-.221*t**3+.018*s
        p=on(.036+1.018*t,z)
        p.y=max(p.y,3.37-.52*t*t)+.057
        return p
    sweep(moust,lambda u:.159*(.51+.65*sin(pi*u)**.39),hair,26,11)
    for j in range(52):
        t=j/55
        sweep(lambda u:moust(t+.09*u)+V((0,.118+.039*sin(pi*u),.128-.282*u)),lambda u:.029*sin(pi*u)**.48,random.choice([hair,beard,shadow]),6,5)
# Oral cavity, individual teeth and lip edge retained behind moving chin.
loft([(27.16,0,2.57,.82,.47),(27.73,0,2.73,1.08,.52),(28.06,0,2.68,.97,.45)],ink,29,.003)
for i in range(-5,6):
    x=i*.168
    loft([(27.791+.067*x*x,x,3.323-.34*x*x,.071,.074),(27.86,x,3.311-.33*x*x,.083,.086),(28.016,x,3.27-.32*x*x,.082,.08)],0xe5cba7,10,.003,.6)
sweep(lambda t:(2*t-1,3.41-.47*(2*t-1)**2,27.977+.033*cos(4*pi*t)),lambda t:.059*sin(pi*t),lip,32)

part('Jaw',(0,.92,28.38),'Head')
chin=[(26.02,.37,1.79,1.15),(26.12,.88,1.65,1.67),(26.37,1.34,1.37,2.12),(26.85,1.75,1,2.5),(27.41,2.01,.76,2.61),(27.88,2.087,.58,2.46),(28.4,2.14,.47,2.35),(29.2,2.145,.43,2.36)]
def jawline(a,t):
    b=cos(a)
    z=mix(26.02,27.761+1.23*abs(sin(a))**3.25,t)
    w,y,d=hermite(chin,z)
    x=w*sin(a)
    return V((x,y+b*d+.028*sin(3*a)+.043*ga(z-26.76,.183),z))
for j in range(39):
    row=[point(jawline(i*2*pi/94,j/38)) for i in range(94)]
    if j:
        for i,k in enumerate(row):
            x,y,z=verts[k]
            stubble=sat((27.02+.56*abs(x)**1.39-z)*4)
            face([prev[i-1],prev[i],k,row[i-1]],colblend(skin,beard,.09+.91*stubble))
    else:face(row[::-1],beard)
    prev=row
face(row,shade)
for i in range(910):
    a=R(-1.39,1.39); t=R(.13,.96)
    x,y,z=jawline(a,t)
    if z>27.066+.58*abs(x)**1.42:continue
    sweep(lambda u:jawline(a+.025*sin(4*u+i),t-.089*u)+V((.033*sin(a),.044*cos(a),-.073*u)),lambda u:.044*sin(pi*u)**.54,random.choice([beard,0x765741,0x93755d,0x684d3f]),5,4)
sweep(lambda t:((2*t-1)*.988,3.376-.384*(2*t-1)**2,27.656+.156*(2*t-1)**2),lambda u:.114*sin(pi*u),0xd1a07e,36,9)
for i in range(-8,9):
    sweep(lambda t:(i*.042+.015*sin(pi*t),3.431+.03*t,27.421-.135*t),lambda t:.029*sin(pi*t),beard,6,4)
# Retain the A attachment tree and replace only sculpted data. Two additional segmented muscle transitions.
objects={o.name:o for o in bpy.context.scene.objects if o.type=='MESH'}
assert len(objects)==17 and 'Head' in objects
for name,(origin,parent,vs,fs,cs) in parts.items():
    obj=objects[name]
    mesh=bpy.data.meshes.new(name+' • B carved')
    mesh.from_pydata([(x,-y,z) for x,y,z in (p-origin for p in vs)],[],fs)
    keys=sorted(set(cs))
    for c in keys:mesh.materials.append(material(c))
    for f,c in zip(mesh.polygons,cs):f.material_index=keys.index(c)
    obj.data=mesh
    obj['revision']='B / front profile and carving'
for name,obj in objects.items():
    mesh=obj.data
    bm=bmesh.new();bm.from_mesh(mesh)
    if name not in parts:
        # Rounded bevels across anatomical seams, retain A engraving and armor.
        if name.startswith(('Upper','Hand','Torso','Thigh')):
            edges=[e for e in bm.edges if e.is_manifold and e.calc_length()>.56 and .4<e.calc_face_angle()<1.72]
            if edges:bmesh.ops.bevel(bm,geom=edges,offset=.081,segments=2,clamp_overlap=True,affect='EDGES')
            for v in bm.verts:
                x,y,z=v.co
                if name=='Torso':
                    v.co.x*=1+.081*ga(z-13.1,1.48)+.026*ga(z-3.54,2.4)
                    if y<0:v.co.y*=1+.067*ga(z-13.4,1.36)
                elif name.startswith('Hand'):v.co.x*=1+.05*ga(z,1.15)
    bmesh.ops.triangulate(bm,faces=list(bm.faces))
    # Keep authored winding of the open lid, hair and ear sheets and the A shell.
    bm.normal_update()
    print(name,len(bm.faces),flush=True)
    bm.to_mesh(mesh);bm.free();mesh.update()
    for f in mesh.polygons:f.use_smooth=True

def color(mat):
    return int(mat.name.split('_')[-1].split('.')[0],16)
def dump(file,entries,coarse=False):
    with open(file,'wb') as stream:
        def write(fmt,*args):stream.write(struct.pack('<'+fmt,*args))
        def word(s):write('B',len(s));stream.write(s.encode())
        write('i',len(entries))
        for name,obj in entries.items():
            mesh=obj.data
            p=obj.location
            word(name);word(obj.parent.name if obj.parent else '');write('fff',p.x,p.z,p.y)
            write('i',len(mesh.polygons)*3)
            print(name,len(mesh.polygons),'triangles')
            for f in mesh.polygons:
                rgb=color(mesh.materials[f.material_index])
                for i in reversed(f.vertices):
                    v=mesh.vertices[i];x,y,z=v.co
                    n=v.normal.lerp(f.normal,.074 if name in parts else .37).normalized()
                    pigment=rgb
                    if coarse:
                        rough=.91+.083*sin(51*x+22*z)*cos(32*y)+.09*n.y
                        pigment=sum(int(((rgb>>k)&255)*rough)<<k for k in (0,8,16))
                    write('ffffffI',x,z,y,n.x,n.z,n.y,pigment)
dump(out/(stem+'.bin'),objects)
bpy.ops.wm.save_as_mainfile(filepath=str(master),compress=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.duplicate(linked=False)
dupes=list(bpy.context.selected_objects)
bpy.ops.export_scene.fbx(filepath=str(out/(stem+'.fbx')),use_selection=True,axis_forward='-Z',axis_up='Y',use_triangles=True,bake_anim=False,apply_unit_scale=True)
lod={}
for obj in dupes:
    key=obj.name.split('.')[0]
    if key not in parts:continue
    mod=obj.modifiers.new('Reduce relief','DECIMATE');mod.ratio=.30
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.modifier_apply(modifier=mod.name)
    lod[key]=obj
dump(out/'CarvedRelief.bin',lod,True)
