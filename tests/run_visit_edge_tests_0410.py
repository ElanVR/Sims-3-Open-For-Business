"""0.40.10: a customer whose route steps over the edge of the lot keeps the visit. Production VisitLifecycle.cs, simulated game types."""
import subprocess,sys
from pathlib import Path
B=Path(__file__).resolve().parents[1];O=B/'build';O.mkdir(exist_ok=True)
stubs=(B/'tests/VisitLifecycleTests0311.cs').read_text(encoding='utf8');stubs=stubs[:stubs.index(' static void Main(')if ' static void Main('in stubs else stubs.index(' static int Main(')]
for a,b in(('public static void Trace(string text){}','public static double Now;public static void Trace(string text){}'),('public bool ArrivalAttempted,','public double Started;public bool ArrivalAttempted,'),('public class Sim{','public class Sim:Sims3.Gameplay.Abstracts.GameObject{public object Posture;'),('public Lot LotCurrent,LotHome;','public new Lot LotCurrent;public Lot LotHome;')):
 assert stubs.count(a)==1,a;stubs=stubs.replace(a,b)
main=''' static Sims3.Gameplay.Abstracts.GameObject Shelf(Lot lot){return new Sims3.Gameplay.Abstracts.GameObject{LotCurrent=lot};}
 static void Case(object target,bool recovering,bool kept,string why){Reset();Visit.Phase=VisitPhase.Browsing;Sim.CurrentInteraction=target==null?null:new OurAction{Target=target};
  Check(VisitLifecycle.Prune(Session,Visit,recovering)&&Session.Customers.Contains(Visit)==kept,why);}
 static void Main(){
  Case(Shelf(null),false,false,"unknown lot");Lot other=new Lot();Case(Shelf(other),false,false,"an action on another lot does not keep the visit");Case(null,false,false,"a customer who walks away is dropped");
  Reset();Visit.Phase=VisitPhase.Browsing;Sim.CurrentInteraction=new OurAction{Target=Shelf(Session.Lot)};
  Check(VisitLifecycle.Prune(Session,Visit,false)&&Session.Customers.Contains(Visit),"a purchase whose route crosses the lot edge keeps the visit");
  Check(VisitLifecycle.Crossing(Session.Lot,Sim)&&!VisitLifecycle.Crossing(other,Sim)&&!VisitLifecycle.Crossing(null,Sim)&&!VisitLifecycle.Crossing(Session.Lot,null),"crossing");
  Check(VisitLifecycle.Prune(Session,Visit,true)&&!Session.Customers.Contains(Visit),"a restored visit off the lot is still dropped");
  Console.WriteLine("PASS "+Checks+" lot edge checks");
 }
}
namespace Elanvr.OpenForBusiness{public partial class BusinessSession{public void Remove(VisitData v,bool home){Customers.Remove(v);}private void QueueTravel(Sim s){}}}
namespace Sims3.Gameplay.Objects.Vehicles{public class SittingInVehicle{}public class LeaderGoHereWith:Sims3.Gameplay.Interactions.InteractionInstance{}}
namespace Sims3.Gameplay.Core{public static class Terrain{public class GoHere:Sims3.Gameplay.Interactions.InteractionInstance{}}}
'''
src=O/'VisitEdgeTests0410.cs';src.write_text(stubs+main,encoding='utf8');exe=O/'VisitEdgeTests0410.exe'
try:
 p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe','/nologo','/out:'+str(exe),str(src),str(B/'src/VisitLifecycle.cs')],capture_output=True,text=True,errors='replace')
 if p.returncode:sys.exit(p.stdout[-3000:])
 r=subprocess.run([str(exe)],capture_output=True,text=True,errors='replace');print((r.stdout+r.stderr)[-1500:]);sys.exit(r.returncode)
finally:
 for f in(src,exe):f.unlink(missing_ok=True)
