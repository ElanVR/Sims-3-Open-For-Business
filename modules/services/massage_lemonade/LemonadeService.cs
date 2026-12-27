using System;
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
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 // TS2 lemonade stand tuning (BCON 7F9C13A1:1002 / 1004 / 1005).
 public static class LemonadeRules
 {
  public const int DefaultPrice=13,SupplyCost=5,Cups=8,LemonsForFresh=2,MaxPrice=100000;
  public const double SpoilMinutes=480;
  // BCON 1002[0]=50 skill gain speed (TS2 default 100); TS3 objects use 60 points/hour.
  public const float CookingPointsPerHour=30f;
  // Smash: STR +10/LTR +8 smasher->operator, STR -50/LTR -30 operator->smasher.
  // TS3 keeps one shared liking per pair: LTR sum.
  public const float SmashLiking=8f-30f;
  // Spoiled cup: drinker->seller -10, seller->drinker -2 (EP5 cup tuning).
  public const float SpoiledLiking=-10f-2f;
  // TS2 motive rates per hour (hunger +15, fresh +25, bladder -25), doubled for the TS3 -100..100 scale.
  public const float HungerPerHour=30f,FreshHungerPerHour=50f,BladderPerHour=-50f;
  public const int Sips=4;public const float SipMinutes=5f;
  // BCON 1002[0x0C]: walkby awareness radius in tiles (1 tile = 1 m).
  public const float WalkbyRadius=5f;
  // TS2 Smash - TEST: autonomous smash only by Immaturity Sims (desperation tuning -5). Approved TS3 equivalent:
  // the Mean-Spirited trait. TS2's chance has no TS3 counterpart; 2% per 10-minute tick per Sim near the stand.
  public const int MeanSmashChance=2;
  public const float AlarmMinutes=10f;
  // 0.40.10 (user, TS2 difference 35): a Sim who buys on his own waits three hours before buying again, 7F9C13A1:1029.
  public const double RebuyMinutes=180;
  // The clock can go back (another save or world): a wait longer than the rule is an old one.
  public static bool Rested(double now,double until){return now>=until||until-now>RebuyMinutes;}
  // Stand - Decide to Buy: markup percent against the 13 default -> autonomy ad.
  public static int BuyAd(int price)
  {
   int markup=price<=0?-100:price>DefaultPrice?(price-DefaultPrice)*100/DefaultPrice:-((DefaultPrice-price)*100/price);
   if(markup< -50)return 25;if(markup< -20)return 20;if(markup<5)return 15;if(markup<15)return 10;if(markup<25)return 5;if(markup<50)return 2;return 1;
  }
 }
}
namespace Elanvr.OpenForBusiness
{
 internal static class LemonadeService
 {
  private static readonly Dictionary<ulong,AlarmHandle> Alarms=new Dictionary<ulong,AlarmHandle>();
  internal static readonly Slot Operator=Slots.Hash("RoutingSlot_0"),Customer=Slots.Hash("RoutingSlot_1");
  // The TS2 customer spot (route_stand_std_0_n, 0.625 m in front) lies inside the stand's two-tile
  // footprint, which TS2 allowed; TS3 refuses a route ending in the object's own footprint (seen in game:
  // RouteFailed for every buyer). The route to it ignores only the stand itself.
  internal static bool RouteToCustomer(Sim sim,GameObject stand)
  {
   if(sim==null||stand==null||stand.HasBeenDestroyed)return false;
   Route route=sim.CreateRoute();route.AddObjectToIgnoreForRoute(stand.ObjectId);route.PlanToSlot(stand,Customer);RoutePlanResult plan=route.PlanResult;
   if(!plan.Succeeded()){Bootstrap.Trace("LEMONADE_ROUTE_REJECT; stand="+stand.ObjectId+"; sim="+sim.SimDescription.SimDescriptionId+"; plan="+plan);return false;}
   return sim.DoRoute(route);
  }
  internal static Slot CupSlot(int i){return (Slot)ResourceUtils.HashString32("ContainmentSlot_"+i);}
  internal static string Tag(Sim sim){return sim.SimDescription.Child?"Child":"Adult";}
  internal static bool Human(Sim sim)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&sim!=null&&!sim.HasBeenDestroyed&&sim.SimDescription!=null&&sim.SimDescription.IsHuman&&sim.SimDescription.ChildOrAbove;}
  internal static bool Usable(LemonadeStand stand){return stand!=null&&!stand.HasBeenDestroyed&&stand.InWorld&&!stand.IsOnHandTool&&stand.Smasher==null;}
  internal static bool Near(Sim sim,GameObject obj){return Human(sim)&&obj!=null&&BusinessTravel.LotOf(sim)==obj.LotCurrent;}
  internal static Sim Sim(ulong id){SimDescription d=SimDescription.Find(id);return d==null?null:d.CreatedSim;}

  internal static void AddInteractions(LemonadeStand stand)
  {
   stand.AddInteraction(LemonadeOperate.MakeSell);stand.AddInteraction(LemonadeOperate.MakeFresh);stand.AddInteraction(LemonadeOperate.Sell);
   stand.AddInteraction(LemonadeCommand.MakeMore);stand.AddInteraction(LemonadeCommand.MakeMoreFresh);stand.AddInteraction(LemonadeCommand.CleanSeated);stand.AddInteraction(LemonadeCommand.Price);
   stand.AddInteraction(LemonadeBuy.Singleton);stand.AddInteraction(LemonadeClean.Singleton);stand.AddInteraction(LemonadeSmash.Singleton);stand.AddInteraction(LemonadeAssign.Singleton);
  }
  internal static void AddCrashedInteractions(LemonadeStandCrashed crashed){crashed.AddInteraction(LemonadeDispose.Singleton);}

  internal static void Bind(LemonadeStand stand)
  {
   if(stand==null||stand.HasBeenDestroyed||!Bootstrap.Ready)return;ulong id=stand.ObjectId.Value;
   if(stand.Price<0||stand.Price>LemonadeRules.MaxPrice)stand.Price=LemonadeRules.DefaultPrice;
   if(Alarms.ContainsKey(id))return;
   Alarms[id]=AlarmManager.Global.AddAlarmRepeating(LemonadeRules.AlarmMinutes,TimeUnit.Minutes,delegate{Tick(stand);},LemonadeRules.AlarmMinutes,TimeUnit.Minutes,"Elanvr OFB lemonade stand",AlarmType.NeverPersisted,null);
  }
  internal static void Release(LemonadeStand stand)
  {
   if(stand==null)return;AlarmHandle alarm;ulong id=stand.ObjectId.Value;
   if(Alarms.TryGetValue(id,out alarm)){Alarms.Remove(id);AlarmManager.Global.RemoveAlarm(alarm);}
   Sim op=stand.Operator;stand.Operator=null;if(op!=null&&!op.HasBeenDestroyed&&op.CurrentInteraction is LemonadeOperate)op.AddExitReason(ExitReason.ObjectStateChanged);
   LemonadeBuy buyer=stand.Waiting;stand.Waiting=null;if(buyer!=null)buyer.Fail();
  }

  // ---------------------------------------------------------------- cups
  internal static List<LemonadeCup> Cups(LemonadeStand stand)
  {
   List<LemonadeCup> cups=new List<LemonadeCup>();if(stand==null||stand.HasBeenDestroyed)return cups;
   for(int i=0;i<LemonadeRules.Cups;i++){LemonadeCup cup=stand.GetContainedObject(CupSlot(i))as LemonadeCup;if(cup!=null&&!cup.HasBeenDestroyed)cups.Add(cup);}
   return cups;
  }
  internal static int CupCount(LemonadeStand stand){return Cups(stand).Count;}
  // TS2 'Cups - Clean Up' (101B): every slot is emptied and the cup count reset.
  internal static void RemoveCups(LemonadeStand stand){foreach(LemonadeCup cup in Cups(stand)){try{cup.UnParent();}finally{cup.Destroy();}}}
  internal static bool CreateCups(LemonadeStand stand,Sim maker,bool fresh)
  {
   RemoveCups(stand);double now=Bootstrap.Now;ulong seller=maker.SimDescription.SimDescriptionId;int made=0;
   for(int i=0;i<LemonadeRules.Cups;i++){
    LemonadeCup cup=GlobalFunctions.CreateObjectOutOfWorld("ElanvrOFBLemonadeCup",ProductVersion.BaseGame)as LemonadeCup;if(cup==null)break;
    cup.Fresh=fresh;cup.MadeAt=now;cup.SellerId=seller;cup.AddToWorld();
    if(!cup.ParentToSlot(stand,CupSlot(i))){cup.Destroy();continue;}made++;
   }
   stand.Fresh=fresh;Bootstrap.Trace("LEMONADE_CUPS; stand="+stand.ObjectId+"; made="+made+"; fresh="+fresh);return made>0;
  }
  // The cup handed over at the sellee's 102/302 event (Cup - Grab Cup - Events).
  internal static LemonadeCup TopCup(LemonadeStand stand){List<LemonadeCup> cups=Cups(stand);return cups.Count==0?null:cups[cups.Count-1];}

  // ---------------------------------------------------------------- permissions
  // Interaction - Make Lemonade - TEST: without a business anyone may run the
  // stand; on a business lot the owner's children, or visitors, but not the
  // owner's adults nor the employees (they are assigned instead).
  internal static bool MayOperate(Sim actor,LemonadeStand stand)
  {
   BusinessData b=Registry.At(stand.LotCurrent);if(b==null)return true;
   if(actor.Household!=null&&actor.Household==Registry.Household(b))return actor.SimDescription.Child;
   return b.Employee(actor.SimDescription.SimDescriptionId)==null;
  }
  // Change Price TESTs: residential lot, or business owner/family or manager.
  internal static bool MayPrice(Sim actor,LemonadeStand stand)
  {
   if(stand.LotCurrent!=null&&stand.LotCurrent.IsResidentialLot)return true;BusinessData b=Registry.At(stand.LotCurrent);if(b==null)return false;
   if(actor.Household!=null&&actor.Household==Registry.Household(b))return true;StaffData e=b.Employee(actor.SimDescription.SimDescriptionId);return e!=null&&e.IsManager;
  }
  internal static bool MayAssign(Sim actor,LemonadeStand stand)
  {
   BusinessData b=Registry.At(stand.LotCurrent);if(b==null||!actor.SimDescription.TeenOrAbove)return false;
   if(Registry.Owns(actor,b)||actor.Household!=null&&actor.Household==Registry.Household(b))return true;StaffData e=b.Employee(actor.SimDescription.SimDescriptionId);return e!=null&&e.IsManager;
  }

  // ---------------------------------------------------------------- money
  // Stand - Sell: business owner, else the lot's household, else the operator.
  internal static Household Receiver(LemonadeStand stand,Sim op)
  {
   BusinessData b=Registry.At(stand.LotCurrent);if(b!=null)return Registry.Household(b);
   Household lot=stand.LotCurrent==null?null:stand.LotCurrent.Household;return lot??(op==null?null:op.Household);
  }
  internal static bool Charge(LemonadeStand stand,Sim op,Sim buyer)
  {
   int price=Math.Max(0,stand.Price);Household payer=buyer.Household,receiver=Receiver(stand,op);
   if(payer==null||receiver==null)return false;
   if(payer!=receiver&&price>0){
    if(payer.FamilyFunds<price){Bootstrap.Notify(buyer,MassageLemonadeText.Text(MassageLemonadeText.CantAffordCup,buyer.FullName),true);return false;}
    payer.ModifyFamilyFunds(-price);receiver.ModifyFamilyFunds(price);
   }
   BusinessData b=Registry.At(stand.LotCurrent);
   if(b!=null&&!b.PublicCommunity&&payer!=receiver){b.Revenue+=price;b.Sales++;b.Record(Bootstrap.Now,new LedgerText("Cuenta: {0}",MassageLemonadeText.Leaf(MassageLemonadeText.Text(MassageLemonadeText.BuyLemonade))),price);b.Customer(buyer.SimDescription.SimDescriptionId).Purchases++;}
   Bootstrap.Trace("LEMONADE_SALE; stand="+stand.ObjectId+"; buyer="+buyer.SimDescription.SimDescriptionId+"; price="+price);return true;
  }
  internal static bool CanSupply(LemonadeStand stand,Sim maker,bool fresh)
  {
   if(fresh){if(HasLemons(maker))return true;Bootstrap.Notify(maker,MassageLemonadeText.Text(MassageLemonadeText.NoLemons,maker.FullName),true);return false;}
   BusinessData b=Registry.At(stand.LotCurrent);Household payer=b!=null?Registry.Household(b):maker.Household;
   if(payer!=null&&payer.FamilyFunds>=LemonadeRules.SupplyCost)return true;Bootstrap.Notify(maker,MassageLemonadeText.Text(MassageLemonadeText.CantAffordSupplies,maker.FullName),true);return false;
  }
  // Lemonade - Make: 5 simoleons of supplies (owner pays on a business lot).
  internal static bool PaySupplies(LemonadeStand stand,Sim maker)
  {
   BusinessData b=Registry.At(stand.LotCurrent);Household payer=b!=null?Registry.Household(b):maker.Household;int cost=LemonadeRules.SupplyCost;
   if(payer==null||payer.FamilyFunds<cost){Bootstrap.Notify(maker,MassageLemonadeText.Text(MassageLemonadeText.CantAffordSupplies,maker.FullName),true);return false;}
   payer.ModifyFamilyFunds(-cost);
   if(b!=null&&!b.PublicCommunity){b.StockExpenses+=cost;b.Record(Bootstrap.Now,new LedgerText("Ingredientes: {0}",MassageLemonadeText.Leaf(MassageLemonadeText.Text(MassageLemonadeText.MakeSell))),-cost);}
   return true;
  }
  // Lemonade - Make With My Lemons (EP5): two lemons from the maker's inventory, no supply cost.
  // TS3 has no lemon ingredient (the Store lemon is only a food prop): the base game lime
  // stands in for it (approved adaptation); a 'Lemon' ingredient added by other content counts too.
  internal static readonly string[] Citrus={"Lemon","Lime"};
  internal static List<Ingredient> Lemons(Sim sim)
  {
   List<Ingredient> found=new List<Ingredient>();if(sim==null||sim.Inventory==null)return found;
   foreach(Ingredient item in sim.Inventory.FindAll<Ingredient>(false))if(item!=null&&item.Data!=null&&Array.Exists(Citrus,delegate(string k){return string.Equals(item.Data.Key,k,StringComparison.OrdinalIgnoreCase);}))found.Add(item);
   return found;
  }
  internal static bool HasLemons(Sim sim){return Lemons(sim).Count>=LemonadeRules.LemonsForFresh;}
  internal static bool TakeLemons(Sim sim)
  {
   List<Ingredient> lemons=Lemons(sim);if(lemons.Count<LemonadeRules.LemonsForFresh){Bootstrap.Notify(sim,MassageLemonadeText.Text(MassageLemonadeText.NoLemons,sim.FullName),true);return false;}
   for(int i=0;i<LemonadeRules.LemonsForFresh;i++){Ingredient lemon=lemons[i];if(!sim.Inventory.TryToRemove(lemon))return false;lemon.Destroy();}
   return true;
  }

  // ---------------------------------------------------------------- relationships
  internal static void Liking(Sim a,Sim b,float amount)
  {
   if(a==null||b==null||a==b||a.SimDescription==null||b.SimDescription==null)return;
   Relationship r=Relationship.Get(a,b,true);if(r!=null&&r.LTR!=null)r.LTR.UpdateLiking(amount);
  }

  // ---------------------------------------------------------------- walkbys and autonomy
  // Function - Walkby Awareness: a visitor within 5 tiles who was not the last
  // walkby buyer is pushed to buy. Other Sims buy on the 'Decide to Buy' ad.
  internal static bool Mean(Sim sim){return Human(sim)&&sim.TraitManager!=null&&sim.TraitManager.HasElement(Sims3.Gameplay.ActorSystems.TraitNames.MeanSpirited);}
  private static bool Smash(LemonadeStand stand)
  {
   if(stand.SmashRequested||stand.Smasher!=null)return false;
   foreach(Sim sim in stand.LotCurrent.GetObjects<Sim>()){
    if(!Mean(sim)||sim==stand.Operator||sim.InteractionQueue==null||(sim.Position-stand.Position).Length()>LemonadeRules.WalkbyRadius)continue;
    if(sim.CurrentInteraction is LemonadeSmash||sim.InteractionQueue.HasInteractionOfType(LemonadeSmash.Singleton))return false;
    if(RandomUtil.GetInt(0,99)>=LemonadeRules.MeanSmashChance||!((LemonadeSmash.Definition)LemonadeSmash.Singleton).Available(sim,stand,true))continue;
    InteractionInstance smash=LemonadeSmash.Singleton.CreateInstance(stand,sim,new InteractionPriority(InteractionPriorityLevel.Autonomous),true,true);
    if(smash!=null&&sim.InteractionQueue.Add(smash)){Bootstrap.Trace("LEMONADE_SMASH_AUTONOMOUS; stand="+stand.ObjectId+"; sim="+sim.SimDescription.SimDescriptionId);return true;}
   }
   return false;
  }
  // Fixed post (0.38.27, user: «Puesto fijo como en la caja»): the assigned employee runs the stand whenever
  // he is on the lot and on duty, like an assigned cashier; LemonadeOperate(Assigned) ends with the shift.
  internal static bool Assigned(LemonadeStand stand)
  {
   if(stand==null||stand.AssignedOperatorId==0||!Usable(stand))return false;BusinessData b=Registry.At(stand.LotCurrent);StaffData e=b==null?null:b.Employee(stand.AssignedOperatorId);
   if(e==null||e.Quit){stand.AssignedOperatorId=0;return false;}
   // 0.38.31: saves from 0.38.30 and older keep the stand employee under "Ventas"; the post is his task.
   if(e.Job==StaffJob.Sales&&!e.Unassigned){e.Job=StaffJob.Lemonade;Bootstrap.Trace("STAFF_POST_HEALED; employee="+e.SimId+"; job=Lemonade");}
   Sim sim=Sim(e.SimId);if(!Human(sim)||sim.IsSelectable||sim.LotCurrent!=stand.LotCurrent||sim.InteractionQueue==null||e.OnBreak||e.SentHome||!(b.Open||b.StaffOnDuty)||EmployeeManagement.Busy(b,e))return false;
   if(stand.Operator!=null||stand.Waiting!=null||stand.SmashRequested)return false;
   // 0.38.31: an order or social from the player runs first (High priority would cancel it).
   if(BusinessUI.Called(sim,typeof(LemonadeOperate)))return false;
   foreach(InteractionInstance queued in sim.InteractionQueue.InteractionList)if(queued is LemonadeOperate)return false;
   InteractionInstance work=new LemonadeOperate.Definition(LemonadeOperate.Command.Assigned).CreateInstance(stand,sim,new InteractionPriority(InteractionPriorityLevel.High),false,true);
   bool added=work!=null&&sim.InteractionQueue.Add(work);if(added)Bootstrap.Trace("LEMONADE_POST; stand="+stand.ObjectId+"; employee="+e.SimId);return added;
  }
  private static readonly Dictionary<ulong,double> Rebuy=new Dictionary<ulong,double>();
  private static bool Rested(Sim sim){double until;return !Rebuy.TryGetValue(sim.SimDescription.SimDescriptionId,out until)||LemonadeRules.Rested(Bootstrap.Now,until);}
  private static void Rest(Sim sim)
  {
   foreach(ulong id in new List<ulong>(Rebuy.Keys))if(LemonadeRules.Rested(Bootstrap.Now,Rebuy[id]))Rebuy.Remove(id);
   Rebuy[sim.SimDescription.SimDescriptionId]=Bootstrap.Now+LemonadeRules.RebuyMinutes;
  }
  private static void Tick(LemonadeStand stand)
  {
   try{
    if(Bootstrap.Ready&&Usable(stand)&&Smash(stand))return;
    if(Bootstrap.Ready)Assigned(stand);
    if(!Bootstrap.Ready||!Usable(stand)||stand.Operator==null||stand.Making||stand.Waiting!=null||stand.SmashRequested||CupCount(stand)==0)return;
    Sim op=stand.Operator;BusinessData b=Registry.At(stand.LotCurrent);int ad=LemonadeRules.BuyAd(stand.Price);Sim chosen=null;bool walkby=false;
    foreach(Sim sim in stand.LotCurrent.GetObjects<Sim>()){
     if(!Human(sim)||sim==op||sim.IsSelectable||sim.Household==op.Household||sim.Household==null||sim.InteractionQueue==null)continue;
     if(b!=null&&b.Employee(sim.SimDescription.SimDescriptionId)!=null)continue;
     if(sim.CurrentInteraction is LemonadeBuy||sim.InteractionQueue.HasInteractionOfType(LemonadeBuy.Singleton))continue;
     if(stand.Price>0&&sim.Household.FamilyFunds<stand.Price)continue;
     if(!Rested(sim))continue;
     bool near=(sim.Position-stand.Position).Length()<=LemonadeRules.WalkbyRadius;
     if(near){chosen=sim;walkby=true;break;}
     if(chosen==null&&RandomUtil.GetInt(0,199)<ad)chosen=sim;
    }
    if(chosen==null)return;
    InteractionInstance buy=LemonadeBuy.Singleton.CreateInstance(stand,chosen,new InteractionPriority(InteractionPriorityLevel.Autonomous),true,true);
    if(buy!=null&&chosen.InteractionQueue.Add(buy)){Rest(chosen);if(walkby)stand.LastWalkbyBuyer=chosen.SimDescription.SimDescriptionId;Bootstrap.Trace("LEMONADE_BUYER; stand="+stand.ObjectId+"; sim="+chosen.SimDescription.SimDescriptionId+"; walkby="+walkby+"; ad="+ad);}
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Lemonade stand tick",ex);}
  }
 }

 // Manager AI "Sell Lemonade" (EP3/EP9 getJobSeverity). The original counts the stand
 // objects of one graphic state; in this port a smashed stand is replaced by its own
 // crashed object, so every usable stand counts.
 internal static class ManagerLemonade
 {
  private static List<LemonadeStand> Stands(Lot lot){List<LemonadeStand> result=new List<LemonadeStand>();if(lot!=null)foreach(LemonadeStand stand in lot.GetObjects<LemonadeStand>())if(LemonadeService.Usable(stand))result.Add(stand);return result;}
  public static int Severity(BusinessSession session)
  {
   if(session==null||session.Lot==null)return 0;int stands=Stands(session.Lot).Count;if(stands==0)return 0;
   // getAverageMotive(Hunger): every person on the lot, floor of the mean.
   float hunger=0;int count=0;foreach(Sim sim in session.Lot.GetSims())if(LemonadeService.Human(sim)&&sim.Motives!=null){hunger+=sim.Motives.GetValue(CommodityKind.Hunger);count++;}
   return ManagerRules.LemonadeSeverity(stands,count==0?100:(int)Math.Floor(hunger/count));
  }
  public static bool Operating(Sim sim)
  {
   if(sim==null||sim.InteractionQueue==null)return false;if(sim.CurrentInteraction is LemonadeOperate)return true;
   foreach(InteractionInstance action in sim.InteractionQueue.InteractionList)if(action is LemonadeOperate)return true;return false;
  }
  public static object FreeStand(Lot lot){foreach(LemonadeStand stand in Stands(lot))if(stand.Operator==null)return stand;return null;}
  public static bool Send(Sim sim,object target)
  {
   LemonadeStand stand=target as LemonadeStand;if(sim==null||sim.InteractionQueue==null||!LemonadeService.Usable(stand)||stand.Operator!=null||Operating(sim)||ManagerMassage.Working(sim))return false;
   LemonadeOperate.Definition definition=new LemonadeOperate.Definition(LemonadeOperate.Command.Assigned);if(!definition.Available(sim,stand))return false;
   InteractionInstance work=definition.CreateInstance(stand,sim,new InteractionPriority(InteractionPriorityLevel.High),false,true);LemonadeOperate operate=work as LemonadeOperate;if(operate!=null)operate.ByManager=true;
   bool queued=work!=null&&sim.InteractionQueue.Add(work);Bootstrap.Trace("LEMONADE_ASSIGN_MANAGER; stand="+stand.ObjectId+"; employee="+sim.SimDescription.SimDescriptionId+"; queued="+queued);return queued;
  }
 }
}
