using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.Counters;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;

namespace Elanvr.OpenForBusiness
{
 // One persisted controller per dining group. Native tasks acknowledge their
 // exact action instance; elapsed time can penalize a wait, never serve/pay it.
 public static class RestaurantFlow
 {
  private static readonly List<RestaurantAction> Actions=new List<RestaurantAction>();
  public static bool IsLive(RestaurantParty party)
  {BusinessSession session=party==null?null:Market.Session(party.Business,false);return Bootstrap.Ready&&party!=null&&party.Generation==Bootstrap.Generation&&!party.ReservationReleased&&party.Business!=null&&session!=null&&!session.SituationExited&&session.DiningParties.Contains(party)&&Registry.Data.Businesses.Contains(party.Business)&&Market.OwnsBusinessProperty(party.Business);}
  public static RestaurantDiner Member(RestaurantParty party,ulong id){if(party!=null)foreach(RestaurantDiner diner in party.Diners)if(diner.SimId==id&&!diner.Removed)return diner;return null;}
  public static RestaurantParty Find(Sim sim)
  {if(sim==null)return null;foreach(BusinessSession session in Market.Sessions)foreach(RestaurantParty party in session.DiningParties)if(!party.ReservationReleased&&Member(party,sim.SimDescription.SimDescriptionId)!=null)return party;return null;}
  public static RestaurantHostStand Podium(BusinessData b)
  {Lot lot=Registry.Lot(b);if(lot!=null)foreach(RestaurantHostStand stand in lot.GetObjects<RestaurantHostStand>())if(!stand.HasBeenDestroyed&&stand.InWorld)return stand;return null;}
  public static bool Setup(BusinessData b,out string missing)
  {
   missing="";Lot lot=Registry.Lot(b);if(lot==null){missing=global::Elanvr.OpenForBusiness.OFBLocalization.Text("El solar ya no existe.");return false;}
   RestaurantMenu.Initialize(b);
   if(Podium(b)==null)missing=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Falta el podio de recepción — Abren Negocios.");
   bool kitchen=false;foreach(RestaurantStove stove in lot.GetObjects<RestaurantStove>())if(!stove.HasBeenDestroyed&&stove.InWorld)kitchen=true;
   if(!kitchen)missing+=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0}Falta la cocina comercial — Abren Negocios.",(missing.Length==0?"":"\n"));
   // Equipment validation is structural; busy seats wait for availability in
   // Reserve. A full dining room does not mean its furniture is missing.
   if(RestaurantNative.FindTables(lot,true).Count==0)missing+=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0}No se reconoce una mesa con sillas de comedor o una barra con taburetes acoplados. Activa ofbdebug on para registrar el diagnóstico de mesas.",(missing.Length==0?"":"\n"));
   if(RestaurantMenu.Included(b).Count==0)missing+=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0}La carta no contiene platos disponibles.",(missing.Length==0?"":"\n"));
   return missing.Length==0;
  }
  public static RestaurantParty Join(BusinessSession session,Sim leader,IList<Sim> companions,bool manual)
  {
   if(session==null||leader==null||leader.Household==null||leader.LotCurrent!=session.Lot||Find(leader)!=null)return null;
   VisitData existing=session.Find(leader.SimDescription.SimDescriptionId);if(!MixedBusiness.CanStartService(existing))return null;
   string missing;if(!session.Business.Open||!Setup(session.Business,out missing))return null;
   if(!RestaurantRules.EligibleToDine(true,!manual,Registry.Owns(leader,session.Business),leader.IsSelectable,(int)leader.Motives.GetValue(CommodityKind.Hunger)))return null;
   RestaurantParty party=new RestaurantParty{Id=session.Business.NextRestaurantPartyId++,Business=session.Business,Podium=Podium(session.Business),LeaderId=leader.SimDescription.SimDescriptionId,PlayerParty=manual,VisitorFlow=manual&&!Registry.Owns(leader,session.Business),ReceptionFlow=true,Started=Bootstrap.Now,StageStarted=Bootstrap.Now,WaitStarted=Bootstrap.Now,MenuPricePercent=session.Business.RestaurantPricePercent,Generation=Bootstrap.Generation};
   List<Sim> sims=new List<Sim>();sims.Add(leader);if(companions!=null)foreach(Sim sim in companions)if(sim!=null&&!sims.Contains(sim))sims.Add(sim);
   foreach(Sim sim in sims){
    if(sim.HasBeenDestroyed||sim.Household==null||sim.LotCurrent!=session.Lot||!sim.SimDescription.ChildOrAbove||Find(sim)!=null||session.Business.Employee(sim.SimDescription.SimDescriptionId)!=null)continue;
    VisitData visit=session.Find(sim.SimDescription.SimDescriptionId);
    if(!MixedBusiness.CanStartService(visit))continue;
    if(visit==null)visit=sim.IsSelectable?session.AdmitPlayer(sim):session.Admit(sim);
    if(visit==null&&manual&&Registry.Owns(sim,session.Business)){visit=new VisitData{Business=session.Business,SimId=sim.SimDescription.SimDescriptionId,Started=Bootstrap.Now,Phase=VisitPhase.Browsing};session.Customers.Add(visit);}
    if(visit==null)continue;
    visit.Activity=CustomerActivity.Dining;visit.Stock=null;CustomerIndicators.Hide(visit);visit.DiningParty=party;party.Diners.Add(new RestaurantDiner{SimId=sim.SimDescription.SimDescriptionId,EntryLoyalty=session.Business.Customer(sim.SimDescription.SimDescriptionId).Loyalty});
   }
   if(party.Diners.Count==0)return null;party.ServiceVersion=RestaurantScene.Available?1:0;session.DiningParties.Add(party);RestaurantDiagnostics.Event(party,"JOIN",null);return party;
  }
  public static RestaurantParty JoinAutomatic(BusinessSession session,VisitData visit)
  {
   Sim sim=visit.Sim;if(sim==null)return null;List<Sim> group=new List<Sim>();IEnumerable<Sim> pack=sim.GetPack();
   if(pack!=null)foreach(Sim companion in pack)if(companion!=sim&&group.Count<RestaurantRules.MaximumAutoGroupSize-1)group.Add(companion);
   // 0.40.10 (user, TS2 difference 43): up to three other customers join when they get along at least a little, 7FDFFE55:205D and 2094.
   foreach(VisitData other in session.Customers)if(group.Count<RestaurantRules.MaximumAutoGroupSize-1&&JoinsTable(session,sim,other)&&!group.Contains(other.Sim))group.Add(other.Sim);
   return Join(session,sim,group,false);
  }
  private static bool JoinsTable(BusinessSession session,Sim leader,VisitData visit)
  {
   Sim sim=visit.Sim;
   if(sim==null||sim==leader||sim.HasBeenDestroyed||sim.IsSelectable||sim.IsSleeping||sim.LotCurrent!=session.Lot||visit.DiningParty!=null||visit.Stock!=null||visit.NativeAction!=null||visit.Phase==VisitPhase.Leaving||(visit.CompletedActivities&CustomerActivity.Dining)!=0||Bootstrap.Now<session.Business.Customer(visit.SimId).DiningLockUntil||!MixedBusiness.CanStartService(visit)||CustomerBehaviour.WantsToLeave(visit))return false;
   Relationship relation=Relationship.Get(leader,sim,false);return relation!=null&&relation.LTR.Liking>=RestaurantRules.GroupLiking;
  }
  public static bool HasTask(RestaurantParty p,RestaurantDiner d,RestaurantTask task)
  {foreach(RestaurantAction action in Actions)if(action.Party==p&&action.Diner==d&&action.Task==task)return true;return false;}
  public static bool HasRunningTask(RestaurantParty p,RestaurantTask task){foreach(RestaurantAction a in Actions)if(a.Party==p&&a.Task==task&&a.Running)return true;return false;}
  public static bool HasActiveAction(RestaurantParty p)
  {foreach(RestaurantAction action in Actions)if(action.Party==p)return true;return false;}
  // The escorting host only waits until everyone sits; it does not prevent moving the group to other seats.
  public static bool OnlyHostActive(RestaurantParty p)
  {foreach(RestaurantAction action in Actions)if(action.Party==p&&action.Task!=RestaurantTask.Host)return false;return true;}
  public static bool OwnsAction(RestaurantParty p,InteractionInstance instance){foreach(RestaurantAction action in Actions)if(action.Party==p&&action.Instance==instance&&action.Generation==Bootstrap.Generation)return true;return false;}
  public static void SetRunning(RestaurantParty party,InteractionInstance owner,bool running)
  {foreach(RestaurantAction action in Actions)if(action.Party==party&&action.Instance==owner&&action.Generation==Bootstrap.Generation){action.Running=running;return;}}
  public static void SetNativeChild(RestaurantParty party,InteractionInstance owner,InteractionInstance child)
  {foreach(RestaurantAction action in Actions)if(action.Party==party&&action.Instance==owner&&action.Generation==Bootstrap.Generation){action.NativeChild=child;return;}}
  public static bool AssignedTo(BusinessData b,ulong id,StaffJob job)
  {
   StaffData staff=b.Employee(id);if(staff!=null)return !staff.Quit&&!staff.SentHome&&!staff.OnBreak&&!staff.Unassigned&&staff.Job==job;
   BusinessSession session=Market.Session(b,false);if(session!=null)foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.SimId==id&&duty.Active)return duty.Job==job;
   return false;
  }
  public static bool ReservedWorker(ulong id){return ReservedWorker(id,false);}
  public static bool ReservedWorker(ulong id,bool ignoreReceptionReservation)
  {if(RestaurantPeers.Reserved(id))return true;foreach(RestaurantAction action in Actions)if(action.Instance!=null&&action.Instance.InstanceActor!=null&&action.Instance.InstanceActor.SimDescription.SimDescriptionId==id)return true;if(!ignoreReceptionReservation)foreach(BusinessSession session in Market.Sessions)foreach(RestaurantParty p in session.DiningParties)if(!p.ReservationReleased&&p.HostReserved&&p.HostId==id)return true;return false;}
  public static void RegisterAction(RestaurantParty party,RestaurantDiner diner,RestaurantTask task,InteractionInstance instance)
  {
   if(!IsLive(party)||instance==null||HasTask(party,diner,task))throw new InvalidOperationException("La tarea de restaurante ya no pertenece al pedido o está duplicada.");
   Actions.Add(new RestaurantAction{Party=party,Diner=diner,Task=task,Instance=instance,Generation=Bootstrap.Generation});RestaurantDiagnostics.Event(party,"BEGIN "+task,diner);RestaurantDiagnostics.NativeStep(party,diner,instance.InstanceActor,"ASSIGNED "+task);
  }
  public static void Completed(RestaurantParty party,RestaurantDiner diner,RestaurantTask task,bool success,InteractionInstance origin)
  {
   RestaurantAction owned=null;foreach(RestaurantAction action in Actions)if(action.Party==party&&action.Diner==diner&&action.Task==task&&action.Instance==origin){owned=action;break;}
   if(owned==null)return;Actions.Remove(owned);if(owned.Generation!=Bootstrap.Generation||!IsLive(party))return;
   RestaurantDiagnostics.Event(party,(success?"DONE ":"FAIL ")+task,diner);
   if(task==RestaurantTask.Seat)RestaurantSeating.SeatResult(diner,success);
   if(RestaurantService.Complete(party,task,success))return;
   // Removal must wait until this wrapper has left the native queue. Calling
   // session.Remove here would cancel our still-running head during Cleanup.
   if(task==RestaurantTask.BrowseMenu&&diner!=null&&diner.MenuDecision==3){party.NextAction=Bootstrap.Now+2;return;}
   if(!success){party.ActionFailures++;if(diner!=null){diner.NativeFailures++;diner.NextAction=Bootstrap.Now+2;}party.NextAction=Bootstrap.Now+2;return;}
   if(task==RestaurantTask.Greet){party.HostWelcomed=true;RestaurantDiagnostics.Event(party,"VISITOR_WELCOMED",diner);}
   else if(task==RestaurantTask.Host){party.HostId=origin.InstanceActor.SimDescription.SimDescriptionId;party.HostCompleted=true;if(party.ReceptionFlow&&!EmployeeRouting.Pending(origin.InstanceActor))RestaurantNative.QueueReception(origin.InstanceActor,party.Podium,party,null,RestaurantTask.ReturnToPodium);}
   else if(task==RestaurantTask.ArrivePodium)diner.AtPodium=true;
   else if(task==RestaurantTask.BrowseMenu)diner.MenuReviewed=true;
   else if(task==RestaurantTask.FollowHost)diner.Followed=true;
   else if(task==RestaurantTask.ReturnToPodium){party.HostReturned=true;party.HostReserved=false;}
   else if(task==RestaurantTask.Seat)diner.Seated=RestaurantNative.IsSeated(diner);
   else if(task==RestaurantTask.TakeOrder){party.WaiterId=origin.InstanceActor.SimDescription.SimDescriptionId;OrderTaken(party);Stage(party,RestaurantStage.WaitingFood,RestaurantRules.WaitingFoodState);}
   else if(task==RestaurantTask.Cook){if(diner.Plate==null||diner.Plate.HasBeenDestroyed)throw new InvalidOperationException("La cocina terminó sin conservar el plato original.");}
   else if(task==RestaurantTask.Serve){
    if(diner.DropRequested){DropGroup(party,diner);return;}
    if(!party.LocalCompChosen){RestaurantDiner leader=Member(party,party.LeaderId);party.LocalCompPercent=RestaurantRules.CompPercent(RestaurantAccounting.Relationship(leader==null?null:leader.Sim,RestaurantAccounting.Host(party)),RandomUtil.GetInt(0,99),false);party.LocalCompChosen=true;}
    if(!diner.CompChosen){diner.CompPercent=party.LocalCompPercent;diner.Price=RestaurantRules.AdjustedBill(diner.Price,diner.CompPercent,0);diner.CompChosen=true;}
    diner.Served=true;party.WaiterId=origin.InstanceActor.SimDescription.SimDescriptionId;
    ChargeSupplies(party,diner);ReviewMeal(party,diner);RestaurantNative.QueueEat(party,diner);
   }
   else if(task==RestaurantTask.Eat||task==RestaurantTask.DrinkWater){diner.Eaten=true;if(task==RestaurantTask.DrinkWater)diner.WaterConsumed=true;else RestaurantSocialEvents.Ate(party,diner);RestaurantCustomers.EndActivity(party,diner);
    // 206B marks 5 and 2017 continues 206C: Dining stays seated until paid/cancelled.
    if(party.PlayerParty||!party.AllEaten)RestaurantNative.QueueWait(party,diner);}
   else if(task==RestaurantTask.Bill){RestaurantAccounting.Manual(party,origin.InstanceActor);if(party.Receipt.Completed&&party.AllEaten)Stage(party,RestaurantStage.Paid,RestaurantRules.FinalState);}
   else if(task==RestaurantTask.Clean)diner.Plate=null;
  }
  // 0.40.10 (user, TS2 difference 40): 7FDFFE55:207C rewards the quick order and restarts the clock for the food.
  private static void OrderTaken(RestaurantParty p)
  {
   int elapsed=(int)Math.Max(0,Bootstrap.Now-p.WaitStarted);
   foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.SkipCurrentCourse&&d.FoodGuid!=0){if(!d.Ordered)RestaurantCustomers.Change(p,d,RestaurantRules.FastServiceLoyaltyDelta(elapsed));d.Ordered=true;}
   p.WaitStarted=Bootstrap.Now;
  }
  private static void Stage(RestaurantParty p,RestaurantStage stage,int original)
  {if(p.Stage==stage)return;p.Stage=stage;p.OriginalDiningState=original;p.StageStarted=Bootstrap.Now;p.NextAction=Bootstrap.Now;RestaurantDiagnostics.Event(p,"STAGE "+stage,null);}
  private static bool SeatReserved(BusinessSession session,GameObject chair)
  {foreach(RestaurantParty party in session.DiningParties)if(!party.ReservationReleased)foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.Chair==chair)return true;return false;}
  public static bool Reserve(BusinessSession session,RestaurantParty p){return ReserveCore(session,p,false);}
  public static bool ReserveReception(BusinessSession session,RestaurantParty p){return ReserveCore(session,p,true);}
  public static void StartEscort(RestaurantParty p){Stage(p,RestaurantStage.Seating,RestaurantRules.SeatingState);}
  private static bool ReserveCore(BusinessSession session,RestaurantParty p,bool reception)
  {
   List<RestaurantTableInfo> tables=RestaurantNative.FindTables(session.Lot);List<RestaurantTableCandidate> candidates=new List<RestaurantTableCandidate>();List<RestaurantTableInfo> usable=new List<RestaurantTableInfo>();List<RestaurantTableInfo> islands=new List<RestaurantTableInfo>();
   foreach(RestaurantTableInfo found in tables){
    if(p.VisitorFlow&&found.Island!=p.VisitorBarSeating)continue;
    // 0.40.9: chairs this group could not reach are left out; the rest of their table still counts.
    RestaurantTableInfo table=new RestaurantTableInfo{Table=found.Table,Island=found.Island,Occupied=found.Occupied};foreach(RestaurantSeatInfo seat in found.Seats)if(!RestaurantSeating.Avoided(p,seat.Chair))table.Seats.Add(seat);
    if(table.Seats.Count==0)continue;
    if(table.Island){RestaurantTableInfo free=new RestaurantTableInfo{Table=table.Table,Island=true};foreach(RestaurantSeatInfo seat in table.Seats)if(!SeatReserved(session,seat.Chair))free.Seats.Add(seat);if(free.Seats.Count>0)islands.Add(free);continue;}
    bool reserved=table.Occupied;foreach(RestaurantParty other in session.DiningParties)if(other!=p&&!other.ReservationReleased)foreach(RestaurantDiner d in other.Diners)if(!d.Removed&&d.Table==table.Table)reserved=true;
    if(reserved)continue;usable.Add(table);candidates.Add(new RestaurantTableCandidate(table.Table.ObjectId.Value,table.Seats.Count,true));
   }
   int count=0;foreach(RestaurantDiner d in p.Diners)if(!d.Removed)count++;
   RestaurantTableSelection selected=RestaurantRules.SelectTables(candidates,count);
   List<RestaurantTableInfo> chosen=new List<RestaurantTableInfo>();
   if(selected.Found){chosen.Add(usable[selected.FirstIndex]);if(selected.SecondIndex>=0)chosen.Add(usable[selected.SecondIndex]);}
   else{
    List<RestaurantTableCandidate> seats=new List<RestaurantTableCandidate>();List<RestaurantTableInfo> owners=new List<RestaurantTableInfo>();List<RestaurantSeatInfo> slots=new List<RestaurantSeatInfo>();
    foreach(RestaurantTableInfo island in islands)foreach(RestaurantSeatInfo seat in island.Seats){seats.Add(new RestaurantTableCandidate(seat.Chair.ObjectId.Value,1,true));owners.Add(island);slots.Add(seat);}
    int[] picks=RestaurantRules.SelectIslandSeats(seats,count);if(picks.Length!=count)return false;
    foreach(int pick in picks){RestaurantTableInfo one=new RestaurantTableInfo{Table=owners[pick].Table,Island=true};one.Seats.Add(slots[pick]);chosen.Add(one);}
   }
   p.Table=chosen[0].Table;p.SecondTable=chosen.Count>1?chosen[1].Table:null;int member=0;
   foreach(RestaurantTableInfo table in chosen)foreach(RestaurantSeatInfo seat in table.Seats){while(member<p.Diners.Count&&p.Diners[member].Removed)member++;if(member>=p.Diners.Count)break;RestaurantDiner d=p.Diners[member++];d.Table=table.Table;d.Chair=seat.Chair;d.FoodSlot=seat.FoodSlot;}
   p.SeatingReserved=true;RestaurantSeating.Hold(p);if(!reception)Stage(p,RestaurantStage.Seating,RestaurantRules.SeatingState);return true;
  }
  public static Sim Worker(BusinessSession session,StaffJob job)
  {
   foreach(StaffData staff in session.Business.Employees)if(!staff.Quit&&!staff.SentHome&&!staff.OnBreak&&!staff.Unassigned&&staff.Job==job){SimDescription desc=SimDescription.Find(staff.SimId);Sim sim=desc==null?null:desc.CreatedSim;if(AssignedTo(session.Business,staff.SimId,job)&&FreeWorker(sim,session.Lot))return sim;}
   foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.Active&&duty.Job==job){SimDescription desc=SimDescription.Find(duty.SimId);Sim sim=desc==null?null:desc.CreatedSim;if(AssignedTo(session.Business,duty.SimId,job)&&FreeWorker(sim,session.Lot))return sim;}
   return null;
  }
  public static Sim WorkerById(BusinessSession session,StaffJob job,ulong id)
  {if(!AssignedTo(session.Business,id,job))return null;SimDescription desc=SimDescription.Find(id);Sim sim=desc==null?null:desc.CreatedSim;return FreeWorker(sim,session.Lot)?sim:null;}
  private static bool FreeWorker(Sim sim,Lot lot)
  {return sim!=null&&!sim.HasBeenDestroyed&&sim.LotCurrent==lot&&!sim.IsSleeping&&!EmployeeDuty.UrgentNeed(sim)&&(sim.Occupation==null||!sim.Occupation.IsAtWork)&&!ReservedWorker(sim.SimDescription.SimDescriptionId)&&(!BusinessSession.HasPendingInteraction(sim)||RestaurantHostDuty.OnlyDutyPending(sim)||RestaurantChefDuty.OnlyDutyPending(sim)||RestaurantWaiterDuty.OnlyDutyPending(sim));}
  public static bool AssignWork(Sim sim,BusinessData business,StaffJob job,GameObject station)
  {
   if(sim==null||business==null||!MixedBusiness.HasDining(business)||sim.LotCurrent!=Registry.Lot(business))return false;
   StaffData staff=business.Employee(sim.SimDescription.SimDescriptionId);BusinessSession session=Market.Session(business,true);
   if(staff!=null){foreach(RestaurantOwnerDuty old in session.DiningDuties)if(old.SimId==staff.SimId)old.Active=false;
#if GAME
    BusinessUI.ReleasePosts(business,staff.SimId,null);
#endif
    staff.Job=job;staff.Unassigned=false;staff.SentHome=false;business.StaffOnDuty=true;return true;}
   if(!Registry.Owns(sim,business))return false;
   foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.SimId==sim.SimDescription.SimDescriptionId){duty.Job=job;duty.Station=station;duty.Active=true;return true;}
   session.DiningDuties.Add(new RestaurantOwnerDuty{SimId=sim.SimDescription.SimDescriptionId,Job=job,Station=station,Active=true});return true;
  }
  public static void StopWork(Sim sim,BusinessData business)
  {StaffData staff=business.Employee(sim.SimDescription.SimDescriptionId);if(staff!=null)staff.Unassigned=true;BusinessSession session=Market.Session(business,false);if(session!=null){foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(duty.SimId==sim.SimDescription.SimDescriptionId)duty.Active=false;if(!ReservedWorker(sim.SimDescription.SimDescriptionId))session.ReleaseEmployee(sim.SimDescription.SimDescriptionId);}}
  public static void Tick(BusinessSession session)
  {
   RestaurantMenu.Initialize(session.Business);RestaurantInvoices.Tick(session.Business);
   foreach(RestaurantOwnerDuty duty in session.DiningDuties){SimDescription desc=SimDescription.Find(duty.SimId);Sim owner=desc==null?null:desc.CreatedSim;if(owner==null)continue;if(duty.Active&&owner.LotCurrent==session.Lot&&Registry.Owns(owner,session.Business)&&(!EmployeeDuty.UrgentNeed(owner)||ReservedWorker(duty.SimId)))session.HoldRestaurantOwner(owner);else if(!ReservedWorker(duty.SimId))session.ReleaseEmployee(duty.SimId);}
   // Actual native action disappearance is a refusal, never completion.
   foreach(RestaurantAction action in new List<RestaurantAction>(Actions))if(action.Party.Business==session.Business&&action.Generation==Bootstrap.Generation){Sim sim=action.Instance.InstanceActor;if(sim==null||sim.HasBeenDestroyed||!action.Running&&!Queued(sim,action.Instance)&&!(action.NativeChild!=null&&Queued(sim,action.NativeChild)))Completed(action.Party,action.Diner,action.Task,false,action.Instance);}
   foreach(RestaurantParty party in new List<RestaurantParty>(Cancelled))if(party.Business==session.Business){Cancelled.Remove(party);if(IsLive(party)&&(party.Stage==RestaurantStage.WaitingHost||party.Stage==RestaurantStage.Reception))Release(session,party,false);}
   List<RestaurantParty> work=new List<RestaurantParty>(session.DiningParties);work.Sort(delegate(RestaurantParty a,RestaurantParty b){int c=ServicePriority(a).CompareTo(ServicePriority(b));return c!=0?c:a.Id.CompareTo(b.Id);});
   foreach(RestaurantParty party in work){
    if(!IsLive(party)){if(!party.ReservationReleased)Release(session,party,false);continue;}
    if(party.RecoveryInvalid){RestaurantAccounting.Automatic(party);if(party.Receipt.Completed)Release(session,party,false);continue;}
    if(party.DashStarted>=0){TickDash(session,party);continue;}
    if(!AutomaticMayContinue(party)){EndAutomatic(party,"AUTO_CLOSED");continue;}
    bool missing=false;foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&(d.Sim==null||d.Sim.HasBeenDestroyed||d.Sim.LotCurrent!=session.Lot&&!VisitLifecycle.Crossing(session.Lot,d.Sim)))missing=true;
    if(missing){RestaurantAccounting.Automatic(party);Release(session,party,false);continue;}
    if(party.ReceptionFlow&&party.HostCompleted&&!party.HostReturned&&!HasTask(party,null,RestaurantTask.ReturnToPodium)&&Bootstrap.Now>=party.NextAction){SimDescription host=SimDescription.Find(party.HostId);if(host!=null&&host.CreatedSim!=null&&!EmployeeRouting.Pending(host.CreatedSim)&&AssignedTo(party.Business,party.HostId,StaffJob.Host))RestaurantNative.QueueReception(host.CreatedSim,party.Podium,party,null,RestaurantTask.ReturnToPodium);}
    Loyalty(party);if(!RestaurantSeating.Refresh(session,party))continue;if(Bootstrap.Now<party.NextAction)continue;
    bool invalidSeat=false;foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&party.SeatingReserved&&(d.Table==null||d.Table.HasBeenDestroyed||d.Chair==null||d.Chair.HasBeenDestroyed||d.Chair.Parent!=d.Table))invalidSeat=true;
    if(invalidSeat){party.RecoveryInvalid=true;continue;}
    if(RestaurantReception.Tick(session,party))continue;
    if(party.Stage==RestaurantStage.WaitingHost){if(!party.Business.Open){Release(session,party,false);continue;}Sim host=Worker(session,StaffJob.Host);if(host==null)continue;if(Reserve(session,party)){party.HostId=host.SimDescription.SimDescriptionId;RestaurantHostDuty.Release(host);RestaurantNative.QueueHost(host,party);}continue;}
    if(party.Stage==RestaurantStage.Seating){
     if(!party.HostCompleted){if(!HasTask(party,null,RestaurantTask.Host)){Sim host=Worker(session,StaffJob.Host);if(host!=null){RestaurantHostDuty.Release(host);RestaurantNative.QueueHost(host,party);}}}
     foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&!d.Seated&&!HasTask(party,d,RestaurantTask.Seat)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueSeat(party,d);
     if(party.AllSeated&&party.HostCompleted){RestaurantReception.SeatWait(party,true);bool ordered=party.AllOrdered;Stage(party,ordered?RestaurantStage.WaitingFood:RestaurantStage.WaitingOrder,ordered?RestaurantRules.WaitingFoodState:RestaurantRules.WaitingOrderState);if(!ordered)party.WaitStarted=Bootstrap.Now;foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&!d.Served)RestaurantNative.QueueWait(party,d);}continue;
    }
    if(party.Stage==RestaurantStage.WaitingOrder){
     bool seated=true;foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&!RestaurantNative.IsSeated(d)){d.Seated=false;seated=false;if(!party.VisitorFlow&&!HasTask(party,d,RestaurantTask.Seat)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueSeat(party,d);}if(!seated)continue;
     if(party.VisitorFlow)foreach(RestaurantDiner d in party.Diners)if(!d.Removed)RestaurantNative.QueueWait(party,d);
     foreach(RestaurantDiner d in party.Diners)if(!party.VisitorFlow&&!d.Removed&&d.FoodGuid==0&&d.Sim!=null&&!d.Sim.IsSelectable)RestaurantMenu.ChooseAutomatic(party,d,0);
     bool ready=true;foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.FoodGuid==0)ready=false;
     if((ready||party.VisitorFlow)&&!HasTask(party,null,RestaurantTask.TakeOrder)){Sim waiter=Worker(session,StaffJob.Waiter);if(waiter!=null)RestaurantNative.QueueOrder(waiter,party);}continue;
    }
    if(RestaurantCourses.Tick(session,party))continue;
    RestaurantNative.MaintainWait(party);
    if(RestaurantService.Tick(session,party))continue;
    if(party.Stage==RestaurantStage.WaitingFood||party.Stage==RestaurantStage.ReadyToServe||party.Stage==RestaurantStage.Eating){
     foreach(RestaurantDiner d in party.Diners)if(!party.VisitorFlow&&!d.Removed&&!d.Eaten&&!RestaurantNative.IsSeated(d)&&!HasTask(party,d,RestaurantTask.Eat)){d.Seated=false;if(!HasTask(party,d,RestaurantTask.Seat)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueSeat(party,d);}
     // Server's original priority is serve first, then orders elsewhere. A pass
     // retains its exact plate until that waiter frees the commercial cooker.
     bool serving=false;foreach(RestaurantAction action in Actions)if(action.Party==party&&action.Task==RestaurantTask.Serve)serving=true;
     foreach(RestaurantDiner d in party.Diners)if(!serving&&!d.Removed&&!d.Served&&RestaurantNative.ReadyForService(d)&&!HasTask(party,d,RestaurantTask.Pass)&&!HasTask(party,d,RestaurantTask.Cook)&&!HasTask(party,d,RestaurantTask.Serve)&&Bootstrap.Now>=d.NextAction){Sim waiter=Worker(session,StaffJob.Waiter);if(waiter!=null){
      if(!party.TrayOutcomeChosen){party.TrayOutcomeChosen=true;d.DropRequested=RestaurantRules.DropsTray(waiter.SkillManager.GetSkillLevel(SkillNames.Athletic),RestaurantAccounting.Relationship(waiter,d.Sim),RandomUtil.GetInt(0,99),true);}
      serving=RestaurantNative.QueueServe(waiter,party,d);
     }}
     foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&!d.Served&&d.Prepared){
      if(d.Plate==null||d.Plate.HasBeenDestroyed){party.RecoveryInvalid=true;RestaurantDiagnostics.Event(party,"PREPARED_PLATE_LOST: order cancelled without recooking",d);continue;}
      if(!RestaurantNative.ReadyForService(d)&&!HasTask(party,d,RestaurantTask.Pass)&&!HasTask(party,d,RestaurantTask.Cook)&&!HasTask(party,d,RestaurantTask.Serve)&&Bootstrap.Now>=d.NextAction){Sim cook=WorkerById(session,StaffJob.Chef,d.ChefId);if(cook!=null)RestaurantNative.QueuePass(cook,party,d);}
     }
     foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.Ordered&&!d.Served&&!d.Prepared&&d.Plate==null&&!HasTask(party,d,RestaurantTask.Cook)&&Bootstrap.Now>=d.NextAction){Sim chef=Worker(session,StaffJob.Chef);if(chef!=null)RestaurantNative.QueueCook(chef,party,d);}
     foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&d.Served&&!d.Eaten&&RestaurantNative.IsSeated(d)&&!HasTask(party,d,RestaurantTask.Seat)&&!HasTask(party,d,RestaurantTask.Eat)&&Bootstrap.Now>=d.NextAction)RestaurantNative.QueueEat(party,d);
     if(party.AllServed&&party.Stage!=RestaurantStage.Eating)Stage(party,RestaurantStage.Eating,RestaurantRules.EatingState);
     if(party.AllEaten){Stage(party,RestaurantStage.WaitingBill,RestaurantRules.FinalState);if(!party.PlayerParty)RestaurantAccounting.Automatic(party);if(party.Receipt.Completed)Stage(party,RestaurantStage.Paid,RestaurantRules.FinalState);}continue;
    }
    if(party.Stage==RestaurantStage.WaitingBill&&(!party.PlayerParty||party.Bill==0&&!party.VisitorFlow)){RestaurantAccounting.Automatic(party);if(party.Receipt.Completed)Stage(party,RestaurantStage.Paid,RestaurantRules.FinalState);}
    if(party.Stage==RestaurantStage.Paid){bool pending=RestaurantPeers.Tips(session,party);foreach(RestaurantDiner d in party.Diners)if(d.Plate!=null&&!d.Plate.HasBeenDestroyed){pending=true;if(!HasTask(party,d,RestaurantTask.Clean)&&Bootstrap.Now>=d.NextAction){Sim cleaner=Worker(session,StaffJob.Waiter);if(cleaner!=null)RestaurantNative.QueueClean(cleaner,party,d);}}if(!pending||PaidWaitOver(session,party))Release(session,party,true);}
   }
   RestaurantHostDuty.Maintain(session);RestaurantChefDuty.Maintain(session);RestaurantWaiterDuty.Maintain(session);
  }
  // 0.40.9: a table that has eaten and paid waited for a waiter to take its plates; with the staff gone
  // home, or no washer to reach, the guests sat there for hours. The plate stays on the table for the
  // next free waiter or cleaner (Upkeep).
  private const double PaidWaitMinutes=30,PaidWaitLimit=120;
  private static bool PaidWaitOver(BusinessSession session,RestaurantParty party)
  {
   double waited=Bootstrap.Now-party.StageStarted;if(waited<PaidWaitMinutes)return false;
   foreach(RestaurantDiner d in party.Diners)if(HasTask(party,d,RestaurantTask.Clean))return false;
   if(waited<PaidWaitLimit&&WaiterPresent(session))return false;
   RestaurantDiagnostics.Event(party,"PAID_WAIT_OVER",null);return true;
  }
  private static bool WaiterPresent(BusinessSession session)
  {
   foreach(StaffData staff in session.Business.Employees)if(PresentWaiter(session,staff.SimId))return true;
   foreach(RestaurantOwnerDuty duty in session.DiningDuties)if(PresentWaiter(session,duty.SimId))return true;
   return false;
  }
  private static bool PresentWaiter(BusinessSession session,ulong id)
  {if(!AssignedTo(session.Business,id,StaffJob.Waiter))return false;SimDescription desc=SimDescription.Find(id);return desc!=null&&desc.CreatedSim!=null&&desc.CreatedSim.LotCurrent==session.Lot;}
  private static int ServicePriority(RestaurantParty party){foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&!d.Served&&d.Plate!=null)return 0;if(party.Stage==RestaurantStage.WaitingOrder)return 1;return party.Stage==RestaurantStage.Paid?3:2;}
  private static void DropGroup(RestaurantParty p,RestaurantDiner victim)
  {
   p.TrayDropped=true;
   foreach(RestaurantAction action in new List<RestaurantAction>(Actions))if(action.Party==p){Actions.Remove(action);if(action.Instance.InstanceActor!=null)action.Instance.InstanceActor.InteractionQueue.CancelInteraction(action.Instance,false);}
   foreach(RestaurantDiner d in p.Diners){RestaurantNative.FinishWait(p,d.Sim);if(d.Plate!=null&&!d.Plate.HasBeenDestroyed){if(d.Plate.Parent!=null)d.Plate.UnParent();d.Plate.Destroy();}d.Plate=null;d.Eaten=true;}
   if(victim.Sim!=null){victim.Sim.Motives.SetValue(CommodityKind.Hygiene,victim.Sim.Motives.GetValue(CommodityKind.Hygiene)-5);p.Business.Customer(victim.SimId).Change(-100);}
   Stage(p,RestaurantStage.WaitingBill,RestaurantRules.EatingState);RestaurantDiagnostics.Event(p,"DROPPED FOOD: no served dishes, no food bill",victim);
  }
  private static bool Queued(Sim sim,InteractionInstance action){if(sim.CurrentInteraction==action)return true;if(sim.InteractionQueue!=null)foreach(InteractionInstance queued in sim.InteractionQueue.InteractionList)if(queued==action)return true;return false;}
  private static void Loyalty(RestaurantParty p)
  {
   RestaurantReception.SeatWait(p,false);
   if(p.OriginalDiningState!=RestaurantRules.WaitingOrderState&&p.OriginalDiningState!=RestaurantRules.WaitingFoodState)return;
   int elapsed=(int)Math.Max(0,Bootstrap.Now-p.WaitStarted);foreach(RestaurantDiner d in p.Diners)if(!d.Removed){int units;int delta=RestaurantRules.WaitLoyaltyDelta(p.OriginalDiningState,elapsed,d.WaitPenaltyUnits,out units);d.WaitPenaltyUnits=units;if(delta!=0)RestaurantCustomers.Change(p,d,delta);}
  }
  private static void ChargeSupplies(RestaurantParty party,RestaurantDiner diner)
  {
   if(diner.SupplyCharged)return;party.IngredientsWholesale+=diner.BaseWholesale;int cumulative=RestaurantRules.IngredientCost(party.IngredientsWholesale,(100.0-BusinessRules.WholesaleDiscount[Market.WholesaleLevel(party.Business)])/100.0);int cost=Math.Max(0,cumulative-party.IngredientsPaid);
   Household owner=Registry.Household(party.Business);if(owner==null)throw new InvalidOperationException("Falta el hogar propietario de la cocina.");
   int debit=Math.Min(cost,owner.FamilyFunds);owner.ModifyFamilyFunds(-debit);party.IngredientsPaid+=debit;diner.SupplyCost=debit;diner.SupplyCharged=true;party.Business.StockExpenses+=debit;party.Business.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Ingredientes: {0}",diner.RecipeKey),-debit);
  }
  private static void ReviewMeal(RestaurantParty p,RestaurantDiner d)
  {
   if(d.MealReviewRecorded)return;d.MealReviewRecorded=true;CustomerData c=p.Business.Customer(d.SimId);
   RestaurantCustomers.Change(p,d,RestaurantRules.FastServiceLoyaltyDelta((int)Math.Max(0,Bootstrap.Now-p.WaitStarted)));
   RestaurantCustomers.Change(p,d,d.Burnt?RestaurantRules.BurntFoodPenalty:RestaurantRules.GoodFoodLoyaltyDelta(d.RequiredSkill));
  }
  public static void ServeConsequences(RestaurantParty party,RestaurantDiner diner,Sim waiter)
  {
   if(!party.LocalCompChosen){RestaurantDiner leader=Member(party,party.LeaderId);party.LocalCompPercent=RestaurantRules.CompPercent(RestaurantAccounting.Relationship(leader==null?null:leader.Sim,RestaurantAccounting.Host(party)),RandomUtil.GetInt(0,99),false);party.LocalCompChosen=true;}
   if(!diner.CompChosen){diner.CompPercent=party.LocalCompPercent;diner.Price=RestaurantRules.AdjustedBill(diner.Price,diner.CompPercent,0);diner.CompChosen=true;}
   party.WaiterId=waiter.SimDescription.SimDescriptionId;ChargeSupplies(party,diner);ReviewMeal(party,diner);
  }
  public static bool Pay(Sim payer,RestaurantParty party)
  {if(party!=null&&party.VisitorFlow){if(!IsLive(party)||payer==null||Member(party,payer.SimDescription.SimDescriptionId)==null||party.Receipt.Completed||party.Receipt.InFlight||HasTask(party,null,RestaurantTask.Bill))return false;party.ManualBill=true;if(!RestaurantAccounting.Manual(party,payer))return false;Settled(party);return true;}if(!IsLive(party)||payer==null||Member(party,payer.SimDescription.SimDescriptionId)==null||!(party.AllServed||RestaurantService.Handles(party)&&party.AllEaten||party.VisitorFlow&&party.Stage==RestaurantStage.WaitingBill)||party.Bill<=0&&!(party.VisitorFlow&&party.Stage==RestaurantStage.WaitingBill)||HasTask(party,null,RestaurantTask.Bill))return false;party.ManualBill=true;return RestaurantNative.QueueBill(payer,party);}
  public static bool Dash(Sim sim,RestaurantParty party)
  {
   if(!IsLive(party)||sim==null||party.Bill<=0||Registry.Owns(sim,party.Business)||party.DashStarted>=0)return false;
   party.DashStarted=Bootstrap.Now;party.DashRunnerId=sim.SimDescription.SimDescriptionId;
   if(RestaurantService.Handles(party)){
    foreach(RestaurantAction action in new List<RestaurantAction>(Actions))if(action.Party==party&&(action.Task==RestaurantTask.Eat||action.Task==RestaurantTask.DrinkWater)){
     Actions.Remove(action);Sim actor=action.Instance.InstanceActor;if(actor!=null&&actor.InteractionQueue!=null){actor.InteractionQueue.CancelInteraction(action.Instance,false);if(action.NativeChild!=null)actor.InteractionQueue.CancelInteraction(action.NativeChild,false);}
    }
    RestaurantNative.QueueDash(sim,party);
   }
   foreach(RestaurantDiner d in party.Diners){RestaurantNative.FinishWait(party,d.Sim);d.Eaten=true;}RestaurantDiagnostics.Event(party,"DASH BEGIN",null);return true;
  }
  private static void TickDash(BusinessSession session,RestaurantParty party)
  {
   ulong runner=party.DashRunnerId==0?party.LeaderId:party.DashRunnerId;Sim leader=Member(party,runner)==null?null:Member(party,runner).Sim;Sim host=Worker(session,StaffJob.Host);
   if(RestaurantService.Handles(party)){
    if(RestaurantPeers.HasPending(party))return;
    StaffJob role=StaffJob.Host; // Original capture is host-only; no waiter fallback.
    if(leader!=null&&leader.LotCurrent==session.Lot&&host!=null&&host.RoomId==leader.RoomId&&(host.Position-leader.Position).Length()<=3){RestaurantHostDuty.Release(host);if(RestaurantPeers.Catch(party,Member(party,runner),host,role))return;}
    if(Bootstrap.Now-party.DashStarted<RestaurantRules.DineAndDashMinutes)return;
    party.SkipBill=true;party.Receipt.Completed=true;foreach(RestaurantDiner d in party.Diners){d.Receipt.Completed=true;RestaurantCustomers.Change(party,d,-100);}RestaurantDiagnostics.Event(party,"DASH_ESCAPED: original 45-minute window",null);Release(session,party,true);return;
   }
   if(leader!=null&&host!=null&&host.RoomId==leader.RoomId&&(host.Position-leader.Position).Length()<=3){party.ExtraPenalty+=RestaurantRules.DineAndDashCaughtPenalty;party.DashStarted=-1;RestaurantAccounting.Manual(party,leader);Stage(party,RestaurantStage.Paid,RestaurantRules.FinalState);return;}
   if(Bootstrap.Now-party.DashStarted>=RestaurantRules.DineAndDashMinutes){party.SkipBill=true;party.Receipt.Completed=true;foreach(RestaurantDiner d in party.Diners){d.Receipt.Completed=true;party.Business.Customer(d.SimId).Change(-100);}RestaurantDiagnostics.Event(party,"DASH ESCAPED",null);Release(session,party,true);}
  }
  // 2070/2072 apply only to AUTO diners; a manual customer is never
  // expelled merely because a shop closes or a waiter needs a new request.
  public static bool AutomaticMayContinue(RestaurantParty party)
  {return party==null||party.PlayerParty||party.Business.PublicCommunity||party.Business.Open;}
  private static void EndAutomatic(RestaurantParty party,string reason)
  {
   if(!IsLive(party)||party.PlayerParty)return;BusinessSession session=Market.Session(party.Business,false);
   RestaurantDiagnostics.Event(party,reason,null);RestaurantAccounting.Automatic(party);Release(session,party,true);
  }
  public static bool AutomaticWaitCycle(RestaurantParty party,RestaurantDiner diner)
  {
   if(!IsLive(party)||diner==null||diner.Removed)return false;if(party.PlayerParty)return true;
   if(!AutomaticMayContinue(party)){EndAutomatic(party,"AUTO_CLOSED");return false;}
   if(diner.Eaten||diner.Served||party.Stage==RestaurantStage.Paid||party.Stage==RestaurantStage.Leaving)return true;
   if(++diner.AutoWaitCycles<100)return true;
   if(!diner.AutoWaitPenaltyApplied){diner.AutoWaitPenaltyApplied=true;if(!party.Business.PublicCommunity)RestaurantCustomers.Change(party,diner,-75);}
   EndAutomatic(party,"AUTO_WAIT_EXHAUSTED");return false;
  }
  public static void PauseForDiningSocial(RestaurantParty party,Sim a,Sim b)
  {
   if(!IsLive(party)||a==null||b==null)return;
   foreach(RestaurantAction action in new List<RestaurantAction>(Actions))if(action.Party==party&&(action.Task==RestaurantTask.Eat||action.Task==RestaurantTask.DrinkWater)&&(action.Instance.InstanceActor==a||action.Instance.InstanceActor==b)){
    Actions.Remove(action);Sim actor=action.Instance.InstanceActor;if(actor!=null&&actor.InteractionQueue!=null){actor.InteractionQueue.CancelInteraction(action.Instance,false);if(action.NativeChild!=null)actor.InteractionQueue.CancelInteraction(action.NativeChild,false);}
   }
#if GAME
   foreach(RestaurantDiner d in party.Diners)if(!d.Removed&&(d.Sim==a||d.Sim==b)&&RestaurantNative.IsSeated(d))RestaurantNative.QueueWait(party,d);
#endif
  }
  public static void Settled(RestaurantParty party)
  {
   if(!IsLive(party)||!party.Receipt.Completed||party.Stage==RestaurantStage.Paid)return;
   party.OrderTaking=false;party.OrderSubmitted=false;party.VisitorNextCourse=false;party.VisitorResumeSeating=false;
   RestaurantPeers.Cancel(party);RestaurantDiningSocials.Cancel(party);
   foreach(RestaurantAction action in new List<RestaurantAction>(Actions))if(action.Party==party){Actions.Remove(action);Sim actor=action.Instance.InstanceActor;if(actor!=null&&actor.InteractionQueue!=null){actor.InteractionQueue.CancelInteraction(action.Instance,false);if(action.NativeChild!=null)actor.InteractionQueue.CancelInteraction(action.NativeChild,false);}}
   foreach(RestaurantDiner diner in party.Diners){RestaurantNative.FinishWait(party,diner.Sim);if(!diner.Served&&diner.Plate!=null&&!diner.Plate.HasBeenDestroyed){if(diner.Plate.Parent!=null)diner.Plate.UnParent();diner.Plate.Destroy();diner.Plate=null;diner.Prepared=false;}}
   RestaurantService.DiscardTray(party);RestaurantSeating.Release(party);party.SeatingReserved=false;
   Stage(party,RestaurantStage.Paid,RestaurantRules.CancelledState);party.OriginalDiningState=RestaurantRules.CancelledState;RestaurantDiagnostics.Event(party,"SETTLED_DINING_ENDED: keep real served plates",null);
  }
  public static void ExpireVisitorOrderWindow(RestaurantParty party,Sim waiter)
  {
   if(!IsLive(party)||!party.VisitorFlow||party.Stage!=RestaurantStage.WaitingOrder||party.OrderSubmitted||waiter==null||party.WaiterId!=waiter.SimDescription.SimDescriptionId)return;
   party.OrderTaking=false;Stage(party,RestaurantStage.WaitingBill,RestaurantRules.FinalState);RestaurantDiagnostics.Event(party,"VISITOR_ORDER_WINDOW_ENDED: request another waiter explicitly",null);
  }
  public static void CancelVisitorDining(RestaurantParty party,Sim actor)
  {
   if(!IsLive(party)||!party.VisitorFlow||actor==null||Member(party,actor.SimDescription.SimDescriptionId)==null||party.Stage==RestaurantStage.Paid||party.Stage==RestaurantStage.Leaving)return;
   // TS2 ExitDining sets shared state 99 without charging or forgetting the
   // table members. Keep every served price/debt and expose the final menu.
   party.OrderTaking=false;party.OrderSubmitted=false;party.VisitorNextCourse=false;party.VisitorResumeSeating=false;
   RestaurantPeers.Cancel(party);RestaurantDiningSocials.Cancel(party);
   foreach(RestaurantAction action in new List<RestaurantAction>(Actions))if(action.Party==party){Actions.Remove(action);Sim worker=action.Instance.InstanceActor;if(worker!=null&&worker.InteractionQueue!=null)worker.InteractionQueue.CancelInteraction(action.Instance,false);}
   foreach(RestaurantDiner d in party.Diners)if(!d.Removed)RestaurantNative.FinishWait(party,d.Sim);
   RestaurantSeating.Release(party);party.SeatingReserved=false;
   Stage(party,RestaurantStage.WaitingBill,99);party.OriginalDiningState=99;RestaurantDiagnostics.Event(party,"VISITOR_END_DINING: unpaid account retained",Member(party,actor.SimDescription.SimDescriptionId));
  }
  // 0.40.5: the player cancelled "Esperando a ser atendido" (or the walk to the podium): leave
  // the podium queue and end the dining request completely. Released by the next Tick, never
  // from inside the cancelled wrapper (Release cancels the party's queue entries).
  public static void CancelReception(RestaurantParty party,Sim actor)
  {
   if(!IsLive(party)||!party.PlayerParty||actor==null||Member(party,actor.SimDescription.SimDescriptionId)==null)return;
   if(party.Stage!=RestaurantStage.WaitingHost&&party.Stage!=RestaurantStage.Reception)return;
   if(Cancelled.Contains(party))return;Cancelled.Add(party);
   RestaurantDiagnostics.Event(party,"RECEPTION_CANCELLED_BY_PLAYER",Member(party,actor.SimDescription.SimDescriptionId));
  }
  private static readonly List<RestaurantParty> Cancelled=new List<RestaurantParty>();
  public static void RemoveMember(BusinessSession session,VisitData visit)
  {RestaurantParty party=visit.DiningParty;if(party==null)return;RestaurantDiner diner=Member(party,visit.SimId);if(diner!=null){RestaurantCustomers.EndActivity(party,diner);RestaurantAccounting.AutomaticMember(party,diner);diner.Removed=true;RestaurantNative.FinishWait(party,diner.Sim);}visit.DiningParty=null;bool any=false;foreach(RestaurantDiner d in party.Diners)if(!d.Removed)any=true;if(!any)Release(session,party,false);}
  public static void Release(BusinessSession session,RestaurantParty party,bool sendHome)
  {
   if(party.ReservationReleased)return;bool finished=party.Stage==RestaurantStage.Paid&&party.Receipt.Completed;party.ReservationReleased=true;party.Stage=RestaurantStage.Leaving;RestaurantPeers.Cancel(party);RestaurantDiningSocials.Cancel(party);RestaurantSeating.Release(party);
   foreach(RestaurantAction action in new List<RestaurantAction>(Actions))if(action.Party==party){Actions.Remove(action);Sim actor=action.Instance.InstanceActor;if(actor!=null&&actor.InteractionQueue!=null)actor.InteractionQueue.CancelInteraction(action.Instance,false);}
   foreach(RestaurantDiner diner in party.Diners){RestaurantNative.FinishWait(party,diner.Sim);VisitData visit=session.Find(diner.SimId);if(visit!=null&&visit.DiningParty==party){visit.DiningParty=null;if(finished&&MixedBusiness.FinishDining(session,visit,party.PlayerParty))continue;if(party.TurnedAway&&!party.PlayerParty&&MixedBusiness.KeepBrowsing(session,visit))continue;session.Remove(visit,sendHome&&!party.PlayerParty);}}
   foreach(RestaurantDiner diner in party.Diners)if(!diner.Served&&diner.Plate!=null&&!diner.Plate.HasBeenDestroyed){if(diner.Plate.Parent!=null)diner.Plate.UnParent();diner.Plate.Destroy();diner.Plate=null;}else if(diner.Served&&!party.PlayerParty&&!party.VisitorFlow)Upkeep.Abandon(diner.Plate);
   session.DiningParties.Remove(party);RestaurantDiagnostics.Event(party,"RELEASE",null);
   RestaurantService.DiscardTray(party);
  }
  public static void Recover(BusinessSession session)
  {
   foreach(RestaurantAction action in new List<RestaurantAction>(Actions))if(action.Party.Business==session.Business)Actions.Remove(action);
   if(session.Lot!=null)foreach(RestaurantStove stove in session.Lot.GetObjects<RestaurantStove>()){RestaurantKitchenPot orphan=stove.GetContainedObject(Slot.ContainmentSlot_3)as RestaurantKitchenPot;if(orphan!=null){stove.StopCooking();orphan.DestroySpoon();orphan.UnParent();orphan.Destroy();}}
   if(session.DiningParties==null)session.DiningParties=new List<RestaurantParty>();if(session.DiningDuties==null)session.DiningDuties=new List<RestaurantOwnerDuty>();
   foreach(RestaurantParty party in new List<RestaurantParty>(session.DiningParties)){
    RestaurantStage savedStage=party.Stage;int savedOriginal=party.OriginalDiningState;bool preserve=party.VisitorFlow&&savedStage!=RestaurantStage.WaitingHost&&savedStage!=RestaurantStage.Reception&&savedStage!=RestaurantStage.Seating;
    party.Generation=Bootstrap.Generation;
#if GAME
    if(party.VisitorFlow&&party.SeatingReserved&&party.Table is Sims3.Gameplay.Objects.Counters.Counter)party.VisitorBarSeating=true;
#endif
    party.OrderTaking=false;party.NextAction=Bootstrap.Now+2;if(party.Receipt==null)party.Receipt=new Receipt();party.Receipt.InFlight=false;
    foreach(RestaurantDiner d in party.Diners){if(d.Receipt==null)d.Receipt=new Receipt();d.Receipt.InFlight=false;d.NextAction=Bootstrap.Now+2;d.Seated=RestaurantNative.IsSeated(d);d.Prepared|=d.Plate!=null||d.Served||d.Eaten;if(d.Kitchen==null&&d.Plate!=null&&d.Plate.Parent is RestaurantStove)d.Kitchen=d.Plate.Parent as GameObject;if(d.Plate!=null&&d.Plate.HasBeenDestroyed)d.Plate=null;if(d.Served&&(d.Plate==null||d.Plate is IEdible&&((IEdible)d.Plate).IsEmpty))d.Eaten=true;}
    if(party.ReceptionFlow&&(party.Stage==RestaurantStage.WaitingHost||party.Stage==RestaurantStage.Reception)){party.HostReserved=false;party.Stage=RestaurantStage.WaitingHost;party.PodiumQueued=0;foreach(RestaurantDiner d in party.Diners)d.AtPodium=false;}
    if(party.ReceptionFlow&&party.Stage==RestaurantStage.Seating&&(!party.VisitorFlow||!party.HostCompleted)){party.HostCompleted=false;party.HostReturned=false;party.HostReserved=true;party.EscortStarted=false;party.EscortArrived=false;party.EscortFailed=false;foreach(RestaurantDiner d in party.Diners)if(!d.Seated)d.Followed=false;}
    RestaurantService.Recover(party);
    if(preserve){party.Stage=savedStage;party.OriginalDiningState=savedOriginal;}
    if(party.VisitorFlow&&party.Receipt.Completed){Settled(party);RestaurantSeating.Hold(party);continue;}
    RestaurantSeating.Hold(party);
    if(party.Stage==RestaurantStage.WaitingHost)continue;
    if(party.Table==null||party.Table.HasBeenDestroyed){party.RecoveryInvalid=true;continue;}
    if(party.Receipt.Completed&&party.AllEaten)Stage(party,RestaurantStage.Paid,RestaurantRules.FinalState);
    else if(!party.VisitorFlow&&!party.AllSeated&&!party.AllEaten){Stage(party,RestaurantStage.Seating,RestaurantRules.SeatingState);if(party.ReceptionFlow){party.HostCompleted=false;party.HostReturned=false;party.HostReserved=true;party.EscortStarted=party.EscortArrived=party.EscortFailed=false;foreach(RestaurantDiner d in party.Diners)if(!d.Seated)d.Followed=false;}}
   }
  }
  public static void Stop(){Cancelled.Clear();RestaurantSeating.Stop();RestaurantPeers.Stop();RestaurantDiningSocials.Stop();Actions.Clear();RestaurantScene.Stop();RestaurantDiagnostics.Shutdown();}
 }
}
