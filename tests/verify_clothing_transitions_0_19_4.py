"""Independent binary check of the three missing finite-scene blends."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools'),str(B/'tests')]
from dbpf import read_index,read_resource
from verify_animation_transitions import verify_graph
from verify_trade_synchronization import inspect
O=B/'local_ts3_clothing_transitions_0_19_4'
def main():
 baseline=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.19.3/Elanvr_OpenForBusiness_TS3.package');m=json.loads((O/'manifest.json').read_text(encoding='utf8'))
 assert hashlib.sha256(baseline.read_bytes()).hexdigest()==m['baseline_sha256']
 old={e[:3]:read_resource(baseline,e)for e in read_index(baseline)};clips={k[2]:v for k,v in old.items()if k[0]==0x6b20c4f3};nodes=0
 assert {r['file']for r in m['resources']}=={'ElanvrOFBClothingMirror.jazz','ElanvrOFBClothingReturn.jazz','ElanvrOFBClothingReturnChild.jazz'}
 for r in m['resources']:
  key=r['type'],r['group'],r['instance'];raw=(O/r['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==r['sha256'];nodes+=verify_graph(old[key],raw,clips)[0]
  before=inspect(old[key]);after=inspect(raw);assert before.keys()==after.keys()
  for state in before:
   assert before[state]['flags']==after[state]['flags']and before[state]['roots']==after[state]['roots']
   for a,b in zip(before[state]['plays'],after[state]['plays']):assert {k:v for k,v in a.items()if k!='flags'}=={k:v for k,v in b.items()if k!='flags'}
 deps=['s3pi.Interfaces','s3pi.Helpers','s3pi.Settings','System.Custom','s3pi.GenericRCOLResource'];exe=B/'build/object_tools/ClothingTransitionJazzCheck.exe'
 p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/reference:System.Core.dll','/out:'+str(exe)]+['/reference:'+str(B/'build/object_tools'/(n+'.dll'))for n in deps]+[str(B/'tools/TradeJazzCheck.cs'),str(B/'research/customer_audit/JazzResource.cs')],capture_output=True,text=True)
 assert p.returncode==0,p.stdout+p.stderr
 parsed=subprocess.run([str(exe)]+[str(O/r['file'])for r in m['resources']],capture_output=True,text=True);assert parsed.returncode==0,parsed.stdout+parsed.stderr
 result=dict(status='PASS',graphs=3,play_nodes=nodes,clips_changed=0,events_changed=0,actor_bindings_changed=0,independent_reader=parsed.stdout.strip(),native_game_executed=False)
 (B/'build/clothing_transitions_0_19_4_audit.json').write_text(json.dumps(result,indent=2),encoding='utf8');print(json.dumps(result))
if __name__=='__main__':main()
