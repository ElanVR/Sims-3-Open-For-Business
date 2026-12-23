using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;
class BusinessSocialFlowTests {
 static int checks;static void Check(bool ok,string label){if(!ok)throw new Exception(label);checks++;}
 static void Main(){
  BusinessSocial sale=new BusinessSocial{Actor=new Sim(),Target=new Sim()};var browse=new Browse();var help=new WaitForHelp();var payment=new Checkout();var directed=new InteractionInstance();sale.Target.InteractionQueue.Actions.AddRange(new InteractionInstance[]{browse,help,payment,directed});
  Check(sale.Prepare(),"customer preflight finishes before native synchronization");
  var receiver=sale.Receive(new SocialInteractionB.Definition("Chat","Atender cliente",false));
  Check(Queue.UnsafeCancellations==0,"yielding old actions never occurs under the native social lock");Check(receiver is BusinessSocialReceiver,"receiver uses protected business type and native SocialInteractionB contract");
  Check(((SocialInteractionB.Definition)receiver.InteractionDefinition).Key=="Chat","native animation action is preserved");
  Check(sale.Target.InteractionQueue.Cancelled.Contains(browse)&&sale.Target.InteractionQueue.Cancelled.Contains(help),"continuous browsing and help waits yield to seller");
  Check(!sale.Target.InteractionQueue.Cancelled.Contains(payment)&&!sale.Target.InteractionQueue.Cancelled.Contains(directed),"checkout and unrelated player orders are not cancelled");
  Check(RestaurantCustomers.Yields==1,"successful native receiver yields restaurant reading once");
  Check(AlarmManager.Global.Adds==0,"seller routing does not consume conversation timer");
  sale.Target.CurrentInteraction=receiver;sale.Actor.CurrentInteraction=sale;sale.Actor.HasFailure=true;Check(!sale.Begin()&&AlarmManager.Global.Adds==0,"a native cancellation callback is not successful synchronization");sale.Actor.HasFailure=false;Check(sale.Begin()&&AlarmManager.Global.Adds==0,"finite original scene replaces the Chat timeout after synchronization");Check(!sale.Actor.Finished,"routing never terminates a finite scene early");
  sale.Actor.Finished=false;sale.Actor.CurrentInteraction=new InteractionInstance();Check(AlarmManager.Global.Callback==null&&!sale.Actor.Finished,"no stale Chat timer can stop a later interaction");
  sale.BeginAllowed=false;Check(!sale.Begin()&&AlarmManager.Global.Adds==0,"failed native synchronization creates no timer");
  sale.NoReceiver=true;sale.Target.InteractionQueue.Actions.Add(browse);Check(sale.Receive(new SocialInteractionB.Definition("Chat","Atender",false))==null&&sale.Target.InteractionQueue.Actions.Contains(browse),"receiver creation failure leaves customer's activity alone");
  Check(RestaurantCustomers.Yields==1,"failed native receiver never yields restaurant reading");
  Console.WriteLine(checks+" business social flow assertions passed (production receiver and synchronization hook; native routing and animations require TS3)");
 }
}
namespace Elanvr.OpenForBusiness {
 public partial class BusinessSocial:SocialInteractionA{AlarmHandle mAttentionAlarm=AlarmHandle.kInvalidHandle;public SocialInteractionB Receive(InteractionDefinition d){return CreateSocialB(d);}public bool Begin(){return OnBeginSocialInteractionDone();}}
 public static class RestaurantCustomers{public static int Yields;public static void YieldToSales(Sim s){Yields++;}}public class Browse:InteractionInstance{}public class WaitForHelp:InteractionInstance{}public class Checkout:InteractionInstance{}
 public class BusinessSocialReceiver:SocialInteractionB {public new class Definition:SocialInteractionB.Definition{public Definition(string key,string name,bool carry):base(key,name,carry){}public override SocialInteractionB Make(){return new BusinessSocialReceiver{InteractionDefinition=this};}}}
}
namespace Sims3.Gameplay.Interactions{public class InteractionDefinition{}public class InteractionInstance{public InteractionDefinition InteractionDefinition;}public class Queue{public static bool Locked;public static int UnsafeCancellations;public List<InteractionInstance>Actions=new List<InteractionInstance>(),Cancelled=new List<InteractionInstance>();public List<InteractionInstance>InteractionList{get{return Actions;}}public void CancelInteraction(InteractionInstance a,bool succeeded){if(Locked)UnsafeCancellations++;Cancelled.Add(a);Actions.Remove(a);}}}
namespace Sims3.Gameplay.Actors{public class Sim{public class Description{public ulong SimDescriptionId;}public Description SimDescription=new Description();public ExitReason ExitReason;public bool HasFailure;public bool HasExitReason(ExitReason e){return HasFailure;}public InteractionInstance CurrentInteraction;public Queue InteractionQueue=new Queue();public bool Finished;public void AddExitReason(ExitReason reason){Finished=true;}}}
namespace Sims3.Gameplay.Socializing{
 public class SocialInteractionB:InteractionInstance{public class Definition:InteractionDefinition{public string Key,Name;public bool AllowCarryChild;public Definition(string key,string name,bool carry){Key=key;Name=name;AllowCarryChild=carry;}public virtual SocialInteractionB Make(){return new SocialInteractionB{InteractionDefinition=this};}}}
 public class SocialInteractionA:InteractionInstance{protected string mResultCode="None";public Sim Actor,Target;public bool BeginAllowed=true,NoReceiver;protected virtual bool OnBeginSocialInteractionDone(){return BeginAllowed;}protected virtual SocialInteractionB CreateSocialB(InteractionDefinition d){Queue.Locked=true;return NoReceiver?null:((SocialInteractionB.Definition)d).Make();}protected string GetInteractionName(){return "Atender al cliente";}}
}
namespace Sims3.SimIFace{public enum ExitReason{Finished,Default}public struct AlarmHandle{public static readonly AlarmHandle kInvalidHandle=new AlarmHandle();}public enum AlarmType{NeverPersisted}}
namespace Sims3.Gameplay.Utilities{public enum TimeUnit{Minutes}public class AlarmManager{public static AlarmManager Global=new AlarmManager();public int Adds;public Action Callback;public AlarmHandle AddAlarm(float minutes,TimeUnit unit,Action callback,string name,AlarmType type,object actor){Adds++;Callback=callback;return new AlarmHandle();}}}

namespace Elanvr.OpenForBusiness{
 public class Receipt{}public class StockData{}public class VisitData{public StockData Stock;public Receipt Receipt;public double NextAction;}
 public partial class BusinessSocial{private SocialInteractionB mPartner;public bool Prepare(){return PrepareCustomer();}private VisitData mTicketVisit,mRetailVisit;private Receipt mRetailReceipt;private StockData mRetailOffer;private ulong mRetailWanted;public enum Mode{Help,Show,Sell,HardSell,Discount,Dazzle,Manipulate}public class Definition:InteractionDefinition{public Mode Action;}}
 public static class Market{public static VisitData Visit(Sim sim){return null;}}
 public static class CustomerBehaviour{public static ulong HelpDesired(VisitData visit){return 0;}}
 public static class TicketBrowsing{public static bool BeginSales(VisitData visit,object owner,object receiver){return false;}public static void AttachReceiver(VisitData v,object owner,object receiver){}public static void SalesReady(VisitData visit,object owner){}}
 public class ClothingBrowse:InteractionInstance{}public class TicketUse:InteractionInstance{}
}

namespace Sims3.SimIFace{public static class Simulator{public static void Sleep(uint n){throw new System.Exception("unexpected yielding preflight");}}}

namespace Elanvr.OpenForBusiness{public class PetShopBrowse:InteractionInstance{}public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static void Trace(string s){}}}
