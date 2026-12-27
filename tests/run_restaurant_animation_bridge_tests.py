"""Execute real scene wrappers and bridge ownership with a bounded native double."""
from pathlib import Path
import sys,subprocess,json,io
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from dbpf import read_index,read_resource
from package_mod import fnv
from verify_trade_synchronization import inspect
from s3py.helpers import FNV32
from s3py.animation import ClipResource
def method(text,decl):
 start=text.index(decl);end=text.index('{',start)+1;depth=1
 while depth:depth+=(text[end]=='{')-(text[end]=='}');end+=1
 return text[start:end]

def class_text(file,decl):
 text=(B/'src'/file).read_text();return method(text,decl)

def main():
 base=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.4/Elanvr_OpenForBusiness_TS3.package');ix={e[:3]:e for e in read_index(base)}
 rows=[];assets=B/'local_ts3_animation_transitions';manifest=json.loads((assets/'manifest.json').read_text())
 for r in manifest['resources']:
  if not r['file'].startswith('ElanvrOFBRestaurant'):continue
  for phase in ['Start','Begin','Read','End','Exit']:
   state=inspect((assets/r['file']).read_bytes()).get(FNV32.hash(phase))
   if state is None:continue
   events=[]
   for p in state['plays']:
    raw=read_resource(base,ix[0x6b20c4f3,0,p['instance']]);clip=ClipResource();clip.read(io.BytesIO(raw));events.extend((e.time_code,e.id)for e in clip.event_table.events)
   rows.append('\t'.join([Path(r['file']).stem,phase,'0',','.join(str(v)for t,v in sorted(events))]))
 schedule=B/'build/RestaurantAnimationBridgeSchedule.tsv';schedule.write_text('\n'.join(rows))
 classes=[class_text('RestaurantServiceScenes.cs',' public sealed class RestaurantScene'),class_text('RestaurantReception.cs',' internal sealed class RestaurantMenuScene'),class_text('RestaurantNative.cs',' internal sealed class RestaurantOrderScene')]
 host=B/'build/RestaurantAnimationBridgeHost.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay;using Sims3.Gameplay.Core;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{'+''.join(classes)+'}')
 # The shared fixture contains the real wait predicates used by the older
 # cycle suite, even though this executable selects its own main entry.
 native=(B/'src/RestaurantNative.cs').read_text();wait=B/'build/RestaurantAnimationWaitHost.cs';wait.write_text('using Sims3.Gameplay.Actors;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public partial class RestaurantDiningWait{'+method(native,'private bool WaitSceneCurrent()')+method(native,'private bool SeatedCurrent()')+'internal static bool PeerQueued(Sim actor,RestaurantParty party){return false;}internal static bool PlayerOrder(Sim actor,RestaurantParty party){return false;}}}')
 exe=B/'build/RestaurantAnimationBridgeTests.exe'
 args=[r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/main:RestaurantAnimationBridgeTests','/out:'+str(exe)]+[str(p)for p in[host,wait,B/'src/RestaurantAnimationBridge.cs',B/'tests/RestaurantServiceCycleTests.cs',B/'tests/RestaurantAnimationBridgeTests.cs']]
 p=subprocess.run(args,capture_output=True,text=True);print(p.stdout,p.stderr)
 if p.returncode:raise SystemExit(p.returncode)
 p=subprocess.run([str(exe),str(schedule)],capture_output=True,text=True);print(p.stdout,p.stderr)
 if p.returncode:raise SystemExit(p.returncode)
 (B/'build/restaurant_animation_bridge_audit.json').write_text(json.dumps(dict(status='PASS',output=p.stdout,native_game_executed=False),indent=2))
if __name__=='__main__':main()
