using System;using System.Collections.Generic;using System.Reflection;using System.Collections;
using Sims3.Gameplay.ObjectComponents;using Sims3.SimIFace.CustomContent;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.EventSystem;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.Gameplay.Situations;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;using Sims3.UI;
namespace Elanvr.OpenForBusiness{
 [Persistable]public sealed class RestaurantCouponReward{
  public int World;public ulong HouseholdId,LeaderId;public GroupingSituation Group;public List<ulong> Members=new List<ulong>();
  public bool Romantic,Resolved,Won,Delivered;public double MealAt;public RestaurantMealCoupon Coupon;public Mailbox Mailbox;
  public BuffInstance PreviousBadOuting;public double PreviousBadUntil;
 }
 public static class RestaurantCoupons{
  private static readonly List<EventListener> Listeners=new List<EventListener>();
  private static List<RestaurantCouponReward> Rewards{get{if(Registry.Data.RestaurantCouponRewards==null)Registry.Data.RestaurantCouponRewards=new List<RestaurantCouponReward>();return Registry.Data.RestaurantCouponRewards;}}
  public static void Start(){Stop();Listeners.Add(EventTracker.AddListener(EventTypeId.kFinishedDate,Finished));Listeners.Add(EventTracker.AddListener(EventTypeId.kHaveGreatGrouping,Finished));}
  public static void Stop(){foreach(EventListener e in Listeners)EventTracker.RemoveListener(e);Listeners.Clear();}
  // TS2 date 1012 supplies 0/15/50 for the representative bad/okay/best
  // results. The user explicitly approved replacing its seven-grade score
  // with TS3's native Unhappy/Neutral/Happy result, not a second score meter.
  public static int Chance(GroupingSituation.HappinessLevel level){return level==GroupingSituation.HappinessLevel.Happy?50:level==GroupingSituation.HappinessLevel.Neutral?15:0;}
  public static void RecordMeal(RestaurantParty p,RestaurantDiner d){
   if(!Bootstrap.Ready||p==null||!p.VisitorFlow||d==null||d.Sim==null||!d.Eaten||!d.Served||d.WaterRequested)return;
   GroupingSituation group=d.Sim.GetSituationOfType<GroupingSituation>();if(group==null||group.Count<2||group.Leader==null||!group.Leader.IsSelectable||group.Leader.Household==null)return;
   foreach(RestaurantCouponReward old in Rewards)if(old.Group==group)return;
   RestaurantCouponReward row=new RestaurantCouponReward{World=(int)GameUtils.GetCurrentWorld(),HouseholdId=group.Leader.Household.HouseholdId,LeaderId=group.Leader.SimDescription.SimDescriptionId,Group=group,Romantic=group.RomanticGrouping,MealAt=Bootstrap.Now,PreviousBadOuting=group.Leader.BuffManager==null?null:group.Leader.BuffManager.GetElement(BuffNames.BadTimeOut)};
   row.PreviousBadUntil=Bootstrap.Now+(row.PreviousBadOuting==null?0:row.PreviousBadOuting.TimeoutCount);
   foreach(Sim sim in group.Participants)if(sim!=null)row.Members.Add(sim.SimDescription.SimDescriptionId);Rewards.Add(row);Bootstrap.Trace("DINING_COUPON_ELIGIBLE; leader="+row.LeaderId+"; date="+row.Romantic);
  }
  private static ListenerAction Finished(Event e){try{return FinishEvent(e);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Restaurant.CouponResult",ex);return ListenerAction.Keep;}}
  private static ListenerAction FinishEvent(Event e){
   if(!Bootstrap.Ready||ModRemoval.InProgress)return ListenerAction.Keep;Sim actor=e.Actor as Sim;if(actor==null)return ListenerAction.Keep;
   FinishDateEvent date=e as FinishDateEvent;GroupingSituation group=actor.GetSituationOfType<GroupingSituation>();if(group==null&&e.TargetObject is Sim)group=((Sim)e.TargetObject).GetSituationOfType<GroupingSituation>();
   foreach(RestaurantCouponReward row in new List<RestaurantCouponReward>(Rewards))if(!row.Resolved&&row.Group!=null&&row.Group==group&&row.Members.Contains(actor.SimDescription.SimDescriptionId))Resolve(row,date==null?GroupingSituation.HappinessLevel.Happy:date.HappinessLevel);
   return ListenerAction.Keep;
  }
  public static void Resolve(RestaurantCouponReward row,GroupingSituation.HappinessLevel level){
   if(row==null||row.Resolved)return;row.Resolved=true;row.Won=RandomUtil.GetInt(0,99)<Chance(level);row.PreviousBadOuting=null;Bootstrap.Trace("DINING_COUPON_ROLL; leader="+row.LeaderId+"; nativeResult="+level+"; chance="+Chance(level)+"; won="+row.Won);
  }
  private static bool Mailed(Mailbox box,RestaurantMealCoupon coupon){
   if(box.Inventory!=null&&box.Inventory.Contains(coupon))return true;FieldInfo f=typeof(Mailbox).GetField("mInvisibleObjectList",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);IEnumerable items=f==null?null:f.GetValue(box)as IEnumerable;if(items!=null)foreach(object item in items)if(item==coupon)return true;return false;
  }
  public static void Tick(){
   if(!Bootstrap.Ready||ModRemoval.InProgress)return;int world=(int)GameUtils.GetCurrentWorld();
   foreach(RestaurantCouponReward row in new List<RestaurantCouponReward>(Rewards)){
    if(row.Delivered&&row.Coupon!=null&&!row.Coupon.HasBeenDestroyed)row.World=row.Coupon.CouponWorld;
    if(row.World!=world)continue;
    if(!row.Resolved){
     SimDescription leader=SimDescription.Find(row.LeaderId);if(leader==null||leader.IsDead){Rewards.Remove(row);continue;}Sim sim=leader==null?null:leader.CreatedSim;
     // Great outings and all date outcomes have native events. Neutral
     // outings intentionally have no event; observe their actual end and
     // distinguish the native newly-applied BadTimeOut outcome by identity.
     if(sim==null||sim.GetSituationOfType<GroupingSituation>()==row.Group)continue;
     if(row.Romantic){Rewards.Remove(row);continue;} // No native result: never infer a successful date.
     BuffInstance bad=sim.BuffManager==null?null:sim.BuffManager.GetElement(BuffNames.BadTimeOut);
     Resolve(row,bad!=null&&(bad!=row.PreviousBadOuting||Bootstrap.Now+bad.TimeoutCount>row.PreviousBadUntil+.5)?GroupingSituation.HappinessLevel.Unhappy:GroupingSituation.HappinessLevel.Neutral);
    }
    SimDescription owner=SimDescription.Find(row.LeaderId);Sim lead=owner==null?null:owner.CreatedSim;
    bool active=row.Group!=null&&lead!=null&&lead.GetSituationOfType<GroupingSituation>()==row.Group;if(!active)row.Group=null;
    if(!row.Won){if(!active)Rewards.Remove(row);continue;}
    if(row.Delivered){
     if(row.Coupon==null||row.Coupon.HasBeenDestroyed||row.Coupon.Used){if(row.Coupon!=null&&!row.Coupon.HasBeenDestroyed)row.Coupon.Destroy();if(!active)Rewards.Remove(row);}
     else{row.World=row.Coupon.CouponWorld;if(!row.Coupon.InWorld&&Inventory.ParentInventory(row.Coupon)==null&&row.Mailbox!=null&&!row.Mailbox.HasBeenDestroyed&&!Mailed(row.Mailbox,row.Coupon))row.Mailbox.AddMail(row.Coupon,false);}
     continue;
    }
    Household home=Household.Find(row.HouseholdId);Mailbox box=home==null||home.LotHome==null?null:Mailbox.GetMailboxOnLot(home.LotHome);if(box==null||box.HasBeenDestroyed)continue;
    if(row.Coupon==null||row.Coupon.HasBeenDestroyed){GameObject created=GlobalFunctions.CreateObjectOutOfWorld("Coupon",ProductVersion.BaseGame,"Sims3.Gameplay.Objects.ElanvrBusiness.RestaurantMealCoupon",null)as GameObject;row.Coupon=created as RestaurantMealCoupon;if(row.Coupon==null){if(created!=null)created.Destroy();continue;}}
    row.Mailbox=box;if(Mailed(box,row.Coupon)||box.AddMail(row.Coupon,false)||Mailed(box,row.Coupon)){row.Delivered=true;Bootstrap.Trace("DINING_COUPON_MAILED; household="+row.HouseholdId+"; coupon="+row.Coupon.ObjectId);}
   }
  }
  public static RestaurantMealCoupon Find(RestaurantParty p){
   if(p==null)return null;foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&d.Sim!=null&&d.Sim.Inventory!=null)foreach(RestaurantMealCoupon coupon in d.Sim.Inventory.FindAll<RestaurantMealCoupon>(false))if(coupon!=null&&!coupon.HasBeenDestroyed&&!coupon.Used)return coupon;return null;
  }
  public static bool CanRedeem(Sim actor,RestaurantParty p){return actor!=null&&RestaurantFlow.IsLive(p)&&p.VisitorFlow&&!p.CouponUsed&&!p.Receipt.Completed&&!p.Receipt.InFlight&&p.DashStarted<0&&p.Bill>0&&RestaurantFlow.Member(p,actor.SimDescription.SimDescriptionId)!=null&&Find(p)!=null;}
  public static bool Redeem(Sim actor,RestaurantParty p){
   if(!CanRedeem(actor,p))return false;RestaurantMealCoupon coupon=Find(p);if(coupon==null)return false;
   // Commit every monetary flag before invoking observers or disposal. There
   // is no debit or fictitious reimbursement to the proprietor (0452 p2=-1).
   coupon.Used=true;p.CouponUsed=true;p.Receipt.InFlight=true;
   try{foreach(RestaurantDiner d in p.Diners)if(!d.Removed&&!d.Receipt.Completed){d.Complimentary=true;d.CarriedBill=0;d.Receipt.Completed=true;}p.Receipt.Completed=true;}
   finally{p.Receipt.InFlight=false;}
   Inventory inventory=Inventory.ParentInventory(coupon);if(inventory!=null)inventory.TryToRemove(coupon);coupon.Destroy();RestaurantFlow.Settled(p);RestaurantDiagnostics.Event(p,"COUPON_REDEEMED: table waived; no funds transfer",null);return true;
  }
  public static void ForeignWorlds(List<int> worlds){foreach(RestaurantCouponReward row in Rewards){int world=row.Coupon!=null&&!row.Coupon.HasBeenDestroyed?row.Coupon.CouponWorld:row.World;if(world!=(int)GameUtils.GetCurrentWorld()&&!worlds.Contains(world))worlds.Add(world);}}
  public static void PrepareRemoval(){
   int world=(int)GameUtils.GetCurrentWorld();foreach(RestaurantCouponReward row in new List<RestaurantCouponReward>(Rewards)){
    int actual=row.Coupon!=null&&!row.Coupon.HasBeenDestroyed?row.Coupon.CouponWorld:row.World;if(actual!=world)continue;
    if(row.Coupon!=null&&!row.Coupon.HasBeenDestroyed){if(row.Mailbox!=null&&!row.Mailbox.HasBeenDestroyed)row.Mailbox.TransferItemToVisibleMail(row.Coupon);Inventory inventory=Inventory.ParentInventory(row.Coupon);if(inventory!=null)inventory.TryToRemove(row.Coupon);row.Coupon.Destroy();}Rewards.Remove(row);
   }Stop();
  }
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{
 [Persistable]public sealed class RestaurantMealCoupon:GameObject,IAmPutInMailbox{
  public bool Used,ReceiptShown;public int CouponWorld;
  // Use the native paper/mail inventory carrier, without its three-day
  // expiry or rabbit-hole discount. A TS2 dining coupon does not expire.
  public override void OnCreation(){base.OnCreation();CouponWorld=(int)GameUtils.GetCurrentWorld();}
  public override void OnStartup(){base.OnStartup();AddComponent<ItemComponent>(new object[]{ItemComponent.SimInventoryItem});AddFlags(FlagField.DoesNotStack);AddInventoryInteraction(GetUseInteraction());CouponWorld=(int)GameUtils.GetCurrentWorld();}
  public override string GetLocalizedName(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cupón de comida gratuita");}
  public string GetText(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Este cupón permite comer gratis a tu Sim y a sus acompañantes en un restaurante. Úsalo en el podio o con el recepcionista al pagar la cuenta.");}
  // Native Coupon.ImportContent rejects papers without a rabbit-hole or an
  // expiry alarm. This private paper carries only its own durable fields.
  public override bool ExportContent(ResKeyTable keys,ObjectIdTable ids,IPropertyStreamWriter writer){bool ok=base.ExportContent(keys,ids,writer);writer.WriteBool(0xD0361001,Used);writer.WriteBool(0xD0361002,ReceiptShown);writer.WriteInt32(0xD0361003,CouponWorld);return ok;}
  public override bool ImportContent(ResKeyTable keys,ObjectIdTable ids,IPropertyStreamReader reader){bool ok=base.ImportContent(keys,ids,reader);reader.ReadBool(0xD0361001,out Used,false);reader.ReadBool(0xD0361002,out ReceiptShown,false);reader.ReadInt32(0xD0361003,out CouponWorld,(int)GameUtils.GetCurrentWorld());return ok;}
  public override string ToTooltipString(){return GetText();}
  public override Tooltip CreateTooltip(Vector2 mousePosition,WindowBase window,ref Vector2 position){return new SimpleTextTooltip(GetText());}
  public void OnEnteringMailbox(){}
  public bool CanTransferToVisibleList(){return true;}
  public void OnRemovalFromMailbox(Sim actor){}
  public void OnTransferComplete(Sim actor){if(actor==null||Used||ReceiptShown||Inventory.ParentInventory(this)!=actor.Inventory)return;ReceiptShown=true;global::Elanvr.OpenForBusiness.Bootstrap.Notify(actor,GetText(),false);}
  public InteractionDefinition GetUseInteraction(){return Read.Singleton;}
  private sealed class Read:ImmediateInteraction<Sim,RestaurantMealCoupon>{
   [DoesntRequireTuning]private sealed class Definition:ImmediateInteractionDefinition<Sim,RestaurantMealCoupon,Read>{protected override string GetInteractionName(Sim a,RestaurantMealCoupon t,InteractionObjectPair p){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Consultar cupón");}protected override bool Test(Sim a,RestaurantMealCoupon t,bool auto,ref GreyedOutTooltipCallback tip){return !auto&&t!=null&&!t.Used;}}
   public static readonly InteractionDefinition Singleton=new Definition();protected override bool Run(){global::Elanvr.OpenForBusiness.Bootstrap.Notify(Actor,Target.GetText(),false);return true;}
  }
 }
}
