"""Original repairer stop against the still-broken receiving pose; private Cancel state."""
from pathlib import Path
import sys,inspect as introspect,json,io,struct,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
import build_servo_repair_03530 as contact
import build_workbench_secondary_motion_0352 as primary
from build_animation_cycles_03531 import marker
from dbpf import read_index,read_resource
from clip_verify import read_clip
from s3py.animation import ClipResource,EventSACS
from build_business_animations import rcol_chunks
from verify_salon_priority_02810 import body_nodes,h
from package_mod import fnv
S=Path('D:/TS3_Modding_Build/OFB/servo_cancel_0_35_34');OUT=S/'assets';BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.33/Elanvr_OpenForBusiness_TS3.package');BASE_HASH='5c1def0b2f5d3a8e3fbabd211ef92011053eb7aaf888f7815ef86a526bfb650e'
def sha(raw):return hashlib.sha256(raw).hexdigest()
def event(raw,id):
 clip=ClipResource();clip.read(io.BytesIO(raw));c=read_clip(raw);assert not any(e.id==id for e in clip.event_table.events);e=EventSACS();e.id=id;e.name='OFBRepairReturn';e.time_code=max(0,(c['frames']-1)*c['dt']-.001);clip.event_table.events.append(e);stream=io.BytesIO();clip.event_table.write(stream);out=bytearray(raw);out.extend(bytes(-len(out)%4));off=len(out);out.extend(stream.getvalue());struct.pack_into('<I',out,24,off-24);assert read_clip(out)['curves']==c['curves'];return bytes(out)
def main():
 OUT.mkdir(exist_ok=True);assert sha(BASE.read_bytes())==BASE_HASH;idx={e[:3]:e for e in read_index(BASE)}
 scope=dict(contact.__dict__);scope.update(S=S,OUT=OUT)
 code=introspect.getsource(contact.main).split(' oldrows=')[0]+' return rows\n'
 code=code.replace('exec(pose,scope)',"pose=pose.replace('np.array([0.,0.,1.])','np.array([0.,0.,.7])');exec(pose,scope)")
 code=code.replace("'elanvrOFB0352_'","'elanvrOFB03534_'").replace("if kind!='ServoRepair' or role!='x':continue","if kind!='ServoRepair' or role!='x' or phase!='Stop':continue\n  peer='o2a-servo-repair-repairee-loop'")
 exec(code,scope);cancel,=scope['main']();p=OUT/cancel['file'];p.write_bytes(event(p.read_bytes(),marker('Cancel',0)));cancel.update(phase='Cancel',sha256=sha(p.read_bytes()),added=True);rows=[cancel]
 oldrows=json.loads((primary.OUT/'manifest.json').read_text())['resources'];oldgraph=next(r for r in oldrows if r['name']=='ElanvrOFB0352ServoRepair');by={r['name']:r for r in oldrows};states={s:{role:by[name]for role,name in clips.items()}for s,clips in oldgraph['states'].items()if s not in ['Enter','Exit']};states['Cancel']=dict(x=cancel,y=states['Loop']['y'],tool=states['Loop']['tool'])
 graphs=primary.graphs;graphs.OUT=OUT;graph=graphs.graph('ElanvrOFB0352ServoRepair',states,['tool','x','y']);p=OUT/graph['file'];raw=bytearray(p.read_bytes());roles={i:struct.unpack_from('<I',raw,o+8)[0]for i,(o,n)in enumerate(rcol_chunks(raw))if raw[o:o+4]==b'S_AD'}
 for node in body_nodes(raw):
  flags=node['flags']|0x8000;flags&=~0x80
  if node['role_hash']in [h('x'),h('y')]:flags&=~4
  struct.pack_into('<I',raw,node['absolute_offset'],flags)
 p.write_bytes(raw);graph.update(sha256=sha(raw),added=False,previous_sha256=sha(read_resource(BASE,idx[graph['type'],graph['group'],graph['instance']])));rows.append(graph)
 from verify_trade_synchronization import inspect
 power=inspect(read_resource(BASE,idx[0x02d5df13,0,fnv('ElanvrOFB0350Servo')]));from s3py.helpers import FNV32
 key=0x6b20c4f3,0,power[FNV32.hash('LoopBroken')]['plays'][0]['instance'];before=read_resource(BASE,idx[key]);oldclip=read_clip(before)
 name='a_elanvrOFB03534_broken_return_x';name=name.ljust(len(oldclip['name']),'_');assert len(name)==len(oldclip['name']);needle=oldclip['name'].encode();assert before.count(needle)==1;renamed=before.replace(needle,name.encode());assert read_clip(renamed)['curves']==oldclip['curves'];after=event(renamed,59990);file=name+'.clip';(OUT/file).write_bytes(after);ready=dict(type=key[0],group=0,instance=ClipResource.create_key(name).i,name=name,file=file,sha256=sha(after),added=True,marker=59990,source_instance=key[2]);rows.append(ready)
 powerrows=json.loads((Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/servo_motion/manifest.json')).read_text())['resources'];pg=next(r for r in powerrows if r['name']=='ElanvrOFB0350Servo');pb={r['name']:r for r in powerrows};ps={state:{role:pb[clip]for role,clip in clips.items()}for state,clips in pg['states'].items()if state not in ['Enter','Exit']};ps['LoopBroken']={'x':ready};carrier=graphs.graph('ElanvrOFB03534ServoReturn',ps,['x']);p=OUT/carrier['file'];raw=bytearray(p.read_bytes())
 from build_servo_off_03510 import patch
 # Apply the same sustained looping-state contract as the accepted power graph.
 for n in body_nodes(raw):struct.pack_into("<I",raw,n["absolute_offset"],n["flags"]|0x8000)
 raw,_=patch(bytes(raw));raw=bytearray(raw)
 for n in body_nodes(raw):struct.pack_into('<I',raw,n['absolute_offset'],n['flags']&~4)
 p.write_bytes(raw);carrier.update(sha256=sha(raw),added=True);rows.append(carrier)
 (S/'assets_manifest.json').write_text(json.dumps(dict(version='0.35.34',base=str(BASE),base_sha256=BASE_HASH,resources=rows,native_game_executed=False),indent=2)+'\n');print('Original stop/broken peer; Cancel state; isolated high-priority return graph and pose marker')
if __name__=='__main__':main()
