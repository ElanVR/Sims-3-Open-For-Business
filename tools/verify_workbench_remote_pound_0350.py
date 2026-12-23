"""Actual broken-remote batch lifecycle under hostile native boundaries."""
import hashlib,json,subprocess,struct
from research_workbenches_0350 import B,O,dump
from ts2_reader import Package,BHAV,disassemble

def main():
 out=O/'tests/remote_pound';out.mkdir(parents=True,exist_ok=True);source=B/'modules/services/crafting/WorkbenchRemotePound.cs';bounds=[B/'tests/WorkbenchRobotRepair0350Boundary.cs',B/'tests/WorkbenchRemotePound0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 for pack in['EP3','EP9']:
  original=json.loads((O/'research/original'/(pack+'_logic.json')).read_text(encoding='utf8'))
  for group in['7F4A54F6','7F7A90F3','7F60F6CF','7FF275F8']:
   assert next(r['values'][5]for r in original['resources']if r['group']==group and r['instance']=='1000'and'values'in r)==50
  package=Package(original['package']);entry=next(e for e in package.entries if e[:3]==(BHAV,0x7fd46cd0,0x529));nodes=disassemble(package.read(entry))['nodes'];caps=[]
  for node in nodes:
   raw=bytes.fromhex(node['operands'])
   if node['opcode']==2 and raw[5:8]==bytes([11,25,7]):caps.append(struct.unpack_from('<H',raw,2)[0])
  assert caps==[20],(pack,caps)
 rows=json.loads((O/'remote_pound_motion/manifest.json').read_text(encoding='utf8'))['resources'];edges=[]
 for row in rows:
  for start,ends in row.get('transitions',{}).items():edges.extend(row['name']+':'+start+':'+end for end in ends)
 contract=out/'edges.txt';contract.write_text('\n'.join(edges),encoding='ascii')
 def run(p,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/out:'+str(exe),str(p),*map(str,bounds)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe),str(contract)],capture_output=True,text=True,timeout=20)
 r=run(source,'Pound');assert r.returncode==0,r.stdout+r.stderr;result=r.stdout.strip();print(result);negative=[]
 for name,old,new in[
  ('single_attempt','n<20','n<1'),
  ('wrong_threshold','GetInt(0,99)<50','GetInt(0,99)<=50'),
  ('duplicate_attempt','l.AttemptEnabled&&!l.Attempted&&Live(l)','l.AttemptEnabled&&Live(l)'),
  ('wrong_child_graph','actor.SimDescription.Child?','false?'),
  ('same_state_timeout','n%2==0?"Loop":"Loop2"','"Loop"'),
  ('foreign_world','l.Generation==Bootstrap.Generation&&',''),
  ('wrong_hand','l.Remote.ParentToSlot(l.Actor,Sim.ContainmentSlots.LeftHand)','l.Remote.ParentToSlot(l.Actor,Sim.ContainmentSlots.RightHand)'),
  ('remote_leak','remote.Destroy();',';'),
  ('steal_successor_bridge','ClothingAnimationHandoff.Forget(l.Actor,driver);','l.Actor.BridgeOrigin=null;'),
 ]:
  s=source.read_text(encoding='utf8');assert s.count(old)==1,(name,s.count(old));p=out/(name+'.cs');p.write_text(s.replace(old,new),encoding='utf8');r=run(p,name);assert r.returncode!=0 and 'FAIL:'in r.stdout+r.stderr,'Survived: '+name;negative.append(name)
 dump(O/'tests/remote_pound_verification.json',dict(status='PASS',result=result,negative_controls=negative,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in[source]+bounds},native_game_executed=False,scope='Actual batch lease, left-hand event ownership, 20 retry cap, original off probability, cancellation/reset/cleanup. Native SACS/timing/render unverified; command and rover malfunction integration have separate production gates.'))
 print('Remote pound negative controls rejected:',len(negative))
if __name__=='__main__':main()
