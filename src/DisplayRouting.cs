using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.SimIFace.RouteDestinations;
namespace Elanvr.OpenForBusiness
{
 public static class DisplayRouting
 {
  public static CarDisplay Platform(GameObject obj){if(obj==null)return null;CarDisplay p=obj.Parent as CarDisplay;if(p!=null)return p;StockData s=Registry.StockFor(obj);p=s==null?null:s.Parent as CarDisplay;return p!=null&&!p.HasBeenDestroyed&&p.GetContainedObject(Slot.ContainmentSlot_0)==obj?p:null;}
  public static Route Plan(Sim sim,GameObject obj)
  {
   CarDisplay p=Platform(obj);if(sim==null||p==null||p.HasBeenDestroyed||sim.LotCurrent!=p.LotCurrent)return null;
   // A 4.5m platform plus the Sim's clearance. Both selection and execution
   // use this floor-level annulus, rather than an elevated vehicle origin.
   Route route=sim.CreateRoute();route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride,false);
   RadialRangeDestination d=new RadialRangeDestination();d.mTargetObject=p;d.mCenterPoint=p.PositionOnFloor;d.mfMinRadius=5f;d.mfMaxRadius=6f;d.mFacingPreference=RouteOrientationPreference.TowardsObject;
   route.AddDestination(d);return route.Plan().Succeeded()?route:null;
  }
  public static bool Accessible(Sim sim,GameObject obj){return Plan(sim,obj)!=null;}
  public static bool RouteTo(Sim sim,GameObject obj){Route route=Plan(sim,obj);return route!=null&&sim.DoRoute(route);}
 }
}
