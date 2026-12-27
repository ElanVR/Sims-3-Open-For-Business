using System;
using System.Text;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
 // Reservations belong to one queued service, not to a Sim's last animation.
 // Both halves, the visit receipt and the chair must still identify this ticket.
 [Persistable(false)]internal sealed class SalonCycle
 {
  internal readonly SalonChair Chair;
  internal readonly Sim Customer,Stylist;
  internal readonly VisitData Visit;
  internal readonly Receipt Receipt;
  internal readonly int Generation=Bootstrap.Generation,Price,Badge;
  internal SalonMakeover CustomerAction,StylistAction;
  internal SalonAnimation Motion;
  internal bool Done,Success,Released,Settled;
  internal string Stage="Reserved";
  internal SalonCycle(SalonChair chair,Sim customer,Sim stylist,VisitData visit,int price)
  {Chair=chair;Customer=customer;Stylist=stylist;Visit=visit;Receipt=visit==null?null:visit.Receipt;Price=price;Badge=Registry.Talents(stylist.SimDescription.SimDescriptionId).Badge(BadgeKind.Cosmetology);}
  internal bool Current{get{return !Released&&Bootstrap.Ready&&Generation==Bootstrap.Generation&&!ModRemoval.InProgress&&Chair!=null&&!Chair.HasBeenDestroyed&&Chair.Cycle==this&&Customer!=null&&!Customer.HasBeenDestroyed&&Stylist!=null&&!Stylist.HasBeenDestroyed&&Customer.LotCurrent==Chair.LotCurrent&&Stylist.LotCurrent==Chair.LotCurrent&&(Visit==null||Visit.Receipt==Receipt&&Visit.NativeAction==CustomerAction&&Market.Visit(Customer,Visit.Business)==Visit&&Visit.Business.Open);}}
  internal void Record(string stage){Stage=stage;Bootstrap.Trace("SALON_SERVICE; chair="+Chair.ObjectId+"; customer="+Customer.SimDescription.SimDescriptionId+"; stylist="+Stylist.SimDescription.SimDescriptionId+"; badge="+Badge+"; price="+Price+"; phase="+stage);}
  internal void Release()
  {
   if(Released)return;Released=true;
   if(Chair!=null&&!Chair.HasBeenDestroyed&&Chair.Cycle==this){Chair.Cycle=null;if(Customer!=null&&Chair.IsActorUsingMe(Customer))Chair.RemoveFromUseList(Customer);if(Stylist!=null&&Chair.IsActorUsingMe(Stylist))Chair.RemoveFromUseList(Stylist);}
   bool suppressRetry=false;
   if(Visit!=null&&Visit.Receipt==Receipt&&Visit.NativeAction==CustomerAction){
    Visit.Pending=false;Visit.NativeAction=null;Visit.NextAction=Bootstrap.Now+10;
    if(Visit.Completed)Visit.Phase=VisitPhase.Served;
    else if(Bootstrap.Ready&&Generation==Bootstrap.Generation&&!ModRemoval.InProgress){
     // One autonomous attempt per visit. A rejected queue, canceled dialog or
     // failed scene must not send the same customer through the entrance again.
     // Explicit Start remains available; shutdown/reload preserves unfinished work.
     Visit.CompletedActivities|=CustomerActivity.Styling;
     if(Visit.Activity==CustomerActivity.Styling)Visit.Activity=CustomerActivity.None;
     suppressRetry=true;
    }
   }
   try{if(Motion!=null){Motion.Dispose();Motion=null;}}finally{SalonService.Unregister(this);SalonWork.ResumeAfter(this);}
   // Cancellation before Run must also release the receiver's reserved queue.
   if(StylistAction!=null&&Stylist!=null&&!Stylist.HasBeenDestroyed&&Stylist.InteractionQueue!=null&&Stylist.CurrentInteraction!=StylistAction)Stylist.InteractionQueue.CancelInteraction(StylistAction,false);
   Bootstrap.Trace("SALON_RELEASE; chair="+(Chair==null?"none":Chair.ObjectId.ToString())+"; customer="+(Customer==null||Customer.SimDescription==null?"none":Customer.SimDescription.SimDescriptionId.ToString())+"; stylist="+(Stylist==null||Stylist.SimDescription==null?"none":Stylist.SimDescription.SimDescriptionId.ToString())+"; phase="+Stage+"; completed="+Success+"; settled="+Settled+"; automaticRetrySuppressed="+suppressRetry+"; price="+Price);
  }
 }

 public static class SalonService
 {
  private static readonly List<SalonCycle> Active=new List<SalonCycle>();
  private static readonly Dictionary<VisitData,double> Waiting=new Dictionary<VisitData,double>();
  public static bool EligibleCustomer(Sim sim){return sim!=null&&!sim.HasBeenDestroyed&&sim.SimDescription!=null&&sim.Household!=null&&sim.SimDescription.IsHuman&&sim.SimDescription.ChildOrAbove&&!sim.SimDescription.IsDead&&!sim.SimDescription.IsEP11Bot&&!sim.IsSleeping;}
  public static bool EligibleStylist(Sim sim){return EligibleCustomer(sim)&&sim.SimDescription.TeenOrAbove&&(sim.Occupation==null||!sim.Occupation.IsAtWork);}
  public static bool ReservedWorker(ulong id){foreach(SalonCycle cycle in Active)if(!cycle.Released&&cycle.Stylist.SimDescription.SimDescriptionId==id)return true;return false;}
  private static bool Reserved(Sim sim){if(sim==null)return true;foreach(SalonCycle cycle in Active)if(!cycle.Released&&(cycle.Stylist==sim||cycle.Customer==sim))return true;return false;}
  internal static bool FreeWorker(Sim sim,SalonChair chair)
  {return EligibleStylist(sim)&&chair!=null&&sim.LotCurrent==chair.LotCurrent&&!Reserved(sim)&&!Busy(sim,chair)&&!RestaurantFlow.ReservedWorker(sim.SimDescription.SimDescriptionId);}
  public static bool HasChairs(BusinessData business){Lot lot=business==null?null:Registry.Lot(business);if(lot!=null)foreach(SalonChair chair in lot.GetObjects<SalonChair>())if(!chair.HasBeenDestroyed&&chair.InWorld)return true;return false;}
  public static SalonChair Station(BusinessData business,Sim stylist)
  {Lot lot=business==null?null:Registry.Lot(business);if(lot!=null)foreach(SalonChair chair in lot.GetObjects<SalonChair>())if(chair.Available&&(stylist==null||chair.AssignedStylist==0||chair.AssignedStylist==stylist.SimDescription.SimDescriptionId))return chair;return null;}
  private static bool Busy(Sim sim){return Busy(sim,null);}
  private static bool Busy(Sim sim,SalonChair chair){if(sim==null||sim.InteractionQueue==null)return true;foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(!(action is SalonMenu)&&!(action is SalonWork&&((SalonWork)action).Target==chair&&SalonWork.Ready(sim,chair))&&action.GetType().FullName!="Elanvr.OpenForBusiness.Manage")return true;return false;}
  private static bool WorkerReady(Sim sim,SalonChair chair,BusinessData b)
  {
   if(!EligibleStylist(sim)||sim.LotCurrent!=chair.LotCurrent||Reserved(sim)||Busy(sim,chair)||RestaurantFlow.ReservedWorker(sim.SimDescription.SimDescriptionId))return false;
   if(chair.AssignedStylist!=0&&chair.AssignedStylist!=sim.SimDescription.SimDescriptionId)return false;
   if(b==null)return true;if(SalonWork.Ready(sim,chair))return SalonWork.CanWork(sim,chair,b);if(Registry.Owns(sim,b)&&!b.PublicCommunity)return true;
   StaffData staff=b.Employee(sim.SimDescription.SimDescriptionId);return b.StaffOnDuty&&staff!=null&&!staff.Quit&&!staff.SentHome&&!staff.OnBreak&&!staff.Unassigned&&staff.Job==StaffJob.Stylist;
  }
  // A provider can be listed while finishing another action. Readiness is
  // resolved by the queued customer's bounded wait, not by the menu click.
  public static bool Provider(Sim sim,SalonChair chair,BusinessData b)
  {
   if(!EligibleStylist(sim)||chair==null||sim.LotCurrent!=chair.LotCurrent||chair.AssignedStylist!=0&&chair.AssignedStylist!=sim.SimDescription.SimDescriptionId)return false;
   if(b==null)return true;if(Registry.Owns(sim,b)&&!b.PublicCommunity)return true;
   if(SalonWork.Ready(sim,chair))return SalonWork.CanWork(sim,chair,b);
   StaffData staff=b.Employee(sim.SimDescription.SimDescriptionId);return b.StaffOnDuty&&staff!=null&&!staff.Quit&&!staff.SentHome&&!staff.OnBreak&&!staff.Unassigned&&staff.Job==StaffJob.Stylist;
  }
  public static Sim Worker(SalonChair chair,BusinessData b)
  {
   return Worker(chair,b,null,0);
  }
  public static Sim Worker(SalonChair chair,BusinessData b,Sim customer,ulong requested)
  {
   if(chair==null)return null;
   if(requested!=0){SimDescription d=SimDescription.Find(requested);Sim sim=d==null?null:d.CreatedSim;return sim!=customer&&WorkerReady(sim,chair,b)?sim:null;}
   if(b!=null){
    foreach(StaffData staff in b.Employees){SimDescription d=SimDescription.Find(staff.SimId);Sim sim=d==null?null:d.CreatedSim;if(sim!=customer&&WorkerReady(sim,chair,b))return sim;}
    Sim owner=Registry.Owner(b);if(owner!=customer&&WorkerReady(owner,chair,b))return owner;
   }
   foreach(Sim sim in chair.LotCurrent.GetSims())if(sim!=customer&&SalonWork.Ready(sim,chair)&&WorkerReady(sim,chair,b))return sim;
   return null;
  }
  private static int WaitingFor(BusinessSession session,SalonChair chair,VisitData self)
  {
   int n=0;if(session==null)return n;
   foreach(VisitData other in session.Customers){if(other==self||other.Sim==null||other.Sim.InteractionQueue==null)continue;foreach(InteractionInstance action in other.Sim.InteractionQueue.InteractionList){SalonRequest request=action as SalonRequest;if(request!=null&&request.Target==chair){n++;break;}}}
   return n;
  }
  public static bool Request(VisitData visit)
  {
   if(visit==null)return false;
   if((visit.CompletedActivities&CustomerActivity.Styling)!=0){Waiting.Remove(visit);return false;}
   if(!MixedBusiness.CanStartService(visit)||!EligibleCustomer(visit.Sim)||!visit.Business.Open)return false;
   Lot lot=Registry.Lot(visit.Business);if(lot==null)return false;
   SalonChair selected=null,available=null,fallback=null;int selectedLoad=int.MaxValue;
   BusinessSession session=Market.Session(visit.Business,false);
   foreach(SalonChair chair in lot.GetObjects<SalonChair>())if(!chair.HasBeenDestroyed&&chair.InWorld&&!chair.IsOnHandTool){
    if(visit.Shopping!=null&&visit.Shopping.ProductKey==chair.ObjectId.Value){selected=chair;break;}
    if(fallback==null)fallback=chair;if(chair.Available&&available==null)available=chair;
    // TS2: a customer takes a free chair whose stylist is ready; customers already
    // waiting for a chair count against it, so a second staffed chair is not left idle.
    if(chair.Available&&Worker(chair,visit.Business,visit.Sim,0)!=null){int load=WaitingFor(session,chair,visit);if(load<selectedLoad){selected=chair;selectedLoad=load;}}
   }
   if(selected==null)selected=available??fallback;
   // The old situation tick advanced a meter while the Sim had no browse
   // action or route. All consideration, waiting and handoff now share one queue.
   return selected!=null&&SalonRequest.QueueBrowse(visit,selected);
  }

  public static bool Start(Sim customer,Sim stylist,SalonChair chair,VisitData visit,bool free)
  {
   BusinessData b=chair==null?null:Registry.At(chair.LotCurrent);
   if(!Bootstrap.Ready||ModRemoval.InProgress||!EligibleCustomer(customer)||!EligibleStylist(stylist)||customer==stylist||chair==null||!chair.Available||!SalonRequest.Turn(chair,customer)||Reserved(customer)||!(free?FreeWorker(stylist,chair):WorkerReady(stylist,chair,b))||customer.LotCurrent!=chair.LotCurrent||customer.InteractionQueue==null||stylist.InteractionQueue==null)return false;
   if(visit!=null&&(!MixedBusiness.CanStartService(visit)||visit.Business!=b||!b.Open))return false;
   int price=free||chair.OfferFreeMakeovers||b==null||Registry.Owns(customer,b)?0:Math.Max(0,chair.ServicePrice);
   if(price>0&&(visit==null||customer.Household==null||customer.FamilyFunds<price))return false;
   SalonCycle cycle=new SalonCycle(chair,customer,stylist,visit,price);chair.Cycle=cycle;Active.Add(cycle);SalonWork.ReleaseForService(cycle);
   bool added=false;
   try{
    SalonMakeover action=new SalonMakeover.Definition(cycle).CreateInstance(chair,customer,new InteractionPriority(customer.IsSelectable?InteractionPriorityLevel.UserDirected:InteractionPriorityLevel.CriticalNPCBehavior),false,true)as SalonMakeover;
    cycle.CustomerAction=action;
    if(visit!=null){visit.Activity=CustomerActivity.Styling;visit.Pending=true;visit.NativeAction=action;visit.Stock=null;CustomerIndicators.Hide(visit);}
    if(action!=null)added=customer.InteractionQueue.AddNext(action);return added;
   }finally{if(!added){cycle.Record("Customer queue rejected");cycle.Release();}}
  }
  // Read-only snapshot: a chair reservation or worker queue can reject a
  // request before an animation exists, so phase history alone is insufficient.
  public static void Diagnose(Lot lot,StringBuilder text)
  {
   if(lot==null)return;
   BusinessData business=Registry.At(lot);
   text.AppendLine("SALON_SNAPSHOT; generation="+Bootstrap.Generation+"; business="+(business!=null)+"; open="+(business!=null&&business.Open)+"; staffOnDuty="+(business!=null&&business.StaffOnDuty));
   foreach(SalonChair chair in lot.GetObjects<SalonChair>()){
    try{SalonCycle cycle=chair.Cycle;text.AppendLine("SALON_CHAIR; id="+chair.ObjectId+"; available="+chair.Available+"; inUse="+chair.InUse+"; assigned="+chair.AssignedStylist+"; phase="+(cycle==null?"none":cycle.Stage)+"; current="+(cycle!=null&&cycle.Current)+"; done="+(cycle!=null&&cycle.Done)+"; released="+(cycle!=null&&cycle.Released));}
    catch(Exception ex){text.AppendLine("SALON_SNAPSHOT_ERROR; "+ex);}
   }
   if(business==null)return;
   foreach(StaffData staff in business.Employees){
    try{SimDescription d=SimDescription.Find(staff.SimId);Sim sim=d==null?null:d.CreatedSim;text.AppendLine("SALON_WORKER; sim="+staff.SimId+"; job="+staff.Job+"; instantiated="+(sim!=null)+"; eligible="+EligibleStylist(sim)+"; sameLot="+(sim!=null&&sim.LotCurrent==lot)+"; reserved="+Reserved(sim)+"; busy="+Busy(sim)+"; quit="+staff.Quit+"; sentHome="+staff.SentHome+"; break="+staff.OnBreak+"; unassigned="+staff.Unassigned+"; restaurantReserved="+RestaurantFlow.ReservedWorker(staff.SimId));}
    catch(Exception ex){text.AppendLine("SALON_SNAPSHOT_ERROR; worker="+staff.SimId+"; "+ex);}
   }
  }
  internal static void Unregister(SalonCycle cycle){Active.Remove(cycle);}
  public static void Stop(){foreach(SalonCycle cycle in new List<SalonCycle>(Active))cycle.Release();Active.Clear();Waiting.Clear();SalonRequest.Stop();SalonWork.Stop();}
  public static void Close(BusinessData b){foreach(VisitData visit in new List<VisitData>(Waiting.Keys))if(visit.Business==b)Waiting.Remove(visit);foreach(SalonCycle cycle in new List<SalonCycle>(Active))if(cycle.Visit!=null&&cycle.Visit.Business==b){if(cycle.CustomerAction!=null&&cycle.Customer.InteractionQueue!=null)cycle.Customer.InteractionQueue.CancelInteraction(cycle.CustomerAction,false);}}
  public static void Bind(SalonChair chair)
  {
   if(chair==null||chair.HasBeenDestroyed)return;
   if(chair.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(chair.Interactions))if(pair!=null&&(pair.InteractionDefinition is SalonMenu.Definition||pair.InteractionDefinition is SalonRequest.Definition||pair.InteractionDefinition is SalonWork.Definition))chair.RemoveInteractionByType(pair.InteractionDefinition);
   chair.AddInteraction(new SalonRequest.Definition());chair.AddInteraction(new SalonRequest.Definition(0,true));chair.AddInteraction(new SalonWork.Definition());
   foreach(int command in new[]{1,2,3,5})chair.AddInteraction(new SalonMenu.Definition(command));
  }
  public static void ChooseClient(Sim stylist,BusinessData b)
  {SalonChair chair=Station(b,stylist);if(chair==null){Bootstrap.Notify(stylist,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay un sillón de peluquería disponible."),true);return;}ChooseClient(stylist,chair,false);}
  public static void ChooseClient(Sim stylist,SalonChair chair,bool free)
  {
   SalonOffers.Choose(stylist,chair,free);
  }
  public static void ConfigurePrices(Sim actor,BusinessData business)
  {
   if(business==null||!Registry.Owns(actor,business))return;Lot lot=Registry.Lot(business);if(lot==null)return;
   List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(SalonChair chair in lot.GetObjects<SalonChair>())if(!chair.HasBeenDestroyed&&chair.InWorld&&chair.Cycle==null)rows.Add(BusinessUI.Row(chair,chair.GetLocalizedName(),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Precio actual: §{0}",chair.ServicePrice)));
   SalonChair selected=BusinessUI.Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Precio por sillón de peluquería"),rows)as SalonChair;if(selected==null)return;
   string text=StringInputDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Peluquería"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Precio por cambio de imagen"),selected.ServicePrice.ToString(),true);int price;
   if(int.TryParse(text,out price)&&price>=0&&price<=100000&&Bootstrap.Ready&&!selected.HasBeenDestroyed&&selected.LotCurrent==Registry.Lot(business)&&Registry.Owns(actor,business)&&selected.Cycle==null)selected.ServicePrice=price;
  }
  public static void Ask(Sim customer,SalonChair chair)
  {
   if(!SalonRequest.Queue(customer,chair,null,false))Bootstrap.Notify(customer,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se puede añadir la petición de cambio de imagen a la cola."),true);
  }
  internal static bool Settle(SalonCycle cycle,bool failed)
  {
   if(!cycle.Current||cycle.Settled)return false;VisitData visit=cycle.Visit;
   int loyalty=SalonRules.Loyalty(failed,cycle.Price==0);
   if(cycle.Price>0){if(visit==null||!Market.PayService(visit,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Peluquería"),loyalty,cycle.Price))return false;}
   else if(visit!=null){if(visit.Completed||MixedBusiness.UnpaidItems(visit)>0)return false;visit.Completed=true;visit.PaidService=true;visit.Phase=VisitPhase.Served;visit.Business.Customer(visit.SimId).Change(loyalty);}
   cycle.Settled=true;
   try{SalonTips.Complete(visit,cycle.Stylist,cycle.Price);}catch(Exception ex){Bootstrap.Error("Salon tip",ex);}
   return true;
  }
 }

 public sealed class SalonMenu:ImmediateInteraction<Sim,SalonChair>
 {
  [DoesntRequireTuning]public sealed class Definition:ImmediateInteractionDefinition<Sim,SalonChair,SalonMenu>
  {
   public int Command;public Definition(){}public Definition(int command){Command=command;}
   protected override string GetInteractionName(Sim a,SalonChair t,InteractionObjectPair p){return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pedir cambio de imagen"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vender cambio de imagen a..."),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ofrecer cambio de imagen gratuito a..."),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fijar precio del cambio de imagen..."),t.OfferFreeMakeovers?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cobrar los cambios de imagen"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ofrecer cambios de imagen gratis"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar estilista...")}[Command];}
   protected override bool Test(Sim a,SalonChair t,bool auto,ref GreyedOutTooltipCallback tip){using(BusinessTravel.Assume(a,t,auto))return TestHere(a,t,auto,ref tip);}private bool TestHere(Sim a,SalonChair t,bool auto,ref GreyedOutTooltipCallback tip)
   {
    if(auto||!Bootstrap.Ready||ModRemoval.InProgress||t==null||!SalonService.EligibleCustomer(a))return false;
    BusinessData b=Registry.At(t.LotCurrent);if(Command==0)return b!=null&&b.Open&&!Registry.Owns(a,b)&&t.Available&&!MixedBusiness.Busy(a,b,false,ref tip);
    if(Command==1)return SalonOffers.Allowed(a,t,false);if(Command==2)return SalonOffers.Allowed(a,t,true);
    return b!=null&&Registry.Owns(a,b)&&t.Cycle==null;
   }
  }
  protected override bool Run()
  {if(BusinessTravel.Defer(Actor,Target,InteractionDefinition,Autonomous))return true;
   Definition d=InteractionDefinition as Definition;if(d==null)return false;BusinessData b=Registry.At(Target.LotCurrent);
   if(d.Command==0)SalonService.Ask(Actor,Target);
   else if(d.Command<3)SalonService.ChooseClient(Actor,Target,d.Command==2);
   else if(b!=null&&Registry.Owns(Actor,b)&&Target.Cycle==null){
    if(d.Command==3){string text=StringInputDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Peluquería"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Precio por cambio de imagen"),Math.Max(0,Target.ServicePrice).ToString(),true);int value;if(int.TryParse(text,out value)&&value>=0&&value<=100000&&Bootstrap.Ready&&Registry.Owns(Actor,b)&&!Target.HasBeenDestroyed)Target.ServicePrice=value;}
    else if(d.Command==4)Target.OfferFreeMakeovers=!Target.OfferFreeMakeovers;
    else {SalonChair chair=Target;object selected=BusinessUI.AssignStaff(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar estilista"),b,delegate(SimDescription sim){return sim.IsHuman&&sim.TeenOrAbove;},delegate(ulong id){return id==chair.AssignedStylist;},global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cualquier estilista disponible"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin asignación exclusiva"),false);if(selected==BusinessUI.ClearAssignment)selected=(ulong)0;if(selected is ulong&&Bootstrap.Ready&&Registry.Owns(Actor,b)&&!Target.HasBeenDestroyed){if((ulong)selected!=0)BusinessUI.ReleasePosts(b,(ulong)selected,Target);Target.AssignedStylist=(ulong)selected;StaffData staff=b.Employee(Target.AssignedStylist);if(staff!=null){staff.Job=StaffJob.Stylist;staff.Unassigned=false;}}}
   }
   return true;
  }
 }

 public sealed class SalonMakeover:Interaction<Sim,SalonChair>
 {
  [DoesntRequireTuning]public sealed class Definition:InteractionDefinition<Sim,SalonChair,SalonMakeover>
  {
   [Persistable(false)]internal SalonCycle Cycle;
   public Definition(){}internal Definition(SalonCycle cycle){Cycle=cycle;}
   protected override string GetInteractionName(Sim a,SalonChair t,InteractionObjectPair p){return Cycle!=null&&a==Cycle.Stylist?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Realizar cambio de imagen"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Recibir cambio de imagen");}
   protected override bool Test(Sim a,SalonChair t,bool auto,ref GreyedOutTooltipCallback tip){return Cycle!=null&&Cycle.Current&&(a==Cycle.Customer||a==Cycle.Stylist);}
  }
  private SalonCycle Cycle{get{Definition d=InteractionDefinition as Definition;return d==null?null:d.Cycle;}}
  internal bool IsLead=true;private bool mLinked,mSynced,mEntered,mCommodities;
  protected override bool Run()
  {
   SalonCycle c=Cycle;bool result=false;
   try{
    try{if(c!=null&&c.Current)result=RunPair(c);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("SALON_SERVICE_ERROR; phase="+(c==null?"none":c.Stage)+"; "+ex);Bootstrap.Error("Salon "+(c==null?"none":c.Stage),ex);Actor.AddExitReason(ExitReason.SynchronizationFailed);}
    if(IsLead&&c!=null){if(c.Motion!=null){try{if(c.Current&&c.Motion.Ready)c.Motion.Stop();}catch(SacsErrorException ex){Bootstrap.Error("Salon animation exit",ex);}finally{c.Motion.Dispose();c.Motion=null;}}c.Success=result;c.Done=true;}
    if(mSynced&&c!=null&&Bootstrap.Ready&&c.Generation==Bootstrap.Generation){FinishLinkedInteraction(IsLead);WaitForSyncComplete();}
    return result;
   }finally{
    if(mLinked&&c!=null&&c.Generation==Bootstrap.Generation){if(IsLead)Actor.AddExitReason(ExitReason.Finished);CopyExitReasonToLinkedInteraction();}
    if(mCommodities)EndCommodityUpdates(c!=null&&c.Success);if(mEntered)StandardExit(false,false);LinkedInteractionInstance=null;
    if(IsLead&&c!=null)c.Release();
   }
  }
  private bool RunPair(SalonCycle c)
  {
   if(Actor!=(IsLead?c.Customer:c.Stylist))return false;
   if(IsLead){
    SalonMakeover receiver=new Definition(c).CreateInstance(Target,c.Stylist,new InteractionPriority(InteractionPriorityLevel.CriticalNPCBehavior),false,true)as SalonMakeover;if(receiver==null)return false;
    receiver.IsLead=false;receiver.LinkedInteractionInstance=this;c.StylistAction=receiver;
    if(!c.Stylist.InteractionQueue.AddNext(receiver)){receiver.LinkedInteractionInstance=null;return false;}mLinked=true;
   }else mLinked=LinkedInteractionInstance==c.CustomerAction;
   if(!mLinked||!SafeToSync()||!c.Current)return false;
   c.Record(IsLead?"Route customer":"Route stylist");
   if(!Actor.RouteToSlot(Target,Slots.Hash(IsLead?"RoutingSlot_0":"RoutingSlot_1"))){Bootstrap.Trace("SALON_ROUTE_REJECT; actor="+Actor.SimDescription.SimDescriptionId+"; role="+(IsLead?"customer":"stylist")+"; chair="+Target.ObjectId);Actor.AddExitReason(ExitReason.RouteFailed);return false;}
   StandardEntry(false);mEntered=true;Actor.LoopIdle();
   if(!StartSync(IsLead,false,null,0f,false)){Actor.AddExitReason(ExitReason.SynchronizationFailed);return false;}mSynced=true;
   Target.AddToUseList(Actor);BeginCommodityUpdates();mCommodities=true;
   if(IsLead)return Perform(c);
   long deadline=Simulator.TicksElapsed()+(long)(60*180/1.6);
   while(c.Current&&!c.Done&&!Actor.HasExitReason(ExitReason.Default)&&Simulator.TicksElapsed()<deadline)Simulator.Sleep(0u);
   if(!c.Done)Actor.AddExitReason(ExitReason.SynchronizationFailed);return c.Done&&c.Success;
  }
  private bool Perform(SalonCycle c)
  {
   c.Record("Start");c.Motion=new SalonAnimation(c.Customer,c.Stylist,c.Chair);c.Motion.Initialize(this);
   if(!c.Motion.Phase("Start1")||!c.Motion.Phase("Start2"))return false;
   bool failed=SalonRules.Failed(c.Badge,RandomUtil.GetInt(0,99));
   c.Record("Initial work");if(!c.Motion.Phase("Loop"))return false;
   c.Record(failed?"Appearance failure":"Appearance selection");
   using(SalonAppearance.AppearanceChange appearance=SalonAppearance.Begin(c.Customer,SalonRules.ShowAppearanceUI(failed,c.Customer.IsSelectable,c.Stylist==Sim.ActiveActor),failed)){
    if(appearance==null||!appearance.Accepted||!c.Current)return false;
    for(int n=1;n<SalonRules.Loops(c.Badge);n++){c.Record("Work "+n);if(!c.Motion.Phase("Loop"))return false;}
    TalentBadges.Cosmetology(c.Stylist,c.Badge);
    c.Record(failed?"Bad result":"Good result");
    if(!c.Motion.Phase(failed?"Bad":"Good"))return false;
    if(!SalonService.Settle(c,failed))return false;appearance.Commit();
    // 0.40.10 (user, TS2 difference 18): the native moodlet stands for the TS2 bad hair of a failed makeover.
    if(failed&&c.Customer.BuffManager!=null)c.Customer.BuffManager.AddElement(BuffNames.Embarrassed,Origin.None);
    return true;
   }
  }
  public override void Cleanup(){if(IsLead&&Cycle!=null)Cycle.Release();base.Cleanup();}
 }
}
