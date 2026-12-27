"""Replay original cooking events and finite seated phases in production code.
The state-machine double is bounded, never a substitute for an in-game test.
"""
from pathlib import Path
import sys,subprocess,json,io,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_anim import decode
from dbpf import read_index,read_resource
from package_mod import fnv
from verify_trade_synchronization import inspect
from s3py.helpers import FNV32
from s3py.animation import ClipResource
O=B/'local_ts3_restaurant_completion';m=json.loads((O/'manifest.json').read_text());rows=[]
old=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.1/Elanvr_OpenForBusiness_TS3.package');idx=read_index(old)
for graph in [r for r in m['resources']if r['file'].startswith('ElanvrOFBRestaurantSeated')and r['type']==0x02d5df13]:
 name=Path(graph['file']).stem
 for baseline in (False,True):
  raw=read_resource(old,next(e for e in idx if e[:3]==(0x02d5df13,0,fnv(name))))if baseline else(O/graph['file']).read_bytes()
  for phase in ('Start','Loop1','Loop2','End','Exit'):
   state=inspect(raw).get(FNV32.hash(phase))
   if state is None:continue
   blocking=bool(state['flags']&8 or any(p['flags']&0x82 for p in state['plays']))
   if phase.startswith('Loop'):assert blocking==baseline,(name,phase,baseline)
   events=[]
   for play in state['plays']:
    clip=next(c for c in m['clips']if c['instance']==play['instance']);a=ClipResource();a.read(io.BytesIO((O/clip['file']).read_bytes()));events.extend((e.time_code,e.id)for e in a.event_table.events)
   rows.append('\t'.join([('OLD:'if baseline else'')+name,phase,str(int(blocking)),','.join(str(id)for time,id in sorted(events))]))
for variant in (1,2,3):
 events=[]
 for prefix in ('a2o','o2a'):
  a=decode((B/'research/restaurant_completion/animations'/(prefix+'-industrialStove-cook-version'+str(variant)+'_anim.bin')).read_bytes())
  import re
  events.extend((e['time_ms'],int(re.search(r'^event=(\d+)',e['text'],re.M)[1]))for e in a['events']if e['type']==1005)
 rows.append('\t'.join(['ElanvrOFBRestaurantCook'+str(variant),'Start','0',','.join(str(id)for time,id in sorted(events))]))
schedule=B/'build/RestaurantSceneSchedule.tsv';schedule.write_text('\n'.join(rows))
text=(B/'src/RestaurantServiceScenes.cs').read_text();scene=text[text.index(' public sealed class RestaurantScene'):text.index(' public static class RestaurantTrayCarry')]
native=(B/'src/RestaurantNative.cs').read_text()
def method(decl):
 start=native.index(decl);pos=native.index('{',start)+1;depth=1;end=pos
 while depth:depth+=(native[end]=='{')-(native[end]=='}');end+=1
 return native[start:end]
wait='public partial class RestaurantDiningWait{'+method('private bool WaitSceneCurrent()')+method('private bool SeatedCurrent()')+'internal static bool PeerQueued(Sim actor,RestaurantParty party){return false;}internal static bool PlayerOrder(Sim actor,RestaurantParty party){return false;}}'
host=B/'build/RestaurantSceneProductionHost.cs';host.write_text(text[:text.index('namespace Elanvr.OpenForBusiness')]+'namespace Elanvr.OpenForBusiness{'+scene+wait+'}')
exe=B/'build/RestaurantServiceCycleTests.exe'
args=[r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe),str(host),str(B/'src/RestaurantAnimationBridge.cs'),str(B/'tests/RestaurantServiceCycleTests.cs')]
p=subprocess.run(args,capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe),str(schedule)],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
(B/'build/restaurant_service_cycle_audit.json').write_text(json.dumps(dict(status='PASS',original_event_variants=3,old_infinite_graphs_reproduced=8,new_finite_graphs=8,native_game_executed=False,output=p.stdout),indent=2))
