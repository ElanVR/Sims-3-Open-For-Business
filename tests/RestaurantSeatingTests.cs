using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Objects.CookingObjects;using Sims3.Gameplay.Objects.Counters;using Sims3.SimIFace;using Sims3.Gameplay.ObjectComponents;
class RestaurantSeatingTests
{
 static int checks;static void Check(bool b,string why){checks++;if(!b)throw new Exception(why);}
 static void Main(){
  foreach(bool publicRestaurant in new[]{false,true}){
   W.Reset();RestaurantParty p=W.Party(1);p.Business.PublicRestaurant=publicRestaurant;var a=W.Table(2,false);var b=W.Table(3,false);Check(RestaurantFlow.Reserve(W.Session,p),"reserve initial private/public table");var d=p.Diners[0];var guest=d.Sim;
   Check(p.Table==a.Table&&p.SeatHolds.Count==2&&a.Seats[0].Chair.IsActorUsingMe(guest)&&a.Seats[1].Chair.IsActorUsingMe(guest),"whole dining table booked in native use list");
   Check(!W.CanSit(new Sim(),a.Seats[1].Chair)&&W.CanSit(guest,d.Chair),"unrelated native Sit rejected, assigned diner allowed");
   Check(W.Occupant(d.Chair)==null,"booking never fabricates a physically seated Sim");
   RestaurantSeating.Hold(p);RestaurantSeating.Hold(p);Check(d.Chair.ActorsUsingMe.Count==1,"load/refresh does not add duplicate references");
   var order=new GameObject();var tray=new GameObject();d.Plate=order;d.Prepared=d.Ordered=true;d.Price=88;p.Tray=tray;p.BatchReady=true;var outsider=new Sim();W.Sit(outsider,a.Seats[1].Chair);
   Check(!RestaurantSeating.Refresh(W.Session,p)&&p.Table==b.Table,"loaded outsider conflict relocates group to free table");
   Check(d.Plate==order&&p.Tray==tray&&d.Ordered&&d.Prepared&&d.Price==88&&p.BatchReady&&!d.Served,"relocation retains exact prepared food and price, never charges early");
   Check(a.Seats[1].Chair.IsActorUsingMe(outsider)&&W.Occupant(a.Seats[1].Chair)==outsider&&!a.Seats[1].Chair.IsActorUsingMe(guest),"outsider posture and native usage preserved");
   Check(b.Seats[0].Chair.IsActorUsingMe(guest)&&b.Seats[1].Chair.IsActorUsingMe(guest),"new table physically protected");
   var assigned=d.Chair;W.Sit(guest,assigned);Check(assigned.ActorsUsingMe.Count==2,"native sitting adds its own reference");RestaurantSeating.Release(p);Check(assigned.ActorsUsingMe.Count==1&&assigned.IsActorUsingMe(guest)&&W.Occupant(assigned)==guest,"release removes only mod reference, leaving actual seated posture");Check(!b.Seats[1].Chair.IsActorUsingMe(guest)&&p.SeatHolds.Count==0,"spare chair freed exactly once");
   RestaurantSeating.Release(p);Check(assigned.ActorsUsingMe.Count==1,"release is idempotent");
  }
  W.Reset();var party=W.Party(1);var bar=W.Table(2,true);Check(RestaurantFlow.Reserve(W.Session,party),"bar reservation");Check(party.SeatHolds.Count==1&&!bar.Seats[1].Chair.IsActorUsingMe(party.Diners[0].Sim),"bar does not reserve adjacent customer's stool");
  W.Reset();party=W.Party(1);var table=W.Table(2,false);RestaurantFlow.Reserve(W.Session,party);W.Sit(new Sim(),table.Seats[1].Chair);W.Busy=true;Check(!RestaurantSeating.Refresh(W.Session,party)&&party.Table==table.Table&&!party.RecoveryInvalid,"do not relocate during active native service");Bootstrap.Now+=21;RestaurantSeating.Refresh(W.Session,party);Check(party.RecoveryInvalid&&!party.Diners[0].Served&&!party.Receipt.Completed,"blocked native interaction has finite recovery budget, no invented food/payment");
  W.Reset();party=W.Party(1);table=W.Table(2,false);RestaurantFlow.Reserve(W.Session,party);W.Sit(new Sim(),table.Seats[1].Chair);RestaurantSeating.Refresh(W.Session,party);Bootstrap.Now+=10;W.Unsit(table.Seats[1].Chair);Check(RestaurantSeating.Refresh(W.Session,party)&&party.SeatBlockedAt==0&&!party.RecoveryInvalid,"temporary conflict clears without cancelling order");
  W.Reset();party=W.Party(1);table=W.Table(2,false);var spare=W.Table(3,false);RestaurantFlow.Reserve(W.Session,party);GameObject foreignPlate=new GameObject();table.Table.Items[party.Diners[0].FoodSlot]=foreignPlate;Check(!RestaurantSeating.Refresh(W.Session,party)&&party.Table==spare.Table&&table.Table.GetContainedObject((Slot)20)==foreignPlate,"foreign dish slot relocates without deleting another Sim's food");
  W.Reset();party=W.Party(1);table=W.Table(2,false);RestaurantFlow.Reserve(W.Session,party);var sim=party.Diners[0].Sim;var chair=party.Diners[0].Chair;chair.ActorsUsingMe.Clear();RestaurantSeating.Hold(party);Check(chair.IsActorUsingMe(sim)&&chair.ActorsUsingMe.Count==1,"native reset cleared hold is reacquired");W.Sit(sim,chair);chair.ActorsUsingMe.Remove(sim);RestaurantSeating.Release(party);Check(chair.ActorsUsingMe.Count==1,"release preserves lone native sitting reference after reset");
  W.Reset();party=W.Party(1);table=W.Table(2,false);RestaurantFlow.Reserve(W.Session,party);chair=party.Diners[0].Chair;RestaurantSeating.Stop();Check(chair.ActorsUsingMe.Count==0&&party.SeatHolds.Count==0,"world stop balances all mod chair references");
  W.Reset();party=W.Party(1);table=W.Table(2,false);RestaurantFlow.Reserve(W.Session,party);chair=party.Diners[0].Chair;party.ReservationReleased=true;RestaurantSeating.Hold(party);Check(chair.ActorsUsingMe.Count==0,"released party cannot keep furniture booked");
  W.Reset();party=W.Party(1);table=W.Table(2,false);RestaurantFlow.Reserve(W.Session,party);var diner=party.Diners[0];W.Sit(diner.Sim,diner.Chair);var server=new Sim{Position=new Vector3(3,0,0)};
  Check(RestaurantService.RouteToDiner(server,diner)&&server.Position.x>.5f&&Math.Abs(server.Position.z)<.31f,"server stands beside customer outside forward table footprint");Check(server.Plans==1&&server.Routes==1,"nearest valid side chosen once");
  server=new Sim{Position=new Vector3(3,0,0),BlockRight=true};Check(RestaurantService.RouteToDiner(server,diner)&&server.Position.x<-.5f&&server.Plans==2&&server.Routes==1,"blocked first side uses valid opposite route without executing failed route");
  server=new Sim{BlockBoth=true};Check(!RestaurantService.RouteToDiner(server,diner)&&server.Plans==2&&server.Routes==0,"both sides blocked reports refusal and never teleports");
  W.Unsit(diner.Chair);server=new Sim();Check(!RestaurantService.RouteToDiner(server,diner)&&server.Plans==0,"unseated customer cannot acknowledge service route");
  W.Reset();party=W.Party(1);table=W.Table(2,false);RestaurantFlow.Reserve(W.Session,party);party.Diners[0].Served=true;W.Sit(new Sim(),table.Seats[1].Chair);RestaurantSeating.Refresh(W.Session,party);Bootstrap.Now+=25;Check(RestaurantSeating.Refresh(W.Session,party)&&!party.RecoveryInvalid,"outsider at spare seat cannot cancel already delivered food");
  W.Reset();party=W.Party(1);table=W.Table(2,false);spare=W.Table(3,false);RestaurantFlow.Reserve(W.Session,party);var otherParty=W.Party(1);RestaurantFlow.Reserve(W.Session,otherParty);RestaurantSeating.Release(party);Check(otherParty.Diners[0].Chair.IsActorUsingMe(otherParty.Diners[0].Sim)&&otherParty.SeatHolds.Count==3,"releasing one party leaves other table booking intact");
  // 0.40.8 (user 24/12/2026): a table with an empty chair place (2 chairs of 4) must still be cleared.
  W.Reset();table=W.Table(4,false);var places=((Sims3.Gameplay.Objects.TableObject)table.Table).FoodSlotPairs;table.Table.Items.Remove(places[0].ChairSlot);table.Table.Items.Remove(places[2].ChairSlot);
  Check(!RestaurantPlateClearing.SeatedAt(table.Table),"table with missing chairs and nobody seated reports empty without failing");
  W.Sit(new Sim(),table.Seats[3].Chair);Check(RestaurantPlateClearing.SeatedAt(table.Table),"diner found past the empty chair places");
  W.Unsit(table.Seats[3].Chair);Check(!RestaurantPlateClearing.SeatedAt(table.Table),"table empty again once the diner stands up");
  foreach(SlotPair place in places)table.Table.Items.Remove(place.ChairSlot);places[1]=null;Check(!RestaurantPlateClearing.SeatedAt(table.Table)&&!RestaurantPlateClearing.SeatedAt(new GameObject()),"no chairs, null place or non-table never fails");
  // 0.40.9: a free chair nobody can walk to.
  W.Reset();party=W.Party(1);table=W.Table(2,false);RestaurantFlow.Reserve(W.Session,party);chair=party.Diners[0].Chair;party.Diners[0].Ordered=true;
  RestaurantSeating.SeatResult(party.Diners[0],false);RestaurantSeating.SeatResult(party.Diners[0],false);Check(RestaurantSeating.Refresh(W.Session,party)&&party.Diners[0].Chair==chair,"two refusals keep the chair");
  RestaurantSeating.SeatResult(party.Diners[0],false);W.OtherAction=true;Check(RestaurantSeating.Refresh(W.Session,party)&&party.Diners[0].Chair==chair,"never moves while another restaurant step runs");
  W.OtherAction=false;Check(!RestaurantSeating.Refresh(W.Session,party)&&party.Diners[0].Chair!=chair&&party.Table==table.Table&&party.Diners[0].Ordered,"third refusal moves to the free chair of the table, order kept");
  Check(RestaurantSeating.Avoided(party,chair)&&!RestaurantSeating.Avoided(W.Party(1),chair),"only this group avoids the chair");
  Bootstrap.Now+=61;Check(!RestaurantSeating.Avoided(party,chair),"the chair is usable again later");
  W.Reset();party=W.Party(1);table=W.Table(1,false);RestaurantFlow.Reserve(W.Session,party);chair=party.Diners[0].Chair;for(int n=0;n<5;n++)RestaurantSeating.SeatResult(party.Diners[0],false);
  Check(RestaurantSeating.Refresh(W.Session,party)&&party.Diners[0].Chair==chair&&!party.RecoveryInvalid,"without other seats keeps trying, order not cancelled");
  spare=W.Table(1,false);Bootstrap.Now+=6;party.Diners[0].Served=true;Check(RestaurantSeating.Refresh(W.Session,party)&&party.Diners[0].Chair==chair,"served food is never left behind");
  party.Diners[0].Served=false;Check(!RestaurantSeating.Refresh(W.Session,party)&&party.Table==spare.Table,"moves when a table appears");
  RestaurantSeating.SeatResult(party.Diners[0],true);Check(!RestaurantSeating.Avoided(party,chair),"sitting down clears the refusals");
  Console.WriteLine("Restaurant native seating/recovery/routing production PASS; checks="+checks+"; native_game_executed=false");
 }
}
static class W
{
 public static BusinessSession Session;public static List<RestaurantTableInfo> Tables=new List<RestaurantTableInfo>();public static bool Busy,OtherAction;
 public static void Reset(){Market.Sessions.Clear();Tables.Clear();Sim.All.Clear();Busy=OtherAction=false;Bootstrap.Now=100;Session=new BusinessSession();Market.Sessions.Add(Session);}
 public static RestaurantParty Party(int count){var p=new RestaurantParty{Business=new BusinessData()};for(int n=0;n<count;n++){var sim=new Sim();p.Diners.Add(new RestaurantDiner{SimId=sim.Id});}Session.DiningParties.Add(p);return p;}
 public static RestaurantTableInfo Table(int count,bool bar){var t=new RestaurantTableInfo{Table=bar?(GameObject)new Counter():new TableObject(),Island=bar};var pairs=new List<SlotPair>();for(int n=0;n<count;n++){var chair=new Chair{Parent=t.Table};Slot c=(Slot)(n+1),f=(Slot)(n+20);t.Table.Items[c]=chair;pairs.Add(new SlotPair{ChairSlot=c,FoodSlot=f});t.Seats.Add(new RestaurantSeatInfo{Chair=chair,FoodSlot=f});}((Sims3.Gameplay.Objects.TableObject)t.Table).FoodSlotPairs=pairs.ToArray();Tables.Add(t);return t;}
 public static Sim Occupant(GameObject c){return c is Chair?((SitData)((Chair)c).PartComponent.PartDataList[1]).ContainedSim:null;}
 public static void Sit(Sim sim,GameObject c){((SitData)((Chair)c).PartComponent.PartDataList[1]).ContainedSim=sim;sim.Posture.Container=c;c.AddToUseList(sim);}
 public static void Unsit(GameObject c){Sim sim=Occupant(c);if(sim!=null){((SitData)((Chair)c).PartComponent.PartDataList[1]).ContainedSim=null;sim.Posture.Container=null;c.RemoveFromUseList(sim);}}
 public static bool CanSit(Sim s,GameObject c){return c.ActorsUsingMe.Count==0||c.IsActorUsingMe(s);}
}
namespace Sims3.SimIFace
{
 [AttributeUsage(AttributeTargets.Class)]public class PersistableAttribute:Attribute{}
 public struct ObjectGuid{public ulong Value;public ObjectGuid(ulong v){Value=v;}public override string ToString(){return Value.ToString();}}
 public struct Slot{int v;public static explicit operator Slot(int n){return new Slot{v=n};}public override int GetHashCode(){return v;}}
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public static Vector3 UnitY=new Vector3(0,1,0);public static Vector3 operator+(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}public static Vector3 operator*(Vector3 a,float b){return new Vector3(a.x*b,a.y*b,a.z*b);}public float LengthSqr(){return x*x+y*y+z*z;}public float Length(){return (float)Math.Sqrt(LengthSqr());}public void Normalize(){float n=Length();x/=n;y/=n;z/=n;}public static Vector3 CrossProduct(Vector3 a,Vector3 b){return new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);}}
 public class RouteResult{public bool Success=true;public bool Succeeded(){return Success;}}public class Route{Sim actor;public RouteResult PlanResult=new RouteResult();public Vector3 Destination;public Route(Sim sim){actor=sim;}public void PlanToPointRadialRange(Vector3 point,float min,float max){actor.Plans++;Destination=point;PlanResult.Success=!actor.BlockBoth&&!(actor.BlockRight&&point.x>0);}}
}
namespace Sims3.Gameplay.Abstracts{public class GameObject{static ulong id;public ObjectGuid ObjectId=new ObjectGuid(++id);public GameObject Parent;public bool HasBeenDestroyed;public Dictionary<Slot,GameObject> Items=new Dictionary<Slot,GameObject>();public List<Sim> ActorsUsingMe=new List<Sim>();public GameObject GetContainedObject(Slot s){GameObject v;Items.TryGetValue(s,out v);return v;}public bool IsActorUsingMe(Sim sim){return ActorsUsingMe.Contains(sim);}public void AddToUseList(Sim sim){ActorsUsingMe.Add(sim);}public void RemoveFromUseList(Sim sim){ActorsUsingMe.Remove(sim);}}}
namespace Sims3.Gameplay.ActorSystems{public class Posture{public GameObject Container;}public static class SittingHelpers{public static Sims3.Gameplay.Interfaces.ISittable CastToSittable(GameObject c){if(c==null)throw new NullReferenceException("native CastToSittable(null)");return c as Sims3.Gameplay.Interfaces.ISittable;}}}
namespace Sims3.Gameplay.ObjectComponents{public class PartData{}public class SitData:PartData{public Sim ContainedSim;}public class PartComponent{public Dictionary<int,PartData> PartDataList=new Dictionary<int,PartData>();}}
namespace Sims3.Gameplay.Interfaces{public interface ISittable{Sims3.Gameplay.ObjectComponents.PartComponent PartComponent{get;}}}
namespace Sims3.Gameplay.Objects.CookingObjects{public class SlotPair{public Slot ChairSlot,FoodSlot;}public interface IEatingSurface{SlotPair[] FoodSlotPairs{get;}}}
namespace Sims3.Gameplay.Objects{public class TableObject:GameObject,IEatingSurface{public SlotPair[] FoodSlotPairs{get;set;}}}
namespace Sims3.Gameplay.Objects.Counters{public class Counter:Sims3.Gameplay.Objects.TableObject{}}
public class TableObject:Sims3.Gameplay.Objects.TableObject{}
public class Chair:GameObject,Sims3.Gameplay.Interfaces.ISittable{public Sims3.Gameplay.ObjectComponents.PartComponent PartComponent{get;private set;}public Chair(){PartComponent=new Sims3.Gameplay.ObjectComponents.PartComponent();PartComponent.PartDataList[1]=new Sims3.Gameplay.ObjectComponents.SitData();}}
namespace Sims3.Gameplay.Actors{public class Sim:GameObject{public static Dictionary<ulong,Sim> All=new Dictionary<ulong,Sim>();public ulong Id;public Posture Posture=new Posture();public Vector3 Position,ForwardVector=new Vector3(0,0,1);public int Plans,Routes;public bool BlockRight,BlockBoth;public Sim(){Id=ObjectId.Value;All[Id]=this;}public Route CreateRoute(){return new Route(this);}public bool DoRoute(Route r){Routes++;Position=r.Destination;return r.PlanResult.Succeeded();}public void SetForward(Vector3 f){ForwardVector=f;}}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public Sim CreatedSim;public static SimDescription Find(ulong id){Sim sim;return Sim.All.TryGetValue(id,out sim)?new SimDescription{CreatedSim=sim}:null;}}}
namespace Sims3.Gameplay.Interactions{public class InteractionInstance{}}
namespace Elanvr.OpenForBusiness
{
 public class BusinessSession{public object Lot;public List<RestaurantParty> DiningParties=new List<RestaurantParty>();}
 public static class Market{public static List<BusinessSession> Sessions=new List<BusinessSession>();}
 public static class Bootstrap{public static double Now;}
 public static class RestaurantDiagnostics{public static void Event(RestaurantParty p,string s,RestaurantDiner d){}public static void Fault(RestaurantParty p,string a,string s){}}
 public static class RestaurantDiningSocials{public static int Cancelled;public static void Cancel(RestaurantParty p){Cancelled++;}public static void Stop(){}public static bool IsParticipant(RestaurantParty p,Sims3.Gameplay.Actors.Sim s){return false;}}public static class RestaurantPeers{public static bool HasPending(RestaurantParty p){return W.Busy;}}
 public static partial class RestaurantFlow{public static bool HasActiveAction(RestaurantParty p){return W.Busy;}public static bool OnlyHostActive(RestaurantParty p){return !W.OtherAction;}public static RestaurantParty Find(Sim s){return W.Session.DiningParties[0];}}
 public class RestaurantSeatInfo{public GameObject Chair;public Slot FoodSlot;}public class RestaurantTableInfo{public GameObject Table;public bool Island,Occupied;public List<RestaurantSeatInfo> Seats=new List<RestaurantSeatInfo>();}
 public static class RestaurantNative{public static bool IsSeated(RestaurantDiner d){return d.Sim.Posture.Container==d.Chair;}public static void FinishWait(RestaurantParty p,Sim sim){}public static List<RestaurantTableInfo> FindTables(object lot){var result=new List<RestaurantTableInfo>();foreach(var table in W.Tables){var t=new RestaurantTableInfo{Table=table.Table,Island=table.Island};foreach(var seat in table.Seats){bool used=W.Occupant(seat.Chair)!=null||table.Table.GetContainedObject(seat.FoodSlot)!=null;t.Occupied|=used;if(!used)t.Seats.Add(seat);}if(t.Seats.Count>0)result.Add(t);}return result;}}
}
