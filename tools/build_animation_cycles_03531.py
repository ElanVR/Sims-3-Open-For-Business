"""Add terminal body markers and held poses to isolated workshop/Servo graphs."""
from pathlib import Path
import sys,inspect,io,json,struct,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
from dbpf import read_index,read_resource
from clip_verify import read_clip
from build_business_animations import rcol_chunks
from s3py.animation import ClipResource,EventSACS
from package_mod import fnv
import build_servo_repair_03530 as repair
import build_workbench_secondary_motion_0352 as secondary
S=Path('D:/TS3_Modding_Build/OFB/animation_cycles_0_35_31');OUT=S/'assets';BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.30/Elanvr_OpenForBusiness_TS3.package')
def marker(phase,role=0):
 phase=phase[:-1]if phase.endswith('2')else phase;h=17
 for c in phase:h=(h*31+ord(c))&0xffffffff
 return 50000+(h%997)*2+role
def sha(b):return hashlib.sha256(b).hexdigest()
def main():
 OUT.mkdir(exist_ok=True)
 # Reuse exactly the accepted conversion with the closer, same-heading frame.
 scope=dict(repair.__dict__);code=inspect.getsource(repair.main).replace('exec(pose,scope)',"pose=pose.replace('np.array([0.,0.,1.])','np.array([0.,0.,.7])');exec(pose,scope)");scope['S']=S;scope['OUT']=OUT;exec(code,scope);scope['main']()
 aligned=json.loads((S/'assets_manifest.json').read_text())['resources'];extra={(r['type'],r['group'],r['instance']):((OUT/r['file']).read_bytes(),r['phase'],0)for r in aligned}
 primary=secondary.OUT
 oldrows=json.loads((primary/'manifest.json').read_text())['resources'];phases={}
 for r in oldrows:
  if r.get('kind')=='ServoRepair'and r.get('role')=='y':phases[r['type'],r['group'],r['instance']]=(r['phase'],1)
  if r.get('kind')=='ServoFault'and r.get('role')=='x':phases[r['type'],r['group'],r['instance']]=(r['phase'],0)
 workshop=json.loads((Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/animations/manifest.json')).read_text())['resources']
 for r in workshop:
  if r['type']==0x6b20c4f3 and r.get('kind')in ['Toys','Flowers','Robotics']and not r.get('prop')and r.get('name','').startswith('a_elanvrOFB0350_'):phases[r['type'],r['group'],r['instance']]=(r['phase'],0)
 idx={e[:3]:e for e in read_index(BASE)};resources=[]
 for key,(phase,role)in phases.items():extra[key]=(read_resource(BASE,idx[key]),phase,role)
 for key,(raw,phase,role)in extra.items():
  decoded=read_clip(raw);clip=ClipResource();clip.read(io.BytesIO(raw));id=marker(phase,role);assert not any(e.id==id for e in clip.event_table.events)
  event=EventSACS();event.id=id;event.time_code=max(0,(decoded['frames']-1)*decoded['dt']-.001);event.name='OFBBodyEnd';clip.event_table.events.append(event);stream=io.BytesIO();clip.event_table.write(stream);fixed=bytearray(raw);fixed.extend(bytes(-len(fixed)%4));event_offset=len(fixed);fixed.extend(stream.getvalue());struct.pack_into("<I",fixed,24,event_offset-24);fixed=bytes(fixed);reread=ClipResource();reread.read(io.BytesIO(fixed));assert len(reread.event_table.events)==len(clip.event_table.events);assert read_clip(fixed)['curves']==decoded['curves'],'marker changed skeletal curves'
  file=decoded['name']+'.clip';(OUT/file).write_bytes(fixed);resources.append(dict(type=key[0],group=key[1],instance=key[2],name=decoded['name'],file=file,sha256=sha(fixed),previous_sha256=sha(read_resource(BASE,idx[key])),marker=id,phase=phase,role=role,frames=decoded['frames'],end_seconds=event.time_code,alignment_changed=key in {(r['type'],r['group'],r['instance'])for r in aligned}))
 graphs=['ElanvrOFB0352ServoRepair','ElanvrOFB0352ServoFault',*['ElanvrOFBWorkbench'+s for s in ['Toys','Flowers','Robotics']]]
 for name in graphs:
  key=0x02d5df13,0,fnv(name);raw=read_resource(BASE,idx[key]);data=bytearray(raw);count=0
  for off,size in rcol_chunks(data):
   if data[off:off+4]==b'Play':flags=struct.unpack_from('<I',data,off+92)[0];struct.pack_into('<I',data,off+92,(flags|0x8000)&~0x80);count+=1
  file=name+'.jazz';(OUT/file).write_bytes(data);resources.append(dict(type=key[0],group=0,instance=key[2],name=name,file=file,sha256=sha(data),previous_sha256=sha(raw),held_play_nodes=count))
 assert len(phases)==43 and len(extra)==46 and len(resources)==51,(len(phases),len(extra),len(resources))
 (S/'assets_manifest.json').write_text(json.dumps(dict(version='0.35.31',base=str(BASE),resources=resources,native_game_executed=False),indent=2)+'\n',encoding='utf8');print('51 existing resources patched; body curves preserved except 3 repaired contact clips')
if __name__=='__main__':main()
