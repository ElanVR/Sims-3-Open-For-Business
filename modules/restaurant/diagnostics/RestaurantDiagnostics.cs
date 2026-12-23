using System;
using System.Text;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Core;

namespace Elanvr.OpenForBusiness
{
 // Read-only observations for every restaurant, controlled by ofbdebug.
 // There are no auto-started test runs, payment targets or observer timers.
 public static class RestaurantDiagnostics
 {
  private static void ObserverError(string step,Exception ex)
  {try{Bootstrap.Trace("RESTAURANT_OBSERVER_ERROR; step="+step+"; exception="+ex);}catch{}}
  public static void Fault(RestaurantParty party,string step,string reason)
  {
   if(!OFBDebug.Enabled||party==null)return;
   try{Bootstrap.Trace("RESTAURANT_FAULT; step="+step+"; reason="+(reason??"unspecified")+"; "+Describe(party));}catch(Exception ex){ObserverError("Fault",ex);}
  }
  public static void Event(RestaurantParty party,string step,RestaurantDiner diner)
  {
   if(!OFBDebug.Enabled||party==null)return;
   try{Bootstrap.Trace("RESTAURANT_EVENT; step="+step+"; member="+(diner==null?"group":diner.SimId.ToString())+"; "+Describe(party));}catch(Exception ex){ObserverError("Event",ex);}
  }
  public static void NativeStep(RestaurantParty party,RestaurantDiner diner,Sim actor,string step)
  {
   if(!OFBDebug.Enabled||party==null)return;
   try{
    GameObject plate=diner==null?null:diner.Plate;
    ulong actorId=actor==null||actor.SimDescription==null?0:actor.SimDescription.SimDescriptionId;StaffData staff=party.Business==null?null:party.Business.Employee(actorId);
    Bootstrap.Trace("RESTAURANT_NATIVE; party="+party.Id+"; businessWorld="+(party.Business==null?-1:party.Business.World)+"; businessLot="+(party.Business==null?0:party.Business.LotId)+"; step="+step+"; actorId="+actorId+"; staffRole="+(staff==null?"owner_or_customer":staff.Job.ToString())+"; prepared="+(diner!=null&&diner.Prepared)+"; plate="+ObjectId(plate));
   }catch(Exception ex){ObserverError("NativeStep",ex);}
  }
  private static string ObjectId(GameObject obj){return obj==null?"none":obj.ObjectId.ToString();}
  private static string Describe(RestaurantParty p)
  {
   StringBuilder text=new StringBuilder("party="+p.Id+"; businessWorld="+(p.Business==null?-1:p.Business.World)+"; businessLot="+(p.Business==null?0:p.Business.LotId)+"; stage="+p.Stage+"; originalState="+p.OriginalDiningState+"; bill="+p.Bill+"; cashPaid="+p.CashPaid+"; deferred="+p.DeferredAmount+"; receipt="+(p.Receipt!=null&&p.Receipt.Completed)+"; table="+ObjectId(p.Table)+"; host="+p.HostId+"; server="+p.WaiterId+"; visitorFlow="+p.VisitorFlow+"; welcomed="+p.HostWelcomed+"; takingOrder="+p.OrderTaking+"; orderSubmitted="+p.OrderSubmitted+"; reception="+p.ReceptionFlow+"; hostReserved="+p.HostReserved+"; escortStarted="+p.EscortStarted+"; escortArrived="+p.EscortArrived+"; hostReturned="+p.HostReturned+"; released="+p.ReservationReleased);
   foreach(RestaurantDiner d in p.Diners)text.Append("; diner{"+d.SimId+",recipe="+d.RecipeKey+",guid="+d.FoodGuid+",chair="+ObjectId(d.Chair)+",slot="+d.FoodSlot+",plate="+ObjectId(d.Plate)+",atPodium="+d.AtPodium+",decision="+d.MenuDecision+",offerPercent="+d.MenuPricePercent+",menuReviewed="+d.MenuReviewed+",followed="+d.Followed+",seated="+d.Seated+",ordered="+d.Ordered+",prepared="+d.Prepared+",chef="+d.ChefId+",served="+d.Served+",eaten="+d.Eaten+",paid="+(d.Receipt!=null&&d.Receipt.Completed)+",price="+d.Price+",supply="+d.SupplyCost+",burnt="+d.Burnt+"}");
   text.Append("; serviceVersion="+p.ServiceVersion+"; tray="+ObjectId(p.Tray)+"; batchReady="+p.BatchReady+"; batchDelivered="+p.BatchDelivered+"; dropChosen="+p.TrayWillDrop+"; dropApplied="+p.DropEffectApplied+"; chefSkill="+p.ChefSkill+"; cookVariant="+p.CookVariant+"; helpers="+(p.SceneHelpers==null?0:p.SceneHelpers.Count));return text.ToString();
  }
  public static string Snapshot(Lot lot)
  {
   if(!OFBDebug.Enabled)return "";
   StringBuilder text=new StringBuilder("RESTAURANT_SNAPSHOT; passive=true; lot="+(lot==null?"none":lot.LotId.ToString())+"\n");
   BusinessData business=lot==null?null:Registry.At(lot);
   text.AppendLine("BUSINESS; registered="+(business!=null)+"; world="+(business==null?-1:business.World)+"; lot="+(business==null?0:business.LotId)+"; services="+(business==null?"none":MixedBusiness.DiagnosticDescription(business))+"; open="+(business!=null&&business.Open)+"; staffOnDuty="+(business!=null&&business.StaffOnDuty));
   foreach(string line in RestaurantTableDiagnostics.Capture(lot))text.AppendLine("CACHED; "+line);
   if(business!=null)foreach(StaffData staff in business.Employees)text.AppendLine("STAFF; id="+staff.SimId+"; job="+staff.Job+"; manager="+staff.IsManager+"; sentHome="+staff.SentHome+"; quit="+staff.Quit+"; onBreak="+staff.OnBreak+"; unassigned="+staff.Unassigned);
   if(lot!=null)foreach(BusinessSession session in Market.Sessions)if(session.Lot==lot)foreach(RestaurantParty party in session.DiningParties)text.AppendLine("CURRENT; "+Describe(party));
   return text.ToString();
  }
  public static void Shutdown(){RestaurantTableDiagnostics.Clear();}
 }
}
