"""Verify bounded resource changes and the compiled failure paths from the log."""
from pathlib import Path
import sys,json,io,struct,subprocess
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
from build_runtime_0358 import STAGE,BASE,HASH,sha
from build_business_animations import rcol_chunks
from native_animation_slots import read_slots
from s3py.animation.rig import SkeletonRig
from s3py.helpers import FNV32
from research_workbenches_0350 import dump
from dbpf import read_index,read_resource
def main():
 m=json.loads((STAGE/'assets_manifest.json').read_text());assert sha(BASE)==HASH;idx={e[:3]:e for e in read_index(BASE)};checks=0;out=STAGE/'tests';out.mkdir(exist_ok=True)
 for r in m['resources']:
  assert sha(r['file'])==r['sha256'];raw=Path(r['file']).read_bytes();old=Path(r['previous_file']).read_bytes();assert old==read_resource(BASE,idx[tuple(r[k] for k in ['type','group','instance'])]);checks+=2
  if r['repair']=='hold_last_pose':
   replay=bytearray(old);negative=False
   for off,size in rcol_chunks(raw):
    if raw[off:off+4]==b'Play':
     flags=struct.unpack_from('<I',old,off+92)[0];negative|=not bool(flags&0x8000);struct.pack_into('<I',replay,off+92,flags|0x8000);assert struct.unpack_from('<I',raw,off+92)[0]&0x8000;checks+=1
   assert negative and raw==replay;checks+=2
  elif r['file'].endswith('.rig'):
   rig=SkeletonRig();rig.read(io.BytesIO(raw));alias=next(b for b in rig.bones if b.name=='ContainmentSlot_11');assert alias.parent.name=='slot_robotcraftingstation_2';checks+=1
  elif r['file'].endswith('.rslt'):
   a={x['name']:x for x in read_slots(raw)};b={x['name']:x for x in read_slots(old)}
   for key in a:
    if key!=FNV32.hash('ContainmentSlot_11'):assert (a[key]['matrix']==b[key]['matrix']).all();checks+=1
 exe=out/'RuntimeProbe.exe';cmd=['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(ROOT/'tests/WorkbenchRuntime0358Probe.cs')];subprocess.run(cmd,check=True)
 result=subprocess.run([str(exe),str(ROOT/'build/Elanvr_OpenForBusiness.dll'),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert result.returncode==0,result.stdout+result.stderr;print(result.stdout)
 # The original controller is expected to fail the exact logged Dispose rule.
 script=read_resource(BASE,next(e for e in idx.values() if e[0]==0x073faa07));blocks=struct.unpack_from('<H',script,69)[0];old=out/'Previous.dll';old.write_bytes(script[71+8*blocks:]);negative=subprocess.run([str(exe),str(old),str((ROOT/'local_refs').resolve())],capture_output=True,text=True);assert negative.returncode!=0 and 'Dispose must never yield' in negative.stdout+negative.stderr
 source=ROOT/'modules/services/crafting/WorkbenchObjects.cs';assert 'AddComponent<WorkbenchRobotRouting>(new object[0])' in source.read_text();assert 'new object[]{this}' not in source.read_text()
 scene=ROOT/'modules/services/crafting/WorkbenchRemoteScene.cs';assert 'Sim.ContainmentSlots.LeftHand' in scene.read_text() and 'Sim.ContainmentSlots.RightHand' not in scene.read_text()
 sources=['tools/build_runtime_0358.py','tools/verify_runtime_0358.py','tests/WorkbenchRuntime0358Probe.cs',*['modules/services/crafting/'+p+'.cs' for p in ['WorkbenchObjects','WorkbenchPlay','WorkbenchOriginalToyScene','WorkbenchServoCommand','WorkbenchServoCreation','WorkbenchRemoteScene']]]
 dump(STAGE/'verification.json',dict(status='PASS',resources=len(m['resources']),checks=checks,compiled_boundary=result.stdout.strip(),previous_dll_rejected=True,native_game_executed=False,sources={n:sha(ROOT/n) for n in sources}));print('Runtime assets PASS:',checks)
if __name__=='__main__':main()
