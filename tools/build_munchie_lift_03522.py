"""Private single-object MunchieBot rig/graph. No global locomotion replacement."""
from pathlib import Path
import sys,io,json,struct,hashlib,subprocess
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import numpy as np
from animation_retarget import SkeletonRig,FNV32
from s3py.animation.rig import Bone
from s3py.animation import ClipResource
from verify_workbench_robot_motion_0350 import native_rig
from verify_workbench_twirl_motion_0350 import pose
from clip_verify import read_clip
from package_mod import fnv
from dbpf import read_index,read_resource
from build_business_animations import rcol_chunks
from verify_trade_synchronization import inspect
S=Path('D:/TS3_Modding_Build/OFB/munchie_lift_0_35_22');BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.21/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='8b5c446beaf179767d0c6aea032f122d2f776faae2dcd24ba52d79759b65087c';GRAPH='ElanvrOFB03522MunchieLift';RIG=fnv('Elanvr.OFB03522.MunchieLiftRig');BONE='OFB_munchie_hover_lift'
PHASES=['Start','Off','On','LoopWalk','LoopWalkBad','PowerOn','PowerOff','Undock','Dock','LoopIdle']+['LoopCarry'+food for food in ['Plate','Chinese','Pizza']]+['Put'+food+height for height in ['Floor','Coffee','Table','Counter'] for food in ['Plate','Chinese','Pizza']]
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def shifted_payload(raw,height,name):
 size,relative=struct.unpack_from('<II',raw,8);start=12+relative;old=raw[start:start+size];decoded=read_clip(raw);key=FNV32.hash('OFB_attachment');values=decoded['curves'][key,1]
 curves,floats,table,float_pos=struct.unpack_from('<4I',old,24);records=[list(struct.unpack_from('<IIffHBB',old,table+20*i))for i in range(curves)];target=next(i for i,r in enumerate(records)if r[1]==key and r[6]==1)
 header=bytearray(old[:48]);data=header+bytes(20*curves);name_pos=len(data);data+=name.encode('ascii')+b'\0';source_pos=len(data);old_source=struct.unpack_from('<I',old,44)[0];data+=old[old_source:old.index(b'\0',old_source)+1]
 new_float_pos=len(data);data+=old[float_pos:float_pos+4*floats];numbers=[abs(c)for _,xyz in values for c in [xyz[0],xyz[1]-height,xyz[2]]];assert floats+len(numbers)<65536;data+=struct.pack('<'+'f'*len(numbers),*numbers)
 for i,r in enumerate(records):
  old_offset,count,typ=r[0],r[4],r[5]&7;r[0]=len(data)
  if i==target:
   width={2:8,3:10}[typ]
   for j,(frame,xyz)in enumerate(values):
    v=[xyz[0],xyz[1]-height,xyz[2]];flags=struct.unpack_from('<H',old,old_offset+j*width+2)[0]&0xfff0;flags|=sum(1<<n for n,x in enumerate(v)if x<0);data+=struct.pack('<HH3H',frame,flags,floats+j*3,floats+j*3+1,floats+j*3+2)
   r[2:4]=[0.,1.];r[5]=3
  else:data+=old[old_offset:old_offset+count*{2:8,3:10,4:12,5:6}[typ]]
  struct.pack_into('<IIffHBB',data,48+20*i,*r)
 struct.pack_into('<5I',data,28,floats+len(numbers),48,new_float_pos,name_pos,source_pos)
 return bytes(data)
def main():
 S.mkdir(exist_ok=True);out=S/'assets';out.mkdir(exist_ok=True);assert sha(BASE)==BASE_HASH;idx={e[:3]:e for e in read_index(BASE)};rows=[]
 def add(key,p):
  assert key not in idx and all(tuple(r[k]for k in ['type','group','instance'])!=key for r in rows)
  rows.append(dict(zip(['type','group','instance'],key),file=str(p),sha256=sha(p)))
 original=read_resource(BASE,idx[(0x8EAF13DE,0,16650866307438779612)]);old_path=out/'MunchieOriginal.rig';old_path.write_bytes(original);old=native_rig(old_path)
 states=inspect(read_resource(BASE,idx[(0x02D5DF13,0,fnv('ElanvrOFB0350Munchie'))]));walk_key=states[FNV32.hash('LoopWalk')]['plays'][0]['instance'];walk=read_clip(read_resource(BASE,idx[(0x6B20C4F3,0,walk_key)]));bind_y=float(old.world(old.bind())['body_rot'][0][1]);flight_y=float(old.world(pose(old,walk,0))['body_rot'][0][1]);height=float(np.float32(flight_y-bind_y));assert .8<height<1.6
 rig=SkeletonRig();rig.read(io.BytesIO(original));assert not rig.ik_chains;old_count=len(rig.bones);attachment=next(b for b in rig.bones if b.name=='OFB_attachment');assert attachment.parent.name=='transformBone'
 # Append rather than insert: all existing mesh/slot joint indices survive.
 lift=Bone(rig);lift.name=BONE;lift.position=[0.,height,0.];lift.flags=35;lift.parent=attachment.parent;rig.bones.append(lift);lift.opposite=lift;attachment.parent=lift
 stream=io.BytesIO();rig.write(stream);p=out/'MunchieLift.rig';p.write_bytes(stream.getvalue());add((0x8EAF13DE,0,RIG),p)
 old_graph=read_resource(BASE,idx[(0x02D5DF13,0,fnv('ElanvrOFB0350Munchie'))]);states=inspect(old_graph);clip_keys={};clips=[]
 for phase in PHASES:
  assert FNV32.hash(phase)in states,phase
  plays=states[FNV32.hash(phase)]['plays'];assert len(plays)==1 and plays[0]['actor']==FNV32.hash('robot')
  key=(0x6B20C4F3,0,plays[0]['instance']);raw=read_resource(BASE,idx[key]);resource=ClipResource();resource.read(io.BytesIO(raw));name='a2o_elanvrOFB03522_Munchie_'+phase
  payload=shifted_payload(raw,height,name)
  # Rebuild only the wrapper; copy every other packed curve byte unchanged.
  resource.clip.write=lambda stream:stream.write(payload)
  stream=io.BytesIO();resource.write(stream);p=out/(phase+'.clip');p.write_bytes(stream.getvalue());new=fnv(name);add((0x6B20C4F3,0,new),p);clip_keys[key[2]]=new;clips.append(dict(phase=phase,original_key=list(key),original_sha256=hashlib.sha256(raw).hexdigest(),key=[0x6B20C4F3,0,new],file=str(p)))
 old_graph=read_resource(BASE,idx[(0x02D5DF13,0,fnv('ElanvrOFB0350Munchie'))]);graph=bytearray(old_graph);struct.pack_into('<Q',graph,20,fnv(GRAPH));changed=[]
 for off,size in rcol_chunks(old_graph):
  tag=old_graph[off:off+4]
  if tag==b'S_SM':struct.pack_into('<I',graph,off+8,FNV32.hash(GRAPH))
  elif tag==b'Play':
   key=struct.unpack_from('<Q',old_graph,off+8)[0];assert key in clip_keys;struct.pack_into('<Q',graph,off+8,clip_keys[key]);changed.append(key)
 assert set(changed)==set(clip_keys);p=out/(GRAPH+'.jazz');p.write_bytes(graph);add((0x02D5DF13,0,fnv(GRAPH)),p)
 r=subprocess.run([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),str(p)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip())
 manifest=dict(status='PASS',base=str(BASE),base_sha256=BASE_HASH,recipe=17,graph=GRAPH,rig=RIG,bone=BONE,height=height,original_bind_body_height=bind_y,original_flight_body_height=flight_y,original_bones=old_count,resources=rows,clips=clips,original_graph_sha256=hashlib.sha256(old_graph).hexdigest(),native_game_executed=False,sources={str(Path(__file__).relative_to(ROOT)):sha(__file__)})
 (S/'assets_manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf8');print('Private rig:',RIG,'height:',height,'resources:',len(rows))
if __name__=='__main__':main()
