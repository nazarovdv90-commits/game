from pathlib import Path
import random,bpy,math
from mathutils import Vector
from math import sin,cos,pi
here=Path(__file__).resolve().parent
src=(here/'motion.py').read_text(encoding='utf-8-sig').split('for animal in (False,True):')[0]
src=src.replace("put('ifB',1","put('ifB',2").replace("for v in mesh.vertices:put('3fB',*xyz(v.co),ids[v.groups[0].group])","for v in mesh.vertices:put('3fB3f',*xyz(v.co),ids[v.groups[0].group],*xyz(v.normal))")
exec(src)
out=base/'Studies16';out.mkdir(exist_ok=True)
data=out
random.seed(44)
R=random.uniform
for animal in (False,True):
 name='Mammoth' if animal else 'Resident_04'
 bpy.ops.wm.open_mainfile(filepath=str(base/('Tribe-Wildlife/Wildlife.blend' if animal else 'Tribe-Family/Tribe.blend')))
 scene=bpy.context.scene
 rig=bpy.data.objects[name]
 ob=next(o for o in scene.objects if o.type=='MESH' and o.find_armature()==rig)
 for o in list(scene.objects):
  if o not in [ob,rig]:bpy.data.objects.remove(o,do_unlink=True)
 rig.location=(0,0,0);rig.rotation_euler=(0,0,0)
 m=ob.data
 m.calc_loop_triangles()
 V=[v.co.copy() for v in m.vertices];G=[v.groups[0].group for v in m.vertices]
 F=[tuple(t.vertices) for t in m.loop_triangles]
 C=[m.materials[t.material_index].name.split()[-1].split('.')[0].upper() for t in m.loop_triangles]
 def pt(p,g):
  V.append(Vector(p));G.append(g);return len(V)-1
 def face(a,b,c,col):
  F.append((a,b,c));C.append(col)
 def line(a,b,r,t,g,col,n=5):
  a,b=Vector(a),Vector(b);d=(b-a).normalized();u=d.orthogonal().normalized();v=d.cross(u)
  start=len(V)
  for p,w in [(a,r),(b,t)]:
   for j in range(n):
    ang=2*pi*j/n
    pt(p+w*(cos(ang)*u+sin(ang)*v),g)
  for j in range(n):
   x=start+j;y=start+(j+1)%n
   face(x,y,x+n,col);face(y,y+n,x+n,col)
 def lock(p,n,g,l,w,col):
  down=Vector((R(-.12,.12),R(.06,.32),-1))
  d=(down-n*min(.0,down.dot(n))).normalized()
  side=d.cross(n).normalized()
  root=p-n*w*.35
  mid=p+d*l*.43+n*w*1.35
  tip=p+d*l+n*w*.9+side*R(-w,w)
  ids=[pt(x,g) for x in (root-side*w,root+side*w,mid-side*w*.65,mid+side*w*.65,tip)]
  for i,j,k in [(0,1,2),(1,3,2),(2,3,4)]:
   a,b,c=[ids[h] for h in (i,j,k)]
   if (V[b]-V[a]).cross(V[c]-V[a]).dot(n)<0:b,c=c,b
   face(a,b,c,col)
 if not animal:
  for i,v in enumerate(V):
   if ob.vertex_groups[G[i]].name=='Neck':
    v.x*=.86;v.y*=.89;v.z=1.62+(v.z-1.62)*.89
   elif .6<v.z<1.46 and abs(v.x)<.31:
    v.y*=1+.017*sin(55*v.z+v.x*15)
  neck=ob.vertex_groups['Neck'].index
  spine=ob.vertex_groups['Spine'].index
  for s in [-1,1]:
   for i in range(8):
    z=.765+i*.021;x=s*(.186-.043*i/10)
    from mathutils.bvhtree import BVHTree
    surf=BVHTree.FromPolygons(V,[f for f,k in zip(F,C) if k=='5C493F'])
    hit=surf.ray_cast(Vector((x,-1,z)),Vector((0,1,0)))[0]
    if hit is None:continue
    y=hit.y-.004
    line((x,y,z),(x+s*.018,y+.009,z+.009),.004,.003,spine,'E1B87C')
   for j in range(3):
    x=s*(.107+.012*j)
    line((x,-.161+.009*j,1.688),(x+s*.011,-.157+.009*j,1.712),.004,.005,neck,'E9D1A4')
   for j in range(5):
    z=.09+j*.027
    g=ob.vertex_groups['Knee'+('.L' if s==1 else '.R')].index
    for k in (-1,1):
     line((s*.16-.045,-.178+j*.014,z),(s*.16+.045,-.178+j*.014,z+k*.027),.005,.005,g,'CB995D')
  for j in range(21):
   a=(j-10)*.10
   x=.198*sin(a);y=-.209*cos(a)
   line((x,y,1.857),(x+.003,y-.002,1.876),.005,.004,neck,'CA9C60' if j%2 else '4B3023')
  for j in range(16):
   a=j*pi/8
   line((.034*cos(a),-.212,1.865+.034*sin(a)),(.034*cos(a+.4),-.212,1.865+.034*sin(a+.4)),.006,.006,neck,'D3A061')
  line((0,-.207,1.865),(0,-.235,1.865),.032,.001,neck,'399E96',12)
 for index,(a,b,c) in enumerate(F.copy()):
  col=C[index];g=G[a];bone=ob.vertex_groups[g].name
  A,B,D=V[a],V[b],V[c]
  normal=(B-A).cross(D-A);area=normal.length*.5
  n=normal.normalized()
  center=(A+B+D)/3
  if animal:
   if col not in ['704636','472C27','9C6C4B'] or bone.startswith(('Trunk','Foot')) or center.z<.18:continue
   if bone=='Head' and center.y<-1.03 and center.z<1.08:continue
   density=407;length=.19 if center.z>.55 else .09
   palette=['39231E','523225','68402A','77472D','845032','986442','AC7850']
   tone=1.84*center.z+R(-1,1)
  elif col=='201819' and bone=='Neck':
   if center.y<-.105 and 1.665<center.z<1.94:continue
   density=1100;length=.033;palette=['1A1415','261B19','382621','483329'];tone=1
  elif col=='7B5B4C' and (center.z>1.28 or center.z<.42):
   density=1150;length=.048;palette=['583627','795340','9D7551','BD966B','DFC49A'];tone=2
  else:continue
  for j in range(int(area*density+random.random())):
   u,v=random.random(),random.random()
   if u+v>1:u,v=1-u,1-v
   p=A+(B-A)*u+(D-A)*v
   color=palette[max(0,min(len(palette)-1,round(tone+R(-1.6,1.6))))]
   lock(p,n,g,length*R(.55,1.38),R(.009,.021) if animal else R(.003,.009),color)
 print('DETAIL',name,len(V),len(F),flush=True)
 assert len(V)<65535
 mesh=bpy.data.meshes.new(name+' Detail')
 mesh.from_pydata(V,[],F);mesh.update()
 names=[g.name for g in ob.vertex_groups]
 ob.data=mesh
 if not ob.vertex_groups:
  for key in names:ob.vertex_groups.new(name=key)
 for j,group in enumerate(ob.vertex_groups):group.add([i for i,k in enumerate(G) if k==j],1,'REPLACE')
 palette=list(dict.fromkeys(C))
 for col in palette:
  mat=bpy.data.materials.new('Hide '+col)
  mat.diffuse_color=tuple((x/255)**2.2 for x in bytes.fromhex(col))+(1,)
  mat.use_nodes=True
  bs=mat.node_tree.nodes.get('Principled BSDF')
  bs.inputs['Base Color'].default_value=mat.diffuse_color
  bs.inputs['Roughness'].default_value=.84
  tree=mat.node_tree
  noise=tree.nodes.new('ShaderNodeTexNoise')
  noise.inputs['Scale'].default_value=96
  noise.inputs['Detail'].default_value=3
  bump=tree.nodes.new('ShaderNodeBump')
  bump.inputs['Strength'].default_value=.32
  bump.inputs['Distance'].default_value=.009
  tree.links.new(noise.outputs['Fac'],bump.inputs['Height'])
  tree.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
  ramp=tree.nodes.new('ShaderNodeValToRGB')
  for el,k in zip(ramp.color_ramp.elements,[.42,1.52]):
   el.color=tuple(x*k for x in mat.diffuse_color[:3])+(1,)
  tree.links.new(noise.outputs['Fac'],ramp.inputs['Fac'])
  tree.links.new(ramp.outputs[0],bs.inputs['Base Color'])
  mesh.materials.append(mat)
 for p,col in zip(mesh.polygons,C):p.material_index=palette.index(col);p.use_smooth=True
 scene.render.fps=24
 export(rig,animal)
 if animal:
  for track in rig.animation_data.nla_tracks:track.mute=True
  for pb in rig.pose.bones:pb.matrix_basis.identity()
 else:
  bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);rig.select_set(True)
  bpy.ops.export_scene.gltf(filepath=str(out/(name+'.glb')),use_selection=True)
 bpy.context.view_layer.update()
 scale=rig.scale.x
 def aim(obj,pos,target):
  obj.location=Vector(pos)*scale;obj.rotation_euler=(Vector(target)*scale-obj.location).to_track_quat('-Z','Y').to_euler()
 target=(0,-.44,.78) if animal else (0,0,1.05)
 bpy.ops.object.camera_add();cam=scene.camera=bpy.context.object
 aim(cam,(4,-5,2.1) if animal else (1,-6,1.65),target)
 cam.data.type='ORTHO';cam.data.ortho_scale=scale*(3.28 if animal else 2.46)
 for pos,power,tint in [((-3,-4,5),550,(1,.82,.65)),((4,-2,3),310,(.74,.85,1)),((1,3,4),720,(1,.8,.55))]:
  bpy.ops.object.light_add(type='AREA');light=bpy.context.object;aim(light,pos,target)
  light.data.energy=power*scale**2;light.data.size=3*scale;light.data.color=tint
 bpy.ops.mesh.primitive_plane_add(size=200*scale)
 floor=bpy.data.materials.new('Slate');floor.diffuse_color=(.065,.079,.086,1);bpy.context.object.data.materials.append(floor)
 floor.use_nodes=True
 floor.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=floor.diffuse_color
 scene.world=bpy.data.worlds.new('Studio');scene.world.color=(.22,.23,.26)
 scene.render.engine='CYCLES';scene.cycles.samples=6;scene.cycles.use_denoising=True
 scene.render.resolution_percentage=100;scene.render.resolution_x=960 if animal else 600;scene.render.resolution_y=720 if animal else 900
 scene.render.image_settings.file_format='PNG';scene.render.filepath=str(out/(name+'.png'))
 bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
 bpy.ops.render.render(write_still=True)

