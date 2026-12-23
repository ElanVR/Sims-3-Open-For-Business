using System;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.Register;
using Sims3.SimIFace;
using Sims3.SimIFace.RouteDestinations;

namespace Elanvr.OpenForBusiness
{
 public static class RegisterRouting
 {
  // Original cashRegister CRES route_n/route_s: +0.8745927/-0.6554073.
  // The pair's separation is invariant under counter/containment transforms.
  public const float CheckoutSeparation=1.53f;
  public const float NativeCashierDistance=.655f;
  // The cashier has already reached the surface's native working slot.
  // Use that physical side, not the independently rotatable register mesh.
  public static Vector3 CustomerDirection(Vector3 center,Vector3 cashier,Vector3 counterForward)
  {
   Vector3 direction=new Vector3(center.x-cashier.x,0,center.z-cashier.z);
   float length=(float)Math.Sqrt(direction.x*direction.x+direction.z*direction.z);
   if(length<0.1f){direction=new Vector3(-counterForward.x,0,-counterForward.z);length=(float)Math.Sqrt(direction.x*direction.x+direction.z*direction.z);}
   return length<0.01f?new Vector3(0,0,1):new Vector3(direction.x/length,0,direction.z/length);
  }
  public static bool RouteCustomer(Sim customer,Sim cashier,ShoppingRegister register)
  {
   Counter counter=register==null?null:register.Parent as Counter;
   if(customer==null||cashier==null||counter==null||register.HasBeenDestroyed||cashier.LotCurrent!=register.LotCurrent)return false;
   Vector3 center=counter.Position;
   Vector3 direction=PairDirection(center,cashier.Position,cashier.ForwardVector,counter.ForwardVector);
   Vector3 target=CheckoutPoint(center,cashier.Position,direction);
   Route route=customer.CreateRoute();
   PointDestination destination=new PointDestination();destination.mPoint=target;
   destination.mFacingDirection=new Vector3(-direction.x,0,-direction.z);route.AddDestination(destination);
   // PlanToMatrix uses this same native PointDestination/facing pair. A wide
   // radial cone admits positions that the original paired clips cannot reach.
   route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride,true);
   RoutePlanResult last=route.Plan();if(last.Succeeded())return customer.DoRoute(route);
   Bootstrap.Trace("Checkout route unavailable: register="+register.ObjectId+"; counter="+center+"; cashier="+cashier.Position+"; customer="+customer.Position+"; front="+direction+"; plan="+last+"; blocker="+last.mBlockerObjectId+"; blockerType="+last.mBlockerType);
   return false;
  }
  public static Vector3 PairDirection(Vector3 center,Vector3 cashier,Vector3 cashierForward,Vector3 counterForward)
  {
   float length=(float)Math.Sqrt(cashierForward.x*cashierForward.x+cashierForward.z*cashierForward.z);
   if(length<.01f)return CustomerDirection(center,cashier,counterForward);
   Vector3 direction=new Vector3(cashierForward.x/length,0,cashierForward.z/length);
   if(direction.x*(center.x-cashier.x)+direction.z*(center.z-cashier.z)<0)direction=new Vector3(-direction.x,0,-direction.z);
   return direction;
  }
  public static Vector3 CheckoutPoint(Vector3 center,Vector3 cashier,Vector3 direction)
  {return new Vector3(cashier.x+direction.x*CheckoutSeparation,center.y,cashier.z+direction.z*CheckoutSeparation);}
  public static bool RouteQueuedCustomer(Sim customer,ShoppingRegister register,int position)
  {
   Counter counter=register==null?null:register.Parent as Counter;if(customer==null||counter==null)return false;
   Vector3 direction=CustomerDirection(counter.Position,new Vector3(counter.Position.x+counter.ForwardVector.x,counter.Position.y,counter.Position.z+counter.ForwardVector.z),counter.ForwardVector);
   // With no cashier present, use the native counter working slot as the
   // virtual cashier frame; TS2's customer slot is relative to the register,
   // whose origin is now calibrated away from the counter center.
   Vector3 cashier=new Vector3(counter.Position.x-direction.x*NativeCashierDistance,counter.Position.y,counter.Position.z-direction.z*NativeCashierDistance);
   Vector3 head=CheckoutPoint(counter.Position,cashier,direction);
   return RouteQueueSpot(customer,register,position,direction,head);
  }
  public static bool RouteQueuedCustomer(Sim customer,ShoppingRegister register,int position,Vector3 cashier)
  {
   Counter counter=register==null?null:register.Parent as Counter;if(customer==null||counter==null)return false;
   Vector3 direction=PairDirection(counter.Position,cashier,new Vector3(-counter.ForwardVector.x,0,-counter.ForwardVector.z),counter.ForwardVector);
   return RouteQueueSpot(customer,register,position,direction,CheckoutPoint(counter.Position,cashier,direction));
  }
  private static bool RouteQueueSpot(Sim customer,ShoppingRegister register,int position,Vector3 direction,Vector3 head)
  {
   Counter counter=register.Parent as Counter;
   RoutePlanResult last=new RoutePlanResult();
   for(int bend=0;bend<3;bend++){
   Vector3 target=QueuePoint(head,direction,position,bend);
   Route route=customer.CreateRoute();
   if(position==0){PointDestination destination=new PointDestination();destination.mPoint=target;destination.mFacingDirection=new Vector3(-direction.x,0,-direction.z);route.AddDestination(destination);}
   else {RadialRangeDestination destination=new RadialRangeDestination();destination.mTargetObject=register;destination.mCenterPoint=target;destination.mfMinRadius=0;destination.mfMaxRadius=.2f;destination.mFacingPreference=RouteOrientationPreference.TowardsObject;route.AddDestination(destination);}
   route.SetOption(Route.RouteOption.DoLineOfSightCheckUserOverride,true);
   RoutePlanResult result=route.Plan();last=result;if(result.Succeeded())return customer.DoRoute(route);
   if(position==0)break;
   }Bootstrap.Trace("Queue route unavailable: register="+register.ObjectId+"; position="+position+"; customer="+customer.Position+"; plan="+last+"; blocker="+last.mBlockerObjectId+"; blockerType="+last.mBlockerType);return false;
  }
  public static Vector3 QueuePoint(Vector3 head,Vector3 direction,int position,int bend)
  {
   position=Math.Max(0,position);float straight=position*.8f,side=0;
   if(bend!=0&&position>0){straight=Math.Min(1,position)*.8f;side=Math.Max(0,position-1)*.8f*(bend==1?1:-1);}
   return new Vector3(head.x+direction.x*straight-direction.z*side,head.y,head.z+direction.z*straight+direction.x*side);
  }
 }
}
