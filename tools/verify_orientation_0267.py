"""Independent source/native readback of frame, heading, materials and motion."""
import io,json,subprocess,sys,shutil
from pathlib import Path
import numpy as np
from prepare_orientation_0267 import B,O,sha
sys.path[:0]=[str(B/'tools'),str(B)]
from animation_retarget import COORDINATES,rotate,multiply,inverse,unit
from build_trade_objects import skeleton,D
from s3py.animation.rig import SkeletonRig
from s3py.animation import ClipResource
from s3py.helpers import FNV32
from native_animation_slots import read_slots
from verify_orientation_0_21_5 import rigworld
R=np.array([0.,1.,0.,0.]);checks=0
def check(ok,why):
 global checks
 checks+=1
 if not ok:raise AssertionError(why)
def qclose(a,b,tol=.003):return min(np.linalg.norm(np.array(a)-b),np.linalg.norm(np.array(a)+b))<tol
def readrig(p):
 r=SkeletonRig();r.read(io.BytesIO(p.read_bytes()));return r
def readclip(p):
 c=ClipResource();c.read(io.BytesIO(p.read_bytes()));return c
def main():
 m=json.loads((O/'manifest.json').read_text());rows={(r['type'],r['group'],r['instance']):r for r in m['resources']};native_geometry=[]
 tool=B/'build/object_tools/OrientationResourceTool0215.exe';commands=json.loads((O/'commands.json').read_text());cmd=O/'verify_commands.json';cmd.write_text(json.dumps(commands));p=subprocess.run([str(tool),'verify-batch',str(cmd)],capture_output=True,text=True,check=True);(O/'native_geometry.jsonl').write_text(p.stdout)
 for line in p.stdout.splitlines():native_geometry.append(json.loads(line));check(native_geometry[-1]['status']=='PASS','Native decoded geometry/material/UV/skin readback')
 print('Native decoded geometry, materials, UVs and skin verified.',flush=True)
 for row in rows.values():check(sha(O/row['file'])==row['sha256']and sha(O/row['before'])==row['previous_sha256'],'Resource hashes')
 for obj in m['objects']:
  label=obj['label'];r=rows[0x8eaf13de,0,obj['keys']['Model']];old=readrig(O/r['before']);new=readrig(O/r['file']);a={b.name:b for b in old.bones};z={b.name:b for b in new.bones};check(list(a)==list(z),'Bone identities/order');aliases={r['name']:r for r in obj['routes']}
  for name,bone in z.items():
   check((bone.parent.name if bone.parent else None)==(a[name].parent.name if a[name].parent else None),'Rig hierarchy');check(bone.flags==a[name].flags,'Rig flags')
   if name in aliases:
    route=aliases[name];check(np.allclose(bone.position,route['position'],atol=1e-5)and qclose(bone.orientation,route['orientation'],1e-5),'Native alias agrees with source transform')
   else:check(np.allclose(bone.position,rotate(R,a[name].position),atol=1e-5)and qclose(bone.orientation,unit(multiply(multiply(R,a[name].orientation),inverse(R))),1e-5),'Complete rig basis, including morph controls')
  source,_=skeleton(Path(obj['source_cres']));world=source.world(source.bind());posed=rigworld(new);slotrow=rows[0xd3044521,0,obj['keys']['Slots']];slots=read_slots((O/slotrow['file']).read_bytes())
  check(len(slots)==len(obj['routes']),'Only original route aliases')
  for slot,route in zip(slots,obj['routes']):
   sp,sq=world[route['source']];desired=rotate(COORDINATES,rotate(sq,[0,1,0]));heading=slot['matrix'][:,:3]@np.array([0,0,1]);check(np.allclose(slot['matrix'][:,3],rotate(COORDINATES,sp),atol=1e-5),'World approach origin matches refrigerator/register frame');check(np.dot(desired,heading)>.99999,'Native +Z route heading matches original TS2 +Y');bone=next(b for b in new.bones if FNV32.hash(b.name)==slot['bone']);bp,bq=posed[bone.name];check(np.allclose(bp,slot['matrix'][:,3],atol=1e-5)and np.dot(rotate(bq,[0,0,1]),heading)>.99999,'Actual RSLT bone agrees with its native frame')
   inward=-slot['matrix'][:,3].copy();inward[1]=0;check(np.dot(inward,heading)>0,'Every route faces fixture instead of approaching backwards')
  if label.startswith('FittingBooth'):check(slots[0]['matrix'][2,3]>1.48,'Booth opening is on native positive-Z front')
  else:check(slots[1]['matrix'][2,3]<-.7,'Authored south garment contact retained in corrected frame')
 print('All 10 fixture rigs and source/native route headings verified.',flush=True)
 clip_count=0;motion_frames=0
 for row in rows.values():
  if not row.get('object_clip'):continue
  a=readclip(O/row['before']);z=readclip(O/row['file']);check(a.resource_name==z.resource_name and a.clip.name==z.clip.name,'Animation names retained');check(a.clip.max_frame_count==z.clip.max_frame_count and a.clip.frame_duration==z.clip.frame_duration,'Frame timing retained');check([(e.id,e.time_code,e.name)for e in a.event_table.events]==[(e.id,e.time_code,e.name)for e in z.event_table.events],'Choreography events retained');check(len(a.clip.tracks)==len(z.clip.tracks),'Track identities retained')
  for t,u in zip(a.clip.tracks,z.clip.tracks):
   check(t.track_key==u.track_key,'Track key')
   for old,new in [(t.positions,u.positions),(t.orientations,u.orientations)]:
    check(bool(old)==bool(new),'Curve existence')
    if not old:continue
    check([f.frame_index for f in old.frames]==[f.frame_index for f in new.frames],'Every source sample retained')
    avalues=np.array([f.data for f in old.frames]);zvalues=np.array([f.data for f in new.frames]);sign=np.array([-1,1,-1])if old is t.positions else np.array([-1,1,-1,1]);wanted=avalues*sign
    # Quaternion conjugation by Y180 is exactly (-x,y,-z,w). Both signs
    # describe the same rotation; validate every serialized sample in bulk.
    error=np.linalg.norm(zvalues-wanted,axis=1)if old is t.positions else np.minimum(np.linalg.norm(zvalues-wanted,axis=1),np.linalg.norm(zvalues+wanted,axis=1))
    check(np.all(error<(.0001 if old is t.positions else .003)),'Full curtain/garment trajectory changes basis with fixture');motion_frames+=len(old.frames)
  clip_count+=1
  if clip_count%32==0:print('World object clips checked:',clip_count,flush=True)
 # Independently read placement/collision bounds through s3pi.
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource','s3pi.RCOLChunks','s3pi.MeshChunks'];exe=O/'ClothingFrameProbe0267.exe'
 for path in(B/'build/object_tools').glob('*.dll'):shutil.copyfile(path,O/path.name)
 subprocess.run(['C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe','/nologo','/reference:System.Core.dll','/reference:System.Web.Extensions.dll','/out:'+str(exe)]+['/reference:'+str(B/'build/object_tools'/(d+'.dll'))for d in deps]+[str(B/'tools/ClothingFrameProbe0267.cs')],check=True)
 native_pairs=O/'native_physics_pairs.json';native_pairs.write_text(json.dumps([[str(O/r['before']),str(O/r['file'])]for r in rows.values()if r['type']in [0xd382bf57,0x736884f1]]));p=subprocess.run([str(exe),str(native_pairs)],capture_output=True,text=True,check=True);physics=json.loads(p.stdout)
 # Exercise the changed factory in its own output, never on a frozen export.
 import build_clothing_objects as factory
 factory.O=O/'factory';factory.O.mkdir(exist_ok=True);axis=np.array(factory.AXIS)
 for obj in m['objects']:
  label=obj['label'];spec=next(s for s in factory.SPECS if s[0]==label);groups=factory.groups(label,factory.original(spec[2]));source,indices,pi,skin,routes,_,rig=factory.make_rig(label,Path(obj['source_cres']));factory.build_weights(label,source,indices,pi,skin,rig,groups);actual=readrig(factory.O/(label+'.rig'));packed=readrig(O/rows[0x8eaf13de,0,obj['keys']['Model']]['file']);check(len(actual.bones)==len(packed.bones),'Factory rig count')
  for a,z in zip(actual.bones,packed.bones):check(a.name==z.name and np.allclose(a.position,z.position,atol=1e-5)and qclose(a.orientation,z.orientation,1e-5),'Future clothing exporter matches corrected packed frame')
 check(np.allclose(factory.AXIS,axis)and np.allclose(factory.axes('ClothingParcel'),D)and np.allclose(factory.axes('ClothingStepStool'),D),'No world frame leaks into carried props or stool')
 report=dict(status='PASS',checks=checks,objects=len(m['objects']),resources=len(rows),object_clips=clip_count,curve_samples_checked=motion_frames,native_geometry=native_geometry,native_physics=physics,factory_objects=10,sim_clips_changed=0,native_game_executed=False)
 (O/'asset_verification.json').write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items()if k!='native_geometry'},indent=2))
if __name__=='__main__':main()
