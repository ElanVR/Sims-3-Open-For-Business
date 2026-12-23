using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
class EmployeeDutyTests
{
 static int checks;static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
 static void Main()
 {
  Sim sim=new Sim();WorkerHold hold=new WorkerHold();
  EmployeeDuty.Acquire(sim,hold);hold.Held=true;Check(sim.Autonomy.DisabledCount==1&&!sim.Autonomy.AllowedToRunMetaAutonomy,"both autonomy levels disabled");
  for(int n=0;n<50;n++)EmployeeDuty.Acquire(sim,hold);Check(sim.Autonomy.DisabledCount==1,"repeated ticks do not leak locks");
  EmployeeDuty.Release(sim,hold);hold.Held=false;Check(sim.Autonomy.DisabledCount==0&&sim.Autonomy.AllowedToRunMetaAutonomy,"end shift restores state");
  EmployeeDuty.Release(sim,hold);Check(sim.Autonomy.DisabledCount==0,"double release balanced");
  sim.Autonomy.DisabledCount=2;sim.Autonomy.AllowedToRunMetaAutonomy=false;
  EmployeeDuty.Acquire(sim,hold);hold.Held=true;EmployeeDuty.Release(sim,hold);hold.Held=false;Check(sim.Autonomy.DisabledCount==2&&!sim.Autonomy.AllowedToRunMetaAutonomy,"other mods locks and original state preserved");
  sim.Autonomy.DisabledCount=0;sim.Autonomy.AllowedToRunMetaAutonomy=false;hold=new WorkerHold{Held=true,OriginalMeta=true};
  EmployeeDuty.Acquire(sim,hold);Check(sim.Autonomy.DisabledCount==1&&hold.OriginalMeta,"old saved hold gains local lock without overwriting original");EmployeeDuty.Release(sim,hold);hold.Held=false;Check(sim.Autonomy.DisabledCount==0&&sim.Autonomy.AllowedToRunMetaAutonomy,"old saved hold released correctly");
  for(int n=0;n<10;n++){EmployeeDuty.Acquire(sim,hold);hold.Held=true;EmployeeDuty.Release(sim,hold);hold.Held=false;}
  Check(sim.Autonomy.DisabledCount==0&&sim.Autonomy.AllowedToRunMetaAutonomy,"repeated breaks and returns balanced");
  InteractionInstance distraction=new Native.Chat{Autonomous=true},work=new WorkAction{Autonomous=true},craft=new Native.Craft{Autonomous=false},fire=new Native.ReactToFire{Autonomous=true},hospital=new Native.GoToHospital{Autonomous=true};
  sim.InteractionQueue.InteractionList.AddRange(new[]{distraction,work,craft,fire,hospital});EmployeeDuty.CancelDistractions(sim);
  Check(sim.InteractionQueue.Cancelled.Count==1&&sim.InteractionQueue.Cancelled[0]==distraction,"only ordinary autonomous distraction cancelled");
  sim.InteractionQueue=new Queue();var chat=new Native.Chat{Autonomous=false};var meal=new Native.EatMeal{Autonomous=true};sim.InteractionQueue.InteractionList.AddRange(new InteractionInstance[]{chat,meal});EmployeeDuty.CancelDistractions(sim);Check(sim.InteractionQueue.Cancelled.Contains(chat)&&!sim.InteractionQueue.Cancelled.Contains(meal),"directed social blocked; urgent meal continues");
  Sim visitor=new Sim();sim.LotCurrent=new Sims3.Gameplay.Core.Lot();sim.LotCurrent.Sims.AddRange(new[]{sim,visitor});var incoming=new Native.Chat{Target=sim};var otherTarget=new Native.Chat{Target=visitor};var rescue=new Native.ReactToFire{Target=sim};visitor.InteractionQueue.InteractionList.AddRange(new InteractionInstance[]{incoming,otherTarget,rescue});EmployeeDuty.CancelIncomingSocials(sim);Check(visitor.InteractionQueue.Cancelled.Count==1&&visitor.InteractionQueue.Cancelled[0]==incoming,"only ordinary socials targeting worker blocked");
  EmployeeDuty.CancelIncomingSocials(null);EmployeeDuty.CancelIncomingSocials(new Sim());Check(visitor.InteractionQueue.Cancelled.Count==1,"missing worker/lot safe");
  Check(!EmployeeDuty.UrgentNeed(sim),"healthy employee stays on duty");sim.Motives.Values[Sims3.Gameplay.Autonomy.CommodityKind.Bladder]=-80;Check(EmployeeDuty.UrgentNeed(sim),"urgent bladder requests break");sim.Motives.Values[Sims3.Gameplay.Autonomy.CommodityKind.Bladder]=-20;Check(!EmployeeDuty.UrgentNeed(sim),"recovered need permits immediate resumption");sim.Motives.Values[Sims3.Gameplay.Autonomy.CommodityKind.Hygiene]=-90;Check(EmployeeDuty.UrgentNeed(sim),"urgent hygiene allowed");
  hold=new WorkerHold{BreakActive=true,OriginalMeta=true};sim.Autonomy.AllowedToRunMetaAutonomy=false;sim.Autonomy.DisabledCount=0;EmployeeDuty.Acquire(sim,hold);Check(hold.OriginalMeta&&sim.Autonomy.DisabledCount==1,"resume preserves pre-shift world-autonomy state");hold.Held=true;hold.BreakActive=false;EmployeeDuty.Release(sim,hold);Check(sim.Autonomy.AllowedToRunMetaAutonomy&&sim.Autonomy.DisabledCount==0,"dismissal after needs break restores original state");
  EmployeeDuty.Acquire(null,hold);EmployeeDuty.Release(null,hold);EmployeeDuty.CancelDistractions(null);Check(sim.Autonomy.DisabledCount==0,"missing Sim safe during cleanup");
  sim.InteractionQueue=new Queue();var workout=new Native.Craft{Autonomous=false,PriorityLevel=InteractionPriorityLevel.Autonomous};var important=new Native.Craft{Autonomous=false,PriorityLevel=InteractionPriorityLevel.High};var urgent=new Native.GoToHospital{Autonomous=false,PriorityLevel=InteractionPriorityLevel.Autonomous};sim.InteractionQueue.InteractionList.AddRange(new InteractionInstance[]{workout,important,urgent});EmployeeDuty.CancelDistractions(sim);Check(sim.InteractionQueue.Cancelled.Contains(workout),"Leon native autonomous-priority workout yields despite false Autonomous flag");Check(!sim.InteractionQueue.Cancelled.Contains(important)&&!sim.InteractionQueue.Cancelled.Contains(urgent),"directed high priority work and emergencies preserved");
  Console.WriteLine(checks+" employee duty assertions passed (production control; simulator doubles only)");
 }
}
namespace Sims3.SimIFace{public class PersistableAttribute:Attribute{}}
namespace Sims3.Gameplay.Interactions{
 public enum InteractionPriorityLevel{Zero,Autonomous,UserDirected,High} public class InteractionPriority{public InteractionPriorityLevel Level;} public class InteractionInstance{public bool Autonomous;public object Target;public InteractionPriorityLevel PriorityLevel=InteractionPriorityLevel.UserDirected;public InteractionPriority GetPriority(){return new InteractionPriority{Level=PriorityLevel};}}
 public class Queue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>(),Cancelled=new List<InteractionInstance>();public void CancelInteraction(InteractionInstance i,bool force){Cancelled.Add(i);InteractionList.Remove(i);}}
}
namespace Sims3.Gameplay.Actors{
 public class Autonomy{public int DisabledCount;public bool AllowedToRunMetaAutonomy=true;public void IncrementAutonomyDisabled(){DisabledCount++;}public void DecrementAutonomyDisabled(){if(DisabledCount>0)DisabledCount--;}}
 public class Sim{public Motives Motives=new Motives();public Sims3.Gameplay.Core.Lot LotCurrent;public Autonomy Autonomy=new Autonomy();public Queue InteractionQueue=new Queue();}
}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Energy,Hunger,Bladder,Hygiene}}
namespace Sims3.Gameplay.Actors{public class Motives{public Dictionary<Sims3.Gameplay.Autonomy.CommodityKind,float> Values=new Dictionary<Sims3.Gameplay.Autonomy.CommodityKind,float>();public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind k){return Values.ContainsKey(k)?Values[k]:0;}}}
namespace Sims3.Gameplay.Core{public class Lot{public List<Sim> Sims=new List<Sim>();public List<Sim> GetSims(){return Sims;}}}
namespace Sims3.Gameplay.Socializing{public class SocialInteraction:InteractionInstance{}}
namespace Elanvr.OpenForBusiness{public class WorkAction:InteractionInstance{}}
namespace Native{public class Chat:Sims3.Gameplay.Socializing.SocialInteraction{}public class EatMeal:InteractionInstance{}public class Craft:InteractionInstance{}public class ReactToFire:Sims3.Gameplay.Socializing.SocialInteraction{}public class GoToHospital:InteractionInstance{}}
