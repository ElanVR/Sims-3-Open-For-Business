"""Check genuine inactive loops, original endpoint continuity and actual controller."""
from pathlib import Path
import sys,json,subprocess,struct
ROOT=Path(__file__).resolve().parents[1];sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import numpy as np
from build_servo_off_03510 import STAGE,BASE,HASH,KEY,sha,patch
from dbpf import read_index,read_resource
from clip_verify import read_clip
from research_workbenches_0350 import O
def main():
 m=json.loads((STAGE/'assets_manifest.json').read_text());assert sha(BASE)==HASH;idx={e[:3]:e for e in read_index(BASE)};row,=m['resources'];raw=Path(row['file']).read_bytes();old=read_resource(BASE,idx[KEY]);expected,changes=patch(old);assert raw==expected and sha(row['file'])==row['sha256'];checks=0
 for change in changes:
  assert struct.unpack_from('<I',raw,change['state_offset'])[0]&8
  flags=struct.unpack_from('<I',raw,change['play_offset'])[0];assert flags&0x8082==0x8082;assert not struct.unpack_from('<I',old,change['play_offset'])[0]&2;checks+=3
  clip=read_clip(read_resource(BASE,idx[0x6b20c4f3,0,change['clip']]));assert clip['frames']==2
  for values in clip['curves'].values():assert all(v==values[0][1] for _,v in values);checks+=1
 pose=read_clip(read_resource(BASE,idx[0x6b20c4f3,0,next(c['clip'] for c in changes if c['state']=='LoopOff')]))
 rows=json.loads((O/'servo_motion/manifest.json').read_text())['resources'];errors={}
 for name,at in [('a-servo-powerOff',-1),('a-servo-powerOn',0)]:
  r=next(r for r in rows if r.get('source')==name);clip=read_clip(read_resource(BASE,idx[r['type'],r['group'],r['instance']]));diff=[]
  for key,values in pose['curves'].items():
   a=np.array(values[0][1]);b=np.array(clip['curves'][key][at][1]);diff.append(min(np.max(abs(a-b)),np.max(abs(a+b))) if len(a)==4 else np.max(abs(a-b)))
  errors[name]=float(max(diff));assert errors[name]<.01;checks+=1
 out=STAGE/'tests';out.mkdir(exist_ok=True);source=ROOT/'modules/services/crafting/WorkbenchServoCommand.cs';test=ROOT/'tests/ServoOff03510Tests.cs'
 def run(path,name):
  exe=out/(name+'.exe');subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(path),str(test)],check=True);return subprocess.run([str(exe)],capture_output=True,text=True,timeout=15)
 result=run(source,'Production');assert result.returncode==0,result.stdout+result.stderr
 negative=run(Path('D:/TS3_Modding_Build/OFB/servo_activation_0_35_9/checkpoint/sources/modules/services/crafting/WorkbenchServoCommand.cs'),'Previous');assert negative.returncode!=0 and 'FAIL:' in negative.stdout+negative.stderr
 jazz=subprocess.check_output([str(ROOT/'build/object_tools/TradeJazzCheck.exe'),row['file']],text=True)
 paths=[Path(__file__),ROOT/'tools/build_servo_off_03510.py',test,source,ROOT/'modules/core/lifecycle/Bootstrap.cs']
 report=dict(status='PASS',version='0.35.10',resources=1,resource_checks=checks,controller_result=result.stdout.strip(),endpoint_errors=errors,independent_jazz_reader=jazz.strip(),previous_controller_rejected=True,previous_finite_graph_rejected=True,native_game_executed=False,original_video_available=False,sources={str(p.relative_to(ROOT)):sha(p) for p in paths})
 (STAGE/'verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8');print(result.stdout.strip());print(jazz.strip());print(checks,'resource and pose checks PASS')
if __name__=='__main__':main()
