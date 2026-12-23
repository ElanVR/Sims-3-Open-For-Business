// These adapters keep the pre-0.17 controller regression suite on its actual
// persisted version-zero branch. New batch code has a separate real-method suite.
using System;
namespace Elanvr.OpenForBusiness{
 public static class RestaurantSeating{public static void Hold(RestaurantParty p){}public static void Release(RestaurantParty p){}public static bool Refresh(BusinessSession s,RestaurantParty p){return true;}public static void Stop(){}}
 public static class RestaurantCourses{public static int Due(RestaurantDiner d)
  {if(d==null||d.Removed||d.Receipt.Completed)return 0;return (int)Math.Min(Int32.MaxValue,(long)d.CarriedBill+(d.Served&&!d.Complimentary?d.Price:0));}
public static bool Tick(BusinessSession s,RestaurantParty p){return false;}}
 public static class RestaurantScene{public static bool Available{get{return false;}}public static void Stop(){}}
 public static class RestaurantService{public static bool Handles(RestaurantParty p){return p!=null&&p.ServiceVersion>0;}public static bool Tick(BusinessSession s,RestaurantParty p){return false;}public static bool Complete(RestaurantParty p,RestaurantTask t,bool ok){return false;}public static void Recover(RestaurantParty p){}public static void DiscardTray(RestaurantParty p){}}
 public static class RestaurantDiningSocials{public static int Cancelled;public static void Cancel(RestaurantParty p){Cancelled++;}public static void Stop(){}public static bool IsParticipant(RestaurantParty p,Sims3.Gameplay.Actors.Sim s){return false;}}public static class RestaurantPeers{public static bool Greet(RestaurantParty p,RestaurantDiner d,Sims3.Gameplay.Actors.Sim host){return RestaurantNative.QueueReception(host,p.Podium,p,d,RestaurantTask.Greet);}public static bool Tip(RestaurantParty p,RestaurantDiner d,Sims3.Gameplay.Actors.Sim waiter){return false;}public static bool Reserved(ulong id){return false;}public static bool HasPending(RestaurantParty p){return RestaurantFlow.HasTask(p,RestaurantFlow.Member(p,p.LeaderId),RestaurantTask.Greet);}public static bool Tips(BusinessSession s,RestaurantParty p){return false;}public static void Cancel(RestaurantParty p){}public static void Stop(){}public static int CatchCalls;public static StaffJob LastCatchRole;public static bool Catch(RestaurantParty p,RestaurantDiner d,Sims3.Gameplay.Actors.Sim sim,StaffJob role){CatchCalls++;LastCatchRole=role;return false;}}
 public static class RestaurantSocialEvents{public static void Ate(RestaurantParty p,RestaurantDiner d){}}
}
