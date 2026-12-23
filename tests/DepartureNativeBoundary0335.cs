// Engine boundary in a separate assembly: production excludes its own actions.
using System;using System.Collections.Generic;
namespace Sims3.SimIFace{[AttributeUsage(AttributeTargets.Class|AttributeTargets.Field)]public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool b){}}public class ResetException:Exception{}}
namespace Sims3.Gameplay.Interfaces{public class Empty{}}
namespace Sims3.Gameplay.Abstracts{public class GameObject{public bool HasBeenDestroyed;public Sims3.Gameplay.Core.Lot LotCurrent;}}
namespace Sims3.Gameplay.CAS{public class Household{public static Household ActiveHousehold=new Household();}public class SimDescription{public ulong SimDescriptionId;public bool IsDead;}}
namespace Sims3.Gameplay.ActorSystems
{
 public enum BuffNames{OnFire}public class BuffManager{public bool OnFire;public bool HasElement(BuffNames n){return OnFire;}}
 public class SituationComponent{public List<object>Situations=new List<object>();}
 public class Autonomy{public bool AllowedToRunMetaAutonomy;public SituationComponent SituationComponent=new SituationComponent();}
 public class InteractionQueue
 {
  public delegate void QueueChangedCallback();public event QueueChangedCallback QueueChanged;
  public List<Sims3.Gameplay.Interactions.InteractionInstance>InteractionList=new List<Sims3.Gameplay.Interactions.InteractionInstance>();
  public Action<Sims3.Gameplay.Interactions.InteractionInstance> AfterCancel;public bool Accept=true;public int Adds,Cancels;
  public bool Add(Sims3.Gameplay.Interactions.InteractionInstance i){if(!Accept)return false;Adds++;InteractionList.Add(i);if(QueueChanged!=null)QueueChanged();return true;}
  public void CancelInteraction(Sims3.Gameplay.Interactions.InteractionInstance i,bool succeeded){Cancels++;i.Cancelled=true;if(QueueChanged!=null)QueueChanged();InteractionList.Remove(i);if(AfterCancel!=null)AfterCancel(i);}
 }
}
namespace Sims3.Gameplay.Actors
{
 public class Sim:Sims3.Gameplay.Abstracts.GameObject
 {public ulong ObjectId;public bool IsSelectable;public Sims3.Gameplay.CAS.Household Household=new Sims3.Gameplay.CAS.Household();public Sims3.Gameplay.CAS.SimDescription SimDescription=new Sims3.Gameplay.CAS.SimDescription();public Sims3.Gameplay.ActorSystems.BuffManager BuffManager=new Sims3.Gameplay.ActorSystems.BuffManager();public Sims3.Gameplay.ActorSystems.Autonomy Autonomy=new Sims3.Gameplay.ActorSystems.Autonomy();public Sims3.Gameplay.ActorSystems.InteractionQueue InteractionQueue=new Sims3.Gameplay.ActorSystems.InteractionQueue();public Sims3.Gameplay.Interactions.InteractionInstance CurrentInteraction;public Sims3.Gameplay.Core.Lot LotHome=new Sims3.Gameplay.Core.Lot();public void RemoveRole(object s){Autonomy.SituationComponent.Situations.Remove(s);}public void RemoveSimGreetedOnLot(Sims3.Gameplay.Core.Lot lot){}}
}
namespace Sims3.Gameplay.Interactions
{
 public enum InteractionPriorityLevel{Autonomous,UserDirected,High}public struct InteractionPriority{public InteractionPriorityLevel Level;public InteractionPriority(InteractionPriorityLevel l){Level=l;}}
 public class InteractionInstance{public Sims3.Gameplay.Abstracts.GameObject Target;public InteractionDefinition InteractionDefinition;public bool Autonomous,Cancelled,CancellableByPlayer=true;public InteractionPriority Priority=new InteractionPriority(InteractionPriorityLevel.UserDirected);public InteractionPriority GetPriority(){return Priority;}}
 public class InteractionDefinition{public Type Kind=typeof(Sims3.Gameplay.Core.GoHome);public int Factories;public virtual InteractionInstance CreateInstance(Sims3.Gameplay.Abstracts.GameObject t,Sims3.Gameplay.Actors.Sim a,InteractionPriority p,bool auto,bool cancel){Factories++;InteractionInstance next=(InteractionInstance)Activator.CreateInstance(Kind);next.Target=t;next.InteractionDefinition=this;next.Autonomous=auto;next.CancellableByPlayer=cancel;next.Priority=p;return next;}}
}
namespace Sims3.Gameplay.Core
{
 public class Lot:Sims3.Gameplay.Abstracts.GameObject{public ulong LotId;}
 public class GoHome:Sims3.Gameplay.Interactions.InteractionInstance{public static Sims3.Gameplay.Interactions.InteractionDefinition Singleton=new Sims3.Gameplay.Interactions.InteractionDefinition();}
 public class GoToLot:Sims3.Gameplay.Interactions.InteractionInstance{}public class VisitCommunityLot:Sims3.Gameplay.Interactions.InteractionInstance{}
}
namespace Sims3.Gameplay.Careers{public class WorkInRabbitHole:Sims3.Gameplay.Interactions.InteractionInstance{}}
namespace Native{public class GoHereVisit:Sims3.Gameplay.Core.VisitCommunityLot{}public class ReactToFire:Sims3.Gameplay.Interactions.InteractionInstance{}public class ReadBook:Sims3.Gameplay.Interactions.InteractionInstance{}}
