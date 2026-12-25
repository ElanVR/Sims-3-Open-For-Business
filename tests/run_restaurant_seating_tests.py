"""Run production native chair leases, table selection/recovery and serving routes.

Only world/seat/route boundaries are doubled; production order state, selection,
reservation ownership and reference balancing are executed unchanged.
"""
from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1]
def member(file,label):
 s=(B/'src'/file).read_text(encoding='utf8');a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
code='using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.SimIFace;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.ObjectComponents;using Sims3.Gameplay.Objects.CookingObjects;namespace Elanvr.OpenForBusiness{public static partial class RestaurantFlow{'
code+=''.join(member('RestaurantFlow.cs',s)for s in ['private static void Stage(','private static bool SeatReserved(','public static bool Reserve(','private static bool ReserveCore('])+'}public static class RestaurantService{'+member('RestaurantService.cs','public static bool RouteToDiner(')+'}public static class RestaurantPlateClearing{'+member('RestaurantNative.cs','private static bool SeatedAt(').replace('private static','public static',1)+'}}'
host=B/'build/RestaurantSeatingProductionHost.cs';host.write_text(code,encoding='utf8')
files=[host,B/'tests/RestaurantSeatingTests.cs']+[B/'src'/name for name in ['RestaurantSeating.cs','RestaurantModel.cs','RestaurantRules.cs','BusinessModel.cs','Transaction.cs']]
exe=B/'build/RestaurantSeatingTests.exe'
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe)]+[str(p)for p in files],capture_output=True,text=True);print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
(B/'build/restaurant_seating_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False,production_sha256={f:hashlib.sha256((B/'src'/f).read_bytes()).hexdigest()for f in ['RestaurantSeating.cs','RestaurantFlow.cs','RestaurantModel.cs','RestaurantService.cs','RestaurantNative.cs']}),indent=2),encoding='utf8')
raise SystemExit(p.returncode)
