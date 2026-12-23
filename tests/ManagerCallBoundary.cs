using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;
namespace Sims3.Gameplay{[Flags]public enum ExitReason{None=0,Canceled=1,FailedToStart=2,MoodFailure=4,ObjectStateChanged=8,StageComplete=16,Default=31}}
namespace Sims3.Gameplay.Autonomy{public class DoesntRequireTuning:Attribute{}public class InteractionObjectPair{}}
namespace Sims3.SimIFace{public delegate string GreyedOutTooltipCallback();}
namespace Sims3.Gameplay.Interactions{
 public class InteractionInstance{}
 public enum InteractionPriorityLevel{UserDirected}public class InteractionPriority{public InteractionPriority(InteractionPriorityLevel level){}}
 public class Stage{}public class TimedStage:Stage{public int Minutes;public TimedStage(string name,int minutes,bool a,bool b,bool c){Minutes=minutes;}}
 public class Queue{public bool Accept=true;public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public bool Add(InteractionInstance value){if(!Accept)return false;InteractionList.Add(value);return true;}}
}
namespace Sims3.Gameplay.Actors{
 public class Inventory{public object Phone;public T Find<T>()where T:class{return Phone as T;}}
 public class Lot{public List<object> Objects=new List<object>();public IEnumerable<T> GetObjects<T>(){foreach(object value in Objects)if(value is T)yield return (T)value;}}
 public class Sim{public const float kWaitForExitReasonDefaultTime=1;public bool HasBeenDestroyed,Owns=true;public Inventory Inventory=new Inventory();public Lot LotCurrent=new Lot();public Sims3.Gameplay.Interactions.Queue InteractionQueue=new Sims3.Gameplay.Interactions.Queue();public Sims3.Gameplay.ExitReason Reason;public Action Step;public bool HasExitReason(Sims3.Gameplay.ExitReason reason){return (Reason&reason)!=0;}public void AddExitReason(Sims3.Gameplay.ExitReason reason){Reason|=reason;}public bool WaitForExitReason(float wait,Sims3.Gameplay.ExitReason reason){Bootstrap.Now++;if(Step!=null)Step();return HasExitReason(reason);}}
}
namespace Sims3.Gameplay.Objects.Electronics{
 using Sims3.Gameplay;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Autonomy;using Sims3.SimIFace;
 public class Phone{public bool HasBeenDestroyed,Usable=true;public bool IsUsableBy(Sim actor){return Usable;}
  public abstract class Call:InteractionInstance{
   public Sim Actor;public Phone Target;public TimedStage Stage;public bool Started;
   public abstract class CallDefinition<T>where T:Call,new(){protected abstract string GetInteractionName(Sim a,Phone t,InteractionObjectPair pair);protected virtual bool Test(Sim a,Phone t,bool auto,ref GreyedOutTooltipCallback tip){return true;}public T CreateInstance(Phone p,Sim a,InteractionPriority priority,bool auto,bool c){return new T{Actor=a,Target=p};}}
   public enum DialBehavior{DoNotPick,Pickup}public enum ConversationBehavior{Chat,JustHangUp}
   protected virtual DialBehavior GetDialBehavior(){return DialBehavior.Pickup;}protected abstract ConversationBehavior OnCallConnected();protected virtual void OnCallFinished(){}protected virtual void OnPhoneFinished(){}
   public string GetInteractionName(){return "Consultar gerente";}protected void SetStages(Stage[] stages){Stage=(TimedStage)stages[0];}protected void StartStages(){Started=true;}protected void UpdateLoop(){}
   // Explicit native boundary: actual Phone.Call.Run owns the native scene.
   // This executes its callback order, not native handset/routing/render.
   public void Execute(){if(GetDialBehavior()==DialBehavior.DoNotPick)return;if(OnCallConnected()==ConversationBehavior.Chat)OnCallFinished();OnPhoneFinished();}
  }
 }
 public class PhoneCell:Phone{}
}
namespace Sims3.UI{public static class SimpleMessageDialog{public static int Count;public static void Show(string title,string text){Count++;}}}
namespace Elanvr.OpenForBusiness{
 using Sims3.Gameplay.Actors;
 public class BusinessData{public string Name="Shop";public int Rank;public bool Valid=true,Managed=true,Due=true;}
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1,Notices;public static double Now;public static void Notify(Sim actor,string message,bool error){Notices++;}}
 public static class Registry{public static bool Owns(Sim actor,BusinessData b){return actor.Owns;}}
 public static class ManagerRules{public static int CheckInMinutes(int rank){return 3;}}
 public static class BusinessManagers{public static int Checked;public static bool CanCheckIn(Sim actor){return actor!=null&&!actor.HasBeenDestroyed&&actor.Owns;}public static bool Valid(BusinessData b){return b!=null&&b.Valid;}public static bool HasAssignedManager(BusinessData b){return b.Managed;}public static bool CheckInDue(BusinessData b){return b.Due;}public static bool CallAvailable(BusinessData b){return HasAssignedManager(b)&&CheckInDue(b);}public static bool CheckIn(Sim actor,BusinessData b){Checked++;b.Due=false;return true;}public static string Report(BusinessData b){return "report";}}
}
