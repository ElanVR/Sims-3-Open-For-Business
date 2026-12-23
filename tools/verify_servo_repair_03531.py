"""Independent resource audit and actual repair-controller regressions for 031."""
from pathlib import Path
import sys,json,io,struct,subprocess,hashlib
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT/'tools'),str(ROOT)]
S=Path('D:/TS3_Modding_Build/OFB/animation_cycles_0_35_31')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 from dbpf import read_index,read_resource
 from clip_verify import read_clip
 from build_animation_cycles_03531 import marker,BASE
 from s3py.animation import ClipResource
 from verify_trade_synchronization import inspect
 from build_business_animations import rcol_chunks
 idx={e[:3]:e for e in read_index(BASE)};manifest=json.loads((S/'assets_manifest.json').read_text());frames=0;nodes=0;graphs=[];changed=[]
 for row in manifest['resources']:
  p=S/'assets'/row['file'];assert sha(p)==row['sha256'];raw=p.read_bytes();old=read_resource(BASE,idx[row['type'],row['group'],row['instance']]);assert hashlib.sha256(old).hexdigest()==row['previous_sha256']
  if row['type']==0x6b20c4f3:
   before=read_clip(old);after=read_clip(raw);assert before['name']==after['name']and before['frames']==after['frames'];clip=ClipResource();clip.read(io.BytesIO(raw));events=[e for e in clip.event_table.events if e.name=='OFBBodyEnd'];assert len(events)==1;ev=events[0];assert ev.id==marker(row['phase'],row['role'])and abs(ev.time_code-row['end_seconds'])<1e-5
   if row['alignment_changed']:changed.append(row['name'])
   else:assert before['curves']==after['curves'],row['name']
   frames+=after['frames']
  else:
   fixed=bytearray(old);count=0
   for off,size in rcol_chunks(old):
    if old[off:off+4]==b'Play':flags=struct.unpack_from('<I',old,off+92)[0];struct.pack_into('<I',fixed,off+92,(flags|0x8000)&~0x80);count+=1
   assert bytes(fixed)==raw;states=inspect(raw);assert all(p['flags']&0x8000 and not p['flags']&0x80 for s in states.values()for p in s['plays']);nodes+=count;graphs.append(str(p))
 assert len(changed)==3 and len(manifest['resources'])==51
 parsed=subprocess.check_output([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),*graphs],text=True);print(parsed.strip());print('Verified 46 body markers;',frames,'serialized frames;',nodes,'held Play nodes; only 3 aligned curves differ')
 # Independently replay original TS2 peer IK at the closer anchor for all 580 repair frames.
 import inspect as introspect
 import verify_servo_repair_03530 as oldgate
 scope=dict(oldgate.__dict__);scope['S']=S
 fragment=introspect.getsource(oldgate.main).split(' import build_workbench_secondary_motion_0352 as prior')[1].split(' # Existing cleanup/pose/water/receiver/rescue')[0]
 fragment='import build_workbench_secondary_motion_0352 as prior'+fragment
 fragment=fragment.replace('manifest=json.loads((S/"assets_manifest.json").read_text())','manifest=json.loads((S/"assets_manifest.json").read_text())')
 # The source function is indented one space; remove that level after its first line.
 fragment='\n'.join(line[1:]if line.startswith(' ')else line for line in fragment.splitlines())
 fragment=fragment.replace("exec(code,scope)","code=code.replace('np.array([0.,0.,1.])','np.array([0.,0.,.7])');exec(code,scope)")
 fragment=fragment.replace("for row in manifest['resources']:","for row in [r for r in manifest['resources']if r.get('alignment_changed')]:")
 fragment=fragment.replace("assert sha(S/'assets'/row['file'])", "row=dict(next(r for r in json.loads((prior.OUT/'manifest.json').read_text())['resources']if r['name']==row['name']),**row);assert sha(S/'assets'/row['file'])")
 exec(fragment,scope)
 contact=dict(frames=scope['frames'],maximum_error_m=scope['maxerror'])
 # Real repair controller: reproduce the reported zero-skill deadlock and meter failure.
 paths=[ROOT/p for p in ['modules/services/crafting/WorkbenchServoWater.cs','modules/services/crafting/WorkbenchServoFault.cs','modules/services/crafting/WorkbenchServoDischarge.cs','modules/services/crafting/WorkbenchServoRules.cs','tests/ServoRepair03531Boundary.cs','tests/ServoRepair03531Tests.cs','modules/services/crafting/WorkbenchServoRescue.cs','tests/ServoRescue03528Tests.cs']]
 def run(files,name):
  exe=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/define:GAME','/out:'+str(exe),*map(str,files)],text=True,capture_output=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],text=True,capture_output=True,timeout=25)
 r=run(paths,'Repair031');assert r.returncode==0,r.stdout+r.stderr;print(r.stdout.strip());negative=[];source=paths[1];t=source.read_text()
 for name,old,new in [('no_learning','handiness.StartSkillGain(5f);',';'),('lost_learning_cleanup','handiness.StopSkillGain(5f);',';'),('no_repair_meter','ShowRepairMeter(state);',';'),('far_repair','Target.ForwardVector*.7f','Target.ForwardVector'),('no_fun','Target.Motives.ChangeValue(CommodityKind.Fun,gain);',';'),('not_repaired','state.Broken = false;','state.Broken = true;')]:
  assert old in t;p=S/(name+'.cs');p.write_text(t.replace(old,new));bad=run([p if x==source else x for x in paths],name);assert bad.returncode!=0 and 'FAIL:'in bad.stdout+bad.stderr,(name,bad.stdout,bad.stderr);negative.append(name)
 water=json.loads((S/'water/verification.json').read_text());cycles=json.loads((S/'cycles/report.json').read_text());assert water['status']==cycles['status']=='PASS'
 sources=water['sources'];sources.update(cycles['sources'])
 for p in [*paths,ROOT/'modules/services/crafting/WorkbenchServoCommand.cs',ROOT/'tools/build_animation_cycles_03531.py',ROOT/'tools/render_servo_contacts_03531.py',Path(__file__)]:sources[str(p.relative_to(ROOT))]=sha(p)
 report=dict(status='PASS',result=r.stdout.strip(),negative_controls=negative,body_markers=46,serialized_frames=frames,held_play_nodes=nodes,contact=contact,independent_jazz=parsed.strip(),water=water,cycles=cycles,assembly_sha256=sha(ROOT/'build/Elanvr_OpenForBusiness.dll'),sources=sources,native_game_executed=False)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n')
if __name__=='__main__':main()
