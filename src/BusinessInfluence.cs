using System;using System.Collections.Generic;using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Interfaces;using Sims3.Gameplay.Socializing;using Sims3.SimIFace;using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public enum InfluenceOrder{Clean,Repair,Garden,Cook,Homework,Talk,Appreciate,Entertain,Prank,Flirt,Hug,Kiss,Fight,Play}
 [Persistable]public sealed class InfluenceOrderState
 {
  public ulong Initiator,Worker,LotId,Recipient;public int World;public InfluenceOrder Order;public InteractionInstance NativeAction;public bool Finished,Charged;
  public void Completed(Sim sim,float value){NativeAction=null;if(Bootstrap.Ready)Bootstrap.Defer(Next);}
  public void Failed(Sim sim,float value){NativeAction=null;Finished=true;Bootstrap.Trace("INFLUENCE_ORDER_FAILED; worker="+Worker+"; order="+Order);}
  public void Next(){BusinessInfluence.Next(this);}
 }
 public sealed class BusinessInfluence:OriginalBusinessSocial
 {
  private InfluenceOrderState Choice;
  private static readonly string[] Labels={"Limpiar","Reparar","Trabajar en el jard\u00edn","Servir comida","Hacerme el trabajo de clase","Hablar con...","Mostrar aprecio...","Entretener...","Gastar broma a...","Coquetear con...","Abrazar...","Besar...","Pelear con...","Jugar con..."};
  private static readonly int[] Costs={2500,2000,2000,2500,2000,500,500,500,1000,1000,1500,1500,1500,1000};
  [DoesntRequireTuning]public new sealed class Definition:SocialInteractionA.Definition
  {
   public InfluenceOrder Order;public ulong Recipient;private bool Bound;
   public Definition():base("Chat",new string[0],null,false){}public Definition(InfluenceOrder order):this(){Order=order;Bound=true;}
   public override string[] GetPath(bool female){return (int)Order<5?new string[]{OFBLocalization.Text("Influenciar para...")}:new string[]{OFBLocalization.Text("Influenciar para..."),OFBLocalization.Text(Labels[(int)Order])+" ("+Costs[(int)Order]+")"};}
   protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){if((int)Order>=5){SimDescription recipient=SimDescription.Find(Recipient);return recipient==null?OFBLocalization.Text(Labels[(int)Order]):recipient.FullName;}return OFBLocalization.Text(Labels[(int)Order])+" ("+Costs[(int)Order]+")";}
   protected override InteractionInstance CreateInstance(ref InteractionInstanceParameters p){BusinessInfluence action=new BusinessInfluence();action.Init(ref p);return action;}
   protected override bool Test(Sim a,Sim t,bool auto,ref GreyedOutTooltipCallback tip)
   {if(auto||!Bootstrap.Ready||a==null||t==null||a==t||a.LotCurrent!=t.LotCurrent||!a.SimDescription.IsHuman||!a.SimDescription.TeenOrAbove||!t.SimDescription.TeenOrAbove||!t.SimDescription.IsHuman||t.InteractionQueue==null||Busy(t))return false;if(BusinessPerkRuntime.Points(a)<(Bound?Costs[(int)Order]:500)){tip=delegate{return OFBLocalization.Text("Puntos de influencia insuficientes.");};return false;}return true;}
   protected override void AddInteractions(InteractionObjectPair p,Sim a,Sim t,List<InteractionObjectPair> list){if(Bound){list.Add(p);return;}foreach(InfluenceOrder order in Enum.GetValues(typeof(InfluenceOrder))){if((int)order<5)list.Add(new InteractionObjectPair(new Definition(order),t));else if(a.LotCurrent!=null)foreach(Sim third in a.LotCurrent.GetSims())if(third!=t&&third.SimDescription.IsHuman)list.Add(new InteractionObjectPair(new Definition(order){Recipient=third.SimDescription.SimDescriptionId},t));}}
  }
  public static readonly InteractionDefinition Singleton=new Definition();
  private static bool Busy(Sim sim){foreach(InfluenceOrderState s in Registry.Data.InfluenceOrders)if(s!=null&&!s.Finished&&s.World==(int)GameUtils.GetCurrentWorld()&&s.Worker==sim.SimDescription.SimDescriptionId)return true;return false;}
  protected override bool Run()
  {
   Definition d=InteractionDefinition as Definition;if(d==null||Busy(Target))return false;
   // Resolve an eligible native task BEFORE socializing or spending currency.
   InteractionObjectPair task=Find(Target,d.Order,d.Order==InfluenceOrder.Homework?Actor.SimDescription.SimDescriptionId:d.Recipient);if(task==null){Bootstrap.Notify(Actor,OFBLocalization.Text("No hay una tarea disponible para esta orden."),true);return false;}
   if(!OriginalScene("OrderAccept")||!Bootstrap.Ready||Busy(Target)||Actor.LotCurrent==null||Actor.LotCurrent!=Target.LotCurrent)return false;
   task=Find(Target,d.Order,d.Order==InfluenceOrder.Homework?Actor.SimDescription.SimDescriptionId:d.Recipient);if(task==null)return false;
   Choice=new InfluenceOrderState{Initiator=Actor.SimDescription.SimDescriptionId,Worker=Target.SimDescription.SimDescriptionId,World=(int)GameUtils.GetCurrentWorld(),LotId=Target.LotCurrent.LotId,Order=d.Order,Recipient=d.Order==InfluenceOrder.Homework?Actor.SimDescription.SimDescriptionId:d.Recipient};
   if(!BusinessPerkRuntime.Spend(Actor,Costs[(int)d.Order]))return false;
   Choice.Charged=true;Registry.Data.InfluenceOrders.Add(Choice);
   try{if(!Queue(Choice,Target,task)){Choice.Finished=true;BusinessPerkRuntime.Refund(Actor,Costs[(int)d.Order]);Choice.Charged=false;return false;}}
   catch{Choice.Finished=true;BusinessPerkRuntime.Refund(Actor,Costs[(int)d.Order]);Choice.Charged=false;throw;}
   Bootstrap.Trace("INFLUENCE_ORDER; actor="+Choice.Initiator+"; worker="+Choice.Worker+"; order="+Choice.Order+"; cost="+Costs[(int)d.Order]);return true;
  }
  private static bool Match(InteractionDefinition definition,InfluenceOrder order)
  {
   SaleUse.Guard sale=definition as SaleUse.Guard;if(sale!=null)definition=sale.Original;BusinessUseRules.Guard use=definition as BusinessUseRules.Guard;if(use!=null)definition=use.Original;
   if(definition==null||definition.GetType().Assembly==typeof(BusinessInfluence).Assembly)return false;
   string name=definition.GetType().FullName;SocialInteractionA.Definition social=definition as SocialInteractionA.Definition;
   if((int)order>=5){if(social==null)return false;name=social.ActionKey;if(String.IsNullOrEmpty(name))return false;if(order==InfluenceOrder.Fight&&(name.Contains("Pillow")||name.Contains("WaterBalloon")))return false;
    string[][] keys={new string[]{"Chat"},new string[]{"Compliment","ExpressAdmiration"},new string[]{"TellJoke","FunnyStory"},new string[]{"Prank","Scare"},new string[]{"Flirt"},new string[]{"FriendlyHug","AmorousHug"},new string[]{"Kiss"},new string[]{"Fight"},new string[]{"PlayTag","PillowFight","PlayRockPaperScissors"}};
    foreach(string key in keys[(int)order-5])if(name.IndexOf(key,StringComparison.OrdinalIgnoreCase)>=0)return true;return false;}
   if(order==InfluenceOrder.Clean)return name.IndexOf("Clean",StringComparison.OrdinalIgnoreCase)>=0&&!name.Contains("Self");
   if(order==InfluenceOrder.Repair)return name.IndexOf("Repair",StringComparison.OrdinalIgnoreCase)>=0;
   if(order==InfluenceOrder.Garden)return name.IndexOf("WaterPlant",StringComparison.OrdinalIgnoreCase)>=0||name.Contains("Weed")||name.Contains("Harvest")||name.Contains("TendGarden");
   if(order==InfluenceOrder.Cook)return name.Contains("CookFood")||name.Contains("PrepareFood")||name.Contains("ServeMeal")||name.Contains("MakeMeal");
   return name.Contains("Homework")&&!name.Contains("Help")&&!name.Contains("Copy");
  }
  private static InteractionObjectPair Find(Sim worker,InfluenceOrder order,ulong recipient)
  {
   if(worker.LotCurrent==null)return null;
   if(order==InfluenceOrder.Homework){SimDescription owner=SimDescription.Find(recipient);Sims3.Gameplay.Objects.Miscellaneous.Homework homework=owner==null||owner.CareerManager==null||owner.CareerManager.School==null?null:owner.CareerManager.School.OwnersHomework;
    if(homework==null)return null;List<InteractionObjectPair> pairs=homework.GetAllInventoryInteractionsForActor(worker);if(pairs==null)return null;
    foreach(InteractionObjectPair p in pairs)if(Match(p.InteractionDefinition,order)&&!BusinessUseRules.Prohibited(worker,p.InteractionDefinition,homework,false)){
     InteractionInstanceParameters parameters=new InteractionInstanceParameters(p,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);GreyedOutTooltipCallback tip=null;if(p.InteractionDefinition.Test(ref parameters,ref tip)==InteractionTestResult.Pass)return p;}return null;}

   foreach(GameObject obj in worker.LotCurrent.GetObjects<GameObject>()){
    if(obj==null||obj.HasBeenDestroyed||obj==worker||((int)order>=5&&!(obj is Sim)))continue;
    if((int)order>=5&&((Sim)obj).SimDescription.SimDescriptionId!=recipient)continue;
    if(obj.Interactions==null)continue;
    foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(obj.Interactions)){
     // Native meta definitions expand before testing. Sale/business guards keep
     // their own Test, so an influence order cannot bypass merchandise rules.
     List<InteractionObjectPair> expanded=new List<InteractionObjectPair>();
     try{pair.InteractionDefinition.AddInteractions(pair,worker,expanded);}catch(ResetException){throw;}catch(Exception){continue;}
     foreach(InteractionObjectPair candidate in expanded){if(!Match(candidate.InteractionDefinition,order))continue;
      InteractionInstanceParameters p=new InteractionInstanceParameters(candidate,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true);GreyedOutTooltipCallback tip=null;
      if(candidate.InteractionDefinition.Test(ref p,ref tip)==InteractionTestResult.Pass)return candidate;}
    }
   }return null;
  }
  private static bool Queue(InfluenceOrderState state,Sim worker,InteractionObjectPair pair)
  {
   InteractionInstance action=pair.InteractionDefinition.CreateInstanceWithCallbacks(pair.Target,worker,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true,null,state.Completed,state.Failed);
   state.NativeAction=action;bool added=action!=null&&worker.InteractionQueue.AddNext(action);if(added)ProtectMotives(worker);return added;
  }
  public static void ProtectMotives(Sim sim)
  {if(sim==null||sim.Motives==null)return;CommodityKind[] kinds={CommodityKind.Energy,CommodityKind.Hunger,CommodityKind.Bladder,CommodityKind.Social};float[] thresholds={-80,-50,-75,-80};for(int n=0;n<kinds.Length;n++)if(sim.Motives.GetValue(kinds[n])<=thresholds[n])sim.Motives.SetValue(kinds[n],thresholds[n]+1);}
  public static void Tick(){if(Registry.Data.InfluenceOrders==null)return;foreach(InfluenceOrderState state in new List<InfluenceOrderState>(Registry.Data.InfluenceOrders)){if(state==null||state.Finished)continue;SimDescription d=SimDescription.Find(state.Worker);Sim worker=d==null?null:d.CreatedSim;if(state.World!=(int)GameUtils.GetCurrentWorld())continue;if(worker==null||worker.LotCurrent==null||worker.LotCurrent.LotId!=state.LotId){state.Finished=true;continue;}ProtectMotives(worker);if(state.NativeAction!=null&&!new List<InteractionInstance>(worker.InteractionQueue.InteractionList).Contains(state.NativeAction)&&worker.CurrentInteraction!=state.NativeAction)state.Finished=true;}Registry.Data.InfluenceOrders.RemoveAll(delegate(InfluenceOrderState s){return s==null||s.Finished;});}
  public static bool Owns(InteractionInstance action){if(action==null||Registry.Data.InfluenceOrders==null)return false;foreach(InfluenceOrderState state in Registry.Data.InfluenceOrders)if(state!=null&&state.NativeAction==action)return true;return false;}
  public static void PrepareRemoval(){if(Registry.Data.InfluenceOrders==null)return;foreach(InfluenceOrderState state in new List<InfluenceOrderState>(Registry.Data.InfluenceOrders)){if(state==null||state.World!=(int)GameUtils.GetCurrentWorld())continue;state.Finished=true;SimDescription d=SimDescription.Find(state.Worker);Sim worker=d==null?null:d.CreatedSim;if(worker!=null&&worker.InteractionQueue!=null&&state.NativeAction!=null)worker.InteractionQueue.CancelInteraction(state.NativeAction,false);}Registry.Data.InfluenceOrders.RemoveAll(delegate(InfluenceOrderState s){return s==null||s.Finished&&s.NativeAction==null;});}
  public static void Next(InfluenceOrderState state)
  {
   if(state==null||state.Finished||!Registry.Data.InfluenceOrders.Contains(state)||!Bootstrap.Ready||state.World!=(int)GameUtils.GetCurrentWorld()){if(state!=null)state.Finished=true;return;}
   SimDescription desc=SimDescription.Find(state.Worker);Sim worker=desc==null?null:desc.CreatedSim;
   if(worker==null||worker.HasBeenDestroyed||worker.LotCurrent==null||worker.LotCurrent.LotId!=state.LotId||worker.InteractionQueue==null){state.Finished=true;return;}
   if(state.NativeAction!=null){if(new List<InteractionInstance>(worker.InteractionQueue.InteractionList).Contains(state.NativeAction)||worker.CurrentInteraction==state.NativeAction)return;state.Finished=true;return;}
   if((int)state.Order>=3){state.Finished=true;return;} // Cook, homework and social requests are single tasks.
   InteractionObjectPair next=Find(worker,state.Order,state.Recipient);if(next==null||!Queue(state,worker,next))state.Finished=true;
  }
  public static void Recover(){if(Registry.Data.InfluenceOrders==null)Registry.Data.InfluenceOrders=new List<InfluenceOrderState>();foreach(InfluenceOrderState s in new List<InfluenceOrderState>(Registry.Data.InfluenceOrders))if(s!=null&&!s.Finished)Bootstrap.Defer(s.Next);Registry.Data.InfluenceOrders.RemoveAll(delegate(InfluenceOrderState s){return s==null||s.Finished;});}
 }
 public static class BusinessPerkBinding
 {
  public static void Bind(Sim sim){BusinessPerkRuntime.RestoreBuff(sim);Remove(sim,BusinessPerkSelf.Singleton);Remove(sim,BusinessInfluence.Singleton);sim.AddInteraction(BusinessPerkSelf.Singleton);sim.AddInteraction(BusinessInfluence.Singleton);Remove(sim,BusinessPerkLesson.Singleton);sim.AddInteraction(BusinessPerkLesson.Singleton);Remove(sim,BusinessTransfer.Singleton);sim.AddInteraction(BusinessTransfer.Singleton);}
  private static void Remove(GameObject obj,InteractionDefinition d){if(obj.Interactions==null)return;int count=0;foreach(InteractionObjectPair p in obj.Interactions)if(p.InteractionDefinition.GetType()==d.GetType())count++;for(int n=0;n<count;n++)obj.RemoveInteractionByType(d);}
  public static void BindPhone(Sims3.Gameplay.Objects.Electronics.Phone phone){Remove(phone,BusinessPerkPhone.Singleton);phone.AddInteraction(BusinessPerkPhone.Singleton);if(phone.ItemComp!=null&&phone.ItemComp.InteractionsInventory!=null)phone.ItemComp.InteractionsInventory.RemoveAll(delegate(InteractionObjectPair p){return p.InteractionDefinition is BusinessPerkPhone.Definition;});phone.AddInventoryInteraction(BusinessPerkPhone.Singleton);}
 }
}
