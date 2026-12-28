import bpy as b, os, math, random
from mathutils import Vector
os.chdir(os.path.dirname(os.path.abspath(__file__)))
b.ops.wm.read_factory_settings(use_empty=True)
S=b.context.scene
random.seed(9)
mats={}
def mat(name,c,rough=.7,tex=None):
 m=b.data.materials.new(name);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF')
 col=tuple((int(c[i:i+2],16)/255)**2.2 for i in [0,2,4])+(1,)
 m.diffuse_color=col;p.inputs['Base Color'].default_value=col;p.inputs['Roughness'].default_value=rough
 if tex:
  t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=b.data.images.load(os.path.abspath('Refs/'+tex));m.node_tree.links.new(t.outputs[0],p.inputs['Base Color'])
 mats[name]=m
for n,c in zip('Brick Joint Stone Trim Glass Frame Brown Green Red Walk Yellow Asphalt Iron Room Interior Leaf Bark Gold'.split(),'D3AE94 B28E7B B69070 E8D4BD 6290A7 30333A 624038 42832E BD2335 999597 E6BD57 525159 464245 383B3C E7DAC5 637742 685242 A68C4C'.split()):mat(n,c,.18 if n=='Glass' else .65)
mat('Photo','FFFFFF',.5,'Kia.png');mat('Market','FFFFFF',.4,'Market.png')
groups={}
def mesh(g,n,v,f,uv=None):
 me=b.data.meshes.new(g);me.from_pydata(v,[],f);me.materials.append(mats[n])
 if uv:
  u=me.uv_layers.new()
  for i,(x,y) in enumerate(uv):u.data[i].uv=(x/945,1-y/2048)
 o=b.data.objects.new(g,me);S.collection.objects.link(o);groups.setdefault(g,[]).append(o);return o
def box(g,n,x,y,z,w,d,h):
 v=[(x+i*w/2,y+j*d/2,z+k*h/2) for k in [-1,1] for j in [-1,1] for i in [-1,1]]
 return mesh(g,n,v,[(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)])
def sign(g,n,x,y,z,w,h,uv):
 mesh(g,n,[(x+i*w/2,y,z+j*h/2) for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]],[(0,1,2,3)],uv)
# x right, -Y faces street, garage at origin
for i in range(-4,2):
 x=i*4.4;shop=i<-1
 for l in range(3):
  z=3.8*l;g=('Shop' if shop else 'Kia')+'_%s_F%d'%(i+4,l)
  box(g,'Interior',x,4,z+3.68,4.4,8,.24)
  box(g,'Joint',x,7.88,z+1.79,4.4,.24,3.58)
  box(g,'Interior',x-2.12,4,z+1.79,.16,7.8,3.58)
  if i==1:box(g,'Interior',x+2.12,4,z+1.79,.16,7.8,3.58)
  if l:
   y=-.42 if not shop else -.16
   box(g,'Joint',x,y+.12,z+1.9,4.4,.24,3.8)
   # brick tiles with recessed joints, front only
   for r in range(32):
    for j in range(10):
     if 8<=r<23 and 1<=j<9:continue
     a=x-2.196+j*.44;c=z+.005+r*3.8/32
     mesh(g,'Brick',[(a,y-.012,c),(a+.432,y-.012,c),(a+.432,y-.012,c+.109),(a,y-.012,c+.109)],[(0,1,2,3)])
   box(g,'Frame',x,y-.10,z+1.85,3.6,.19,1.91)
   for k in range(3):
    a=x+(k-1)*1.13
    box(g,'Glass',a,y-.201,z+1.85,1.065,.03,1.68)
   box(g,'Frame',x,y-.18,z+.92,3.65,.32,.075)
   if l==2:box(g,'Trim',x,0,11.44,4.4,1.24,.17)
   continue
  for a in [x-2,x+2]:
   box(g,'Stone',a,0,1.8,.4,.52,3.6)
   for h in [.98,1.36,2.95]:box(g,'Trim',a,-.27,h,.4,.025,.055)
  if i==0:
   box(g,'Brown',x,.04,1.5,3.6,.12,3)
   sign(g,'Photo',x,-.03,1.5,3.6,3,[(272,1470),(637,1437),(619,1080),(275,1080)])
   for j in range(10):box(g,'Frame',x,0,3+j*.063,3.6,.16,.052)
   t='Kia_4_F1';box(t,'Frame',.53,-.57,4.18,3.13,.18,1.64)
   sign(t,'Photo',.53,-.67,4.18,3.10,1.61,[(405,800),(719,825),(710,651),(403,612)])
   box(g,'Trim',-2,-.37,1.75,.39,.2,.53)
   for a in [-2.08,-1.95]:box(g,'Iron',a,-.31,.76,.035,.04,1.52)
  else:
   n='Green' if shop else 'Frame'
   box(g,n,x,.1,1.82,3.6,.14,3.55)
   for k in range(4):
    a=x+(k-1.5)*.87
    box(g,'Glass',a,.012,1.68,.78,.045,2.47)
    box(g,'Glass',a,.012,3.16,.78,.045,.36)
   if i in [-2,-1]:
    for j in range(2):box(g,'Trim',x,-.22-j*.32,.08,2.1,.34,.16 if j else .32)
    for a in [x-.1,x+.1]:box(g,'Trim',a,-.065,1.52,.04,.08,.42)
   if shop:
    box(g,'Red',x,-.27,3.66,4.4,.94,.98)
    if i==-3:sign(g,'Market',x,-.75,3.66,3.45,.95,[(0,2048),(945,2048),(945,0),(0,0)])
 for j in range(4):
  for k in range(4):box('Paving','Walk',x+(j-1.5)*1.1,-.4-k*.8,-.091,1.093,.79,.18)
 for j in range(11):
  a=x+(j-5)*.4;box('Paving','Yellow',a,-2.16,.007,.395,.32,.016)
  for k in range(3):box('Paving','Yellow',a,-2.26+k*.10,.021,.34,.044,.017)
 box('Paving','Trim',x,-3.29,-.10,4.39,.18,.2)
 box('Paving','Asphalt',x,-4.55,-.24,4.4,2.36,.1)
 for j in range(12):box('Paving','Iron',x,-3.4-j*.052,-.18,1.36,.035,.038)
# keep modules independent with local pivots
for i in range(-4,2):
 x=i*4.4
 for l in [1,2]:
  g=('Shop' if i<-1 else 'Kia')+'_%s_F%d'%(i+4,l)
  y=-.42 if i>=-1 else -.16
  for k in range(3):
   a=x+(k-1)*1.13
   if i>=-1 or (i+l+k)%3:
    sign(g,'Photo',a,y-.23,3.8*l+1.85,1.055,1.67,[[(301,562),(411,574),(409,403),(307,414)],[(433,578),(532,587),(533,437),(432,421)],[(562,588),(652,596),(646,455),(557,438)]][(k+l-1)%3])
  if i==-1:
   for j in range(17):box(g,'Frame',x-1.96,y-.05,3.8*l+1+j*.104,.36,.13,.06)
 if i in [-2,-4]:
  g='Shop_%s_F0'%(i+4)
  for j in range(33):box(g,'Green',x-1.68+j*.105,-.027,1.75,.016,.025,2.77)
  for j in range(9):box(g,'Green',x,-.04,.42+j*.33,3.44,.024,.022)
 if i==-3 or i==-2:
  g='Shop_%s_F0'%(i+4)
  for j in range(19):box(g,'Green',x-1.7+j*.19,-.04,3.13,.032,.05,.45)
b.context.view_layer.update()
for g,objects in groups.items():
 for o in objects:o.select_set(True)
 b.context.view_layer.objects.active=objects[0]
 b.ops.object.join();o=b.context.object;o.name=g;b.ops.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS');o.select_set(False)
for m in mats.values():
 if m.name in ['Photo','Market']:m.node_tree.nodes.get('Image Texture').image.pack()
S.unit_settings.system='METRIC'
b.ops.wm.save_as_mainfile(filepath=os.path.abspath('KiaBlock.blend'))
b.ops.export_scene.fbx(filepath=os.path.abspath('KiaBlock.fbx'),path_mode='COPY',embed_textures=True,add_leaf_bones=False)
S.render.engine='CYCLES';S.cycles.samples=8;S.cycles.use_denoising=False
S.world=b.data.worlds.new('Day');S.world.color=(.64,.75,.9)
b.ops.object.light_add(type='SUN',rotation=(.62,-.48,-.4));b.context.object.data.energy=2.2
b.ops.object.camera_add(location=(-2,-34,6));cam=b.context.object;S.camera=cam;cam.data.lens=40;cam.rotation_euler=(Vector((-6.6,0,5))-cam.location).to_track_quat('-Z','Y').to_euler()
S.render.resolution_x=1440;S.render.resolution_y=810;S.render.filepath=os.path.abspath('Preview.png');b.ops.render.render(write_still=True)
