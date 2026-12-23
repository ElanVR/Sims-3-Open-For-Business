using System;using System.Collections.Generic;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.SimIFace;
class BusinessSceneProtocol0340
{
 static int checks;static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
 static Probe New(){Bootstrap.Ready=true;Bootstrap.Generation=2;StateMachineClient.Log.Clear();StateMachineClient.Hook=null;StateMachineClient.Throw=false;object lot=new object();Probe probe=new Probe{Actor=new Sim{LotCurrent=lot},Target=new Sim{LotCurrent=lot}};probe.Actor.CurrentInteraction=probe;return probe;}
 static void Main(){Probe p=New();p.Target.AddExitReason(ExitReason.CanceledByScript);Check(p.Play("SalesBasicAccept"),"old cancelled Browse flags must reach native receiver initialization");
 p=New();StateMachineClient.Hook=delegate{p.Target.AddExitReason(ExitReason.CanceledByScript);};Check(!p.Play("SalesBasicAccept"),"new receiver cancellation still prevents commit");
 p=New();Check(p.Play("SalesBasicAccept")&&p.Finishes==1&&p.Waits==1&&p.Ended&&p.Success,"completed source scene synchronizes and commits once");Check(StateMachineClient.Log.Contains("ElanvrOFB0340SalesBasicAcceptAdult:Start")&&StateMachineClient.Log.Contains("dispose"),"original finite graph, not Chat, owns playback");
 p=New();p.Target.SimDescription.Child=true;Check(p.Play("CheerReject")&&StateMachineClient.Log.Contains("ElanvrOFB0340CheerRejectChild:Start"),"child receiver uses explicit age recipe");
 p=New();Check(p.Play("SalesShowAcceptAndShowPoint")&&p.Finishes==1&&p.Waits==1&&Count(":Start")==1&&Count(":LoopFollow")==1,"show request and pointing share one linked social");
 p=New();p.AllowBegin=false;Check(!p.Play("OrderAccept")&&p.Finishes==0&&Count(":Start")==0,"failed route starts no scene and no commit");
 p=New();Check(!p.Choose(delegate{return null;})&&p.Finishes==0&&p.Copies==1&&Count(":Start")==0,"cancelled modal releases receiver without applying command");
 p=New();StateMachineClient.Hook=delegate{p.Actor.AddExitReason(ExitReason.UserCanceled);};Check(!p.Play("ManipulateAccept")&&!p.Success&&p.Copies==1&&p.Finishes==0,"cancel during source clip cannot apply manipulation");
 p=New();StateMachineClient.Hook=delegate{Bootstrap.Generation++;};Check(!p.Play("ResumeAccept")&&!p.Success&&p.Finishes==0,"world replacement cannot commit");
 p=New();StateMachineClient.Hook=delegate{p.Target.CurrentInteraction=new SocialInteractionB();};Check(!p.Play("CheerAccept")&&p.Finishes==0,"replaced receiver cannot finish someone else's interaction");
 p=New();StateMachineClient.Throw=true;bool threw=false;try{p.Play("FireAngry");}catch(InvalidOperationException){threw=true;}Check(threw&&p.Copies==1&&StateMachineClient.Log.Contains("dispose")&&p.Ended&&!p.Success,"scene exception balances commodities and native receiver");
 p=New();p.Actor.AddExitReason(ExitReason.UserCanceled);Check(!p.Play("OrderAccept")&&Count(":Start")==0,"cancel before route starts no animation");
 p=New();Check(!p.Choose(delegate{p.Target.LotCurrent=new object();return "OrderAccept";})&&Count(":Start")==0,"modal moving target to another lot prevents command");
 Console.WriteLine(checks+" production scene protocol assertions passed; simulated native boundary, no render claim");}
 static int Count(string text){return StateMachineClient.Log.FindAll(delegate(string s){return s.EndsWith(text);}).Count;}
 class Probe:OriginalBusinessSocial{public bool Play(string label){return OriginalScene(label);}public bool Choose(OriginalSceneSelector choose){return OriginalScene(choose,null);}}
}
namespace Sims3.Gameplay{public class Empty{}}
namespace Sims3.Gameplay.Autonomy{public class Empty{}}
namespace Sims3.Gameplay.Interactions{public class InteractionDefinition{}public class InteractionInstance{}}
namespace Sims3.Gameplay.Actors{public class Description{public bool Child;public ulong SimDescriptionId;}public class Sim{public Description SimDescription=new Description();public object LotCurrent;public bool HasBeenDestroyed;public InteractionInstance CurrentInteraction;ExitReason Reasons;public ExitReason ExitReason{get{return Reasons;}}public void ClearExitReasons(){Reasons=0;}public bool HasExitReason(ExitReason reason){return (Reasons&reason)!=0;}public void AddExitReason(ExitReason reason){Reasons|=reason;}}}
namespace Sims3.Gameplay.Socializing{
 public class SocialInteractionB:InteractionInstance{public class Definition:InteractionDefinition{}}
 public class SocialInteractionA:InteractionInstance{
  public Sim Actor,Target;public bool AllowBegin=true,Ended,Success;public int Finishes,Waits,Copies;
  protected virtual SocialInteractionB CreateSocialB(InteractionDefinition definition){return new SocialInteractionB();}
  protected bool BeginSocialInteraction(InteractionDefinition definition,bool pair,float distance,bool call){if(!AllowBegin)return false;Target.ClearExitReasons();Target.CurrentInteraction=CreateSocialB(definition);return true;}
  protected void BeginCommodityUpdates(){}protected void EndCommodityUpdates(bool success){Ended=true;Success=success;}protected void FinishLinkedInteraction(){Finishes++;}protected void WaitForSyncComplete(){Waits++;}protected void CopyExitReasonToLinkedInteraction(){Copies++;}protected string GetInteractionName(){return "command";}
 }
}
namespace Sims3.SimIFace{
 [AttributeUsage(AttributeTargets.Field)]public class PersistableAttribute:Attribute{public PersistableAttribute(bool value){}}
 [Flags]public enum ExitReason{Finished=1,Canceled=2,UserCanceled=4,CanceledByScript=8,RouteFailed=16,SynchronizationFailed=32,InterruptionRequested=64}
 public class SacsErrorException:Exception{}
 public class StateMachineClient:IDisposable{
  public static List<string> Log=new List<string>();public static Action Hook;public static bool Throw;public bool UseActorBridgeOrigins=true;string Name;
  public static StateMachineClient Acquire(Sim actor,string name){return new StateMachineClient{Name=name};}public void SetActor(string role,Sim actor){}public void EnterState(string role,string state){}
  public void RequestState(bool wait,string role,string state){Log.Add(Name+":"+state);if(state=="Start"){if(Hook!=null)Hook();if(Throw)throw new InvalidOperationException();}}public void FlushEventQueue(){}public void Reset(){Log.Add("reset");}public void Dispose(){Log.Add("dispose");}
 }
}
namespace Elanvr.OpenForBusiness{public static class Bootstrap{public static bool Ready;public static int Generation;public static void Trace(string text){}public static void Error(string where,Exception ex){throw ex;}}public class BusinessSocialReceiver:SocialInteractionB{public new class Definition:SocialInteractionB.Definition{public Definition(string key,string name,bool carry){}}}}

namespace Elanvr.OpenForBusiness{public static class BusinessAnimationHandoff{public static bool Idle(Sim actor,int generation){return Bootstrap.Ready&&Bootstrap.Generation==generation;}}}
