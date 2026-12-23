using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.RouteDestinations;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.Register;
namespace Sims3.SimIFace {
 public struct Vector3 {public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}}
 public enum RouteOrientationPreference {TowardsObject}
 public struct RoutePlanResult {public bool ok;public ulong mBlockerObjectId;public int mBlockerType;public bool Succeeded(){return ok;}}
 public class Route {
  public enum RouteOption {DoLineOfSightCheckUserOverride}
  public RadialRangeDestination Destination;public PointDestination Point;public bool LineOfSight;public bool Success;
  public void AddDestination(RadialRangeDestination d){Destination=d;}
  public void AddDestination(PointDestination d){Point=d;}
  public void SetOption(RouteOption o,bool value){LineOfSight=value;}
  public RoutePlanResult Plan(){return new RoutePlanResult{ok=Success};}
 }
}
namespace Sims3.SimIFace.RouteDestinations {
 public class PointDestination {public Vector3 mPoint,mFacingDirection;}
 public class RadialRangeDestination {public object mTargetObject;public Vector3 mCenterPoint,mConeVector;public float mfConeAngle,mfMinRadius,mfMaxRadius;public RouteOrientationPreference mFacingPreference;public float[] ScoreFunctionWeights=new float[10];}
}
namespace Sims3.Gameplay.Actors {
  public class Sim {public Vector3 Position,ForwardVector;public object LotCurrent;public Queue<bool> Plans=new Queue<bool>();public List<Route> Created=new List<Route>();public int Executed;public bool RouteExecution=true;
  public Route CreateRoute(){Route r=new Route{Success=Plans.Dequeue()};Created.Add(r);return r;}
  public bool DoRoute(Route r){if(!r.Success)throw new Exception("executed invalid plan");Executed++;return RouteExecution;}
 }
}
namespace Sims3.Gameplay.Objects.Counters {public class Counter {public Vector3 Position,ForwardVector;}}
namespace Sims3.Gameplay.Objects.Register {public class ShoppingRegister {public object Parent,LotCurrent;public bool HasBeenDestroyed;public ulong ObjectId;}}
namespace Elanvr.OpenForBusiness {public static class Bootstrap {public static int Failures;public static void Trace(string t){Failures++;}}}
class RegisterRoutingTests {
 static int checks;static void Check(bool v,string s){if(!v)throw new Exception(s);checks++;}
 static bool Near(float a,float b){return Math.Abs(a-b)<0.0001f;}
 static void Main(){
  Vector3 center=new Vector3(100,50,200);
  foreach(Vector3 offset in new Vector3[]{new Vector3(0,0,1),new Vector3(1,0,0),new Vector3(0,0,-1),new Vector3(-1,0,0),new Vector3(1,0,1)}){
   Vector3 dir=RegisterRouting.CustomerDirection(center,new Vector3(center.x+offset.x,51,center.z+offset.z),new Vector3(0,0,1));
   Check(dir.x*offset.x+dir.z*offset.z<0,"customer stays opposite cashier at every counter rotation");
   Check(Near(dir.y,0)&&Near(dir.x*dir.x+dir.z*dir.z,1),"horizontal normalized direction ignores height");
  }
  Vector3 fallback=RegisterRouting.CustomerDirection(center,center,new Vector3(1,3,0));Check(Near(fallback.x,-1)&&Near(fallback.y,0),"degenerate cashier position uses counter orientation");
  Vector3 safe=RegisterRouting.CustomerDirection(center,center,new Vector3(0,0,0));Check(Near(safe.z,1),"zero vectors cannot produce NaN");
  object lot=new object();Counter c=new Counter{Position=center,ForwardVector=new Vector3(0,0,1)};
  ShoppingRegister r=new ShoppingRegister{Parent=c,LotCurrent=lot};Sim cashier=new Sim{LotCurrent=lot,Position=new Vector3(100,50,200.655f),ForwardVector=new Vector3(0,0,-1)};
  Sim shopper=new Sim();shopper.Plans.Enqueue(true);
  Check(RegisterRouting.RouteCustomer(shopper,cashier,r),"reachable primary approach executes");
  PointDestination d=shopper.Created[0].Point;
  Check(Near(d.mPoint.y,50),"route anchored to floor-height counter, not raised register");
  Check(Near(d.mPoint.z,199.125f)&&Near(d.mFacingDirection.z,1),"original TS2 slot separation and opposite facing preserved");
  Check(shopper.Created[0].LineOfSight&&shopper.Created[0].Destination==null,"exact native point replaces broad radial checkout cone");
  Check(shopper.Executed==1&&shopper.Created.Count==1,"no duplicate movement for valid primary route");
  shopper=new Sim();shopper.Plans.Enqueue(true);Check(RegisterRouting.RouteQueuedCustomer(shopper,r,0),"queue remains routable while cashier is absent");
  Check(Near(shopper.Created[0].Point.mPoint.z,d.mPoint.z)&&Near(shopper.Created[0].Point.mFacingDirection.z,d.mFacingDirection.z),"absent-cashier queue uses the same calibrated checkout frame as the native working slot");
  shopper=new Sim();shopper.Plans.Enqueue(false);
  Check(!RegisterRouting.RouteCustomer(shopper,cashier,r)&&shopper.Executed==0&&Bootstrap.Failures==1&&shopper.Created.Count==1,"blocked original checkout spot fails without a distant fallback or forced movement");
  shopper=new Sim{RouteExecution=false};shopper.Plans.Enqueue(true);
  Check(!RegisterRouting.RouteCustomer(shopper,cashier,r)&&shopper.Created.Count==1,"cancelled or dynamically blocked movement does not restart another route");
  r.Parent=null;Check(!RegisterRouting.RouteCustomer(shopper,cashier,r),"unplaced register rejected");
  r.Parent=c;r.HasBeenDestroyed=true;Check(!RegisterRouting.RouteCustomer(shopper,cashier,r),"deleted register rejected");
  r.HasBeenDestroyed=false;cashier.LotCurrent=new object();Check(!RegisterRouting.RouteCustomer(shopper,cashier,r),"departed cashier rejected");
  cashier.LotCurrent=lot;shopper=new Sim();shopper.Plans.Enqueue(false);shopper.Plans.Enqueue(true);Check(RegisterRouting.RouteQueuedCustomer(shopper,r,3,cashier.Position),"line bends around an obstructed straight queue");Check(shopper.Executed==1&&shopper.Created.Count==2,"only successful curved plan executes");
  Vector3 left=RegisterRouting.QueuePoint(center,new Vector3(0,0,-1),3,1),right=RegisterRouting.QueuePoint(center,new Vector3(0,0,-1),3,2);Check(Near(left.x-center.x,center.x-right.x)&&Near(left.z,right.z)&&Near(left.y,center.y),"left and right fallback lines preserve FIFO spacing and floor height");
  shopper=new Sim();shopper.Plans.Enqueue(false);Check(!RegisterRouting.RouteQueuedCustomer(shopper,r,0,cashier.Position)&&shopper.Created.Count==1,"front of queue does not bend away from payment position");
  shopper=new Sim();shopper.Plans.Enqueue(true);Check(RegisterRouting.RouteQueuedCustomer(shopper,r,0,cashier.Position),"queue head reaches exact payment spot");
  Check(Near(shopper.Created[0].Point.mPoint.z,d.mPoint.z)&&Near(shopper.Created[0].Point.mPoint.x,d.mPoint.x),"queue head and checkout destination coincide");
  Vector3 head=new Vector3(7,4,8);Check(Near(RegisterRouting.QueuePoint(head,new Vector3(0,0,-1),0,0).z,8),"head no longer carries an extra 1.5 metre queue offset");
  for(int i=0;i<8;i++){
   double a=i*Math.PI/4;Vector3 forward=new Vector3((float)Math.Sin(a),0,(float)Math.Cos(a));
   Vector3 till=new Vector3(center.x+forward.x*.655f,70,center.z+forward.z*.655f);
   Vector3 axis=RegisterRouting.PairDirection(center,till,new Vector3(-forward.x,8,-forward.z),forward);
   Vector3 buyer=RegisterRouting.CheckoutPoint(center,till,axis);float dx=buyer.x-till.x,dz=buyer.z-till.z;
   Check(Math.Abs(Math.Sqrt(dx*dx+dz*dz)-1.53)<.00003,"source actor separation survives every counter rotation");
   Check(Near(buyer.y,center.y)&&axis.x*forward.x+axis.z*forward.z<-.999f,"actor axis faces across counter and uses floor height");
  }
  Vector3 lateralCashier=new Vector3(100.3f,50,200.655f);Vector3 aligned=RegisterRouting.PairDirection(center,lateralCashier,new Vector3(0,0,-1),c.ForwardVector);
  Vector3 lateralBuyer=RegisterRouting.CheckoutPoint(center,lateralCashier,aligned);
  Check(Near(lateralBuyer.x,lateralCashier.x),"lateral containment slot preserves shared actor axis instead of facing counter origin diagonally");
  Console.WriteLine(checks+" register approach assertions passed (production routing with planner doubles; no game simulation)");
 }
}
