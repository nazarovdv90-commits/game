from pathlib import Path
import bpy, math, struct, os
from math import sin,cos,pi,radians,sqrt,acos,atan2
from mathutils import Quaternion,Vector
base=Path(__file__).resolve().parents[1]/'Exports'
work=Path(__file__).parent
out=work/'outputs'/'Tribe_Motion'
out.mkdir(parents=True,exist_ok=True)
data=work/'RigData'
data.mkdir(exist_ok=True)
bpy.context.preferences.filepaths.save_version=0
def clamp(x,a=0,b=1):return min(b,max(a,x))
def smooth(x):
 x=clamp(x);return x*x*(3-2*x)
def q(x=0,y=0,z=0):return Quaternion((0,0,1),radians(z))@Quaternion((0,1,0),radians(y))@Quaternion((1,0,0),radians(x))
def xyz(p):return (-p.x,p.z,-p.y)
def quat(r):return (r.x,-r.z,r.y,r.w)
def pose(rig,clip,t):
 n=rig.name;deer=n in ('Stag','Doe');hare=n=='Hare';mam=n=='Mammoth';bis=n=='Bison'
 run=clip=='Run'
 a=t*pi*2
 b=rig.data.bones
 rotations={k:Quaternion() for k in b.keys()}
 rise=reach=0
 rotations['Tail']=q(6*sin(a),0,17*sin(a+.7))
 for s,side in [(-1,'.L'),(1,'.R')]:
  if 'Ear'+side in b:rotations['Ear'+side]=q(9*cos(a+s*.7),s*10*sin(a),0)
 if clip in ('Walk','Run'):
  spread=.65 if run else .37
  if mam:spread*=.67
  if hare:spread=.54
  # Foot targets sweep backwards in stance and return raised. Solve both links in the sagittal plane.
  for front in (True,False):
   for j,side in enumerate(('.L','.R')):
    key=('Front' if front else 'Back')+side
    top=b['Leg_'+key];low=b['Lower_'+key]
    A,B,C=top.head_local,low.head_local,low.tail_local
    l1=(B-A).length;l2=(C-B).length
    phase=(t+(.5*j+(.52 if front else 0) if run else .5*j+(.25 if front else 0)))%1
    if run and n in ('Wolf','Smilodon','Stag','Doe'):phase=(t+.12*j+(.52 if front else 0))%1
    if hare:phase=(t+(.42 if front else 0))%1
    support=.40 if run or hare else .61
    u=clamp((phase-support)/(1-support))
    lift=sin(pi*u)**2
    step=2*phase/support-1 if phase<support else 1-2*smooth(u)
    y=C.y-A.y+step*spread*(l1+l2)
    down=A.z-C.z-lift*(l1+l2)*(.29 if run else .185)
    angle=atan2(y,down)
    knee=(1 if front else -1)*acos(clamp((down**2+y**2-l1*l1-l2*l2)/(2*l1*l2),-1,1))
    first=angle-atan2(l2*sin(knee),l1+l2*cos(knee))
    b1=atan2(B.y-A.y,A.z-B.z);b2=atan2(C.y-B.y,B.z-C.z)
    upper=first-b1;lower=knee-(b2-b1)
    rotations['Leg_'+key]=Quaternion((1,0,0),upper)
    rotations['Lower_'+key]=Quaternion((1,0,0),lower)
    rotations['Foot_'+key]=Quaternion((1,0,0),-upper-lower+.28*lift)
  rise=(.021 if run else .01)*cos(2*a)
  if hare:rise+=.155*max(0,sin(a))**2
  rotations['Neck']=q((7 if run else 3)*sin(2*a),0,3*cos(a))
  rotations['Head']=q(-3*sin(2*a+.55),0,3*sin(a))
 elif clip=='Feed':
  amount=smooth(min(t,1-t)/.235)
  pitch=100 if deer else 16 if bis else 9 if mam else 41 if hare else 46
  rotations['Neck']=q(amount*(pitch+2*sin(4*a)),0,amount*6*sin(a))
  rotations['Head']=q(amount*((-23 if deer else 21 if not mam else -4)+4*sin(5*a)),0,0)
  reach=.022*amount
 elif clip=='Attack':
  ready=smooth(t/.27)-smooth((t-.27)/.17)
  p=smooth((t-.27)/.17)-smooth((t-.49)/.42)
  reach=.33*p-.11*ready;rise=-.051*ready+.065*p
  rotations['Neck']=q(-18*ready+26*p,0,6*sin(a)*p)
  rotations['Head']=q(9*ready-11*p,0,-12*sin(2*a)*p)
  for side in ['.L','.R']:
   rotations['Leg_Front'+side]=q(-31*p+11*ready)
   rotations['Lower_Front'+side]=q(17*p)
   rotations['Leg_Back'+side]=q(23*p-16*ready)
   rotations['Lower_Back'+side]=q(14*ready)
 else:
  rotations['Head']=q(3*sin(a),2*cos(a),7*sin(a))
  rotations['Neck']=q(2*sin(a+.2))
 if mam:
  for j in range(6):
   wave=sin(a-.47*j)
   bend=(5*wave if run else 2.8*wave)
   if clip=='Feed':bend+=amount*(7 if j<3 else -9)*(.65+.35*cos(2*a))
   rotations['Trunk_%02d'%(j+1)]=q(bend,2.4*wave,0)
 return Vector((0,-reach,rise)),rotations
def export(rig,animal):
 obj=next(o for o in bpy.context.scene.objects if o.type=='MESH' and o.find_armature()==rig)
 bones=list(rig.data.bones);mesh=obj.data
 clips={'Idle':72,'Walk':32,'Run':16,'Feed':108} if animal else {}
 if rig.name in ['Wolf','Smilodon']:clips['Attack']=28
 file=open(data/(rig.name+'.bytes'),'wb')
 def put(fmt,*v):file.write(struct.pack('<'+fmt,*v))
 def string(s):
  e=s.encode();put('B',len(e));file.write(e)
 put('ifB',1,rig.scale.x,len(bones))
 for bone in bones:
  string(bone.name);put('b3f',bones.index(bone.parent) if bone.parent else -1,*xyz(bone.head_local))
 mesh.calc_loop_triangles()
 put('ii',len(mesh.vertices),len(mesh.loop_triangles))
 ids=[next(j for j,k in enumerate(bones) if k.name==group.name) for group in obj.vertex_groups]
 for v in mesh.vertices:put('3fB',*xyz(v.co),ids[v.groups[0].group])
 colors=[bytes.fromhex(m.name.split()[-1].split('.')[0]) for m in mesh.materials]
 for tri in mesh.loop_triangles:
  x,y,z=tri.vertices
  put('3H3B',x,z,y,*colors[tri.material_index])
 put('B',len(clips))
 if animal:rig.animation_data_create()
 for label,length in clips.items():
  string(label);put('H',length)
  ac=bpy.data.actions.new(rig.name+'_'+label);ac.use_fake_user=True
  rig.animation_data.action=ac
  for frame in range(length+1):
   offset,rots=pose(rig,label,frame/length)
   if frame<length:put('3f',*xyz(offset))
   for bone in bones:
    r=rots[bone.name];basis=bone.matrix_local.to_quaternion()
    if frame<length:put('4f',*quat(r))
    pb=rig.pose.bones[bone.name]
    pb.rotation_mode='QUATERNION'
    pb.rotation_quaternion=basis.inverted()@r@basis
    pb.keyframe_insert('rotation_quaternion',frame=frame+1)
    if bone.name=='Root':
     pb.location=basis.inverted()@offset;pb.keyframe_insert('location',frame=frame+1)
  slot=rig.animation_data.action_slot
  rig.animation_data.action=None
  track=rig.animation_data.nla_tracks.new();track.name=label
  strip=track.strips.new(label,1,ac);strip.action_slot=slot
  track.mute=True
 file.close()
 if animal:
  bpy.ops.object.select_all(action='DESELECT')
  rig.select_set(True);obj.select_set(True);bpy.context.view_layer.objects.active=rig
  old=rig.matrix_world.copy()
  rig.location=(0,0,0);rig.rotation_euler=(0,0,0)
  for pb in rig.pose.bones:pb.matrix_basis.identity()
  bpy.context.scene.frame_set(1)
  bpy.ops.export_scene.gltf(filepath=str(out/(rig.name+'.glb')),export_format='GLB',use_selection=True,export_animations=True,export_animation_mode='NLA_TRACKS',export_force_sampling=True)
  rig.matrix_world=old
  for tr in rig.animation_data.nla_tracks:tr.mute=tr.name!='Walk'
  rig.animation_data.nla_tracks[1].strips[0].repeat=4
 print('RIG_EXPORT',rig.name,len(bones),len(clips))
for animal in (False,True):
 bpy.ops.wm.open_mainfile(filepath=str(base/('Tribe-Wildlife/Wildlife.blend' if animal else 'Tribe-Family/Tribe.blend')))
 scene=bpy.context.scene;scene.render.fps=24;scene.frame_start=1;scene.frame_end=128
 for rig in [o for o in scene.objects if o.type=='ARMATURE']:export(rig,animal)
 if animal:
  scene.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(out/'Wildlife_Motion.blend'),compress=True)


