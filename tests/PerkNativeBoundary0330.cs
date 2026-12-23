// Controllable engine boundary. Compiled into its own assembly so production
// influence classification still excludes definitions from the mod assembly.
using System;using System.Collections.Generic;
namespace Sims3.SimIFace.CAS{[Flags]public enum CASAGSAvailabilityFlags{None=0,HumanAgeMask=1}}
namespace Sims3.SimIFace {
 [AttributeUsage(AttributeTargets.Class|AttributeTargets.Struct)]public class PersistableAttribute:Attribute{}
 public class DoesntRequireTuningAttribute:Attribute{}
 public enum ProductVersion{BaseGame}public class ResetException:Exception{}
 public enum ExitReason{Default}public static class GameUtils{public static int GetCurrentWorld(){return 1;}}
}
namespace Sims3.UI {public delegate string GreyedOutTooltipCallback();}
namespace Sims3.Gameplay {public class Empty{}}
namespace Sims3.Gameplay.Interfaces {public class Empty{}}
namespace Sims3.Gameplay.Autonomy {public enum CommodityKind{Hunger,Energy,Bladder,Fun,Social,Hygiene}public class Motives{public float[] Values=new float[6];public float GetValue(CommodityKind k){return Values[(int)k];}public void SetValue(CommodityKind k,float f){Values[(int)k]=f;}}}
namespace Sims3.Gameplay.Abstracts {
 using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Actors;
 public class ItemComponent{public List<InteractionObjectPair>InteractionsInventory=new List<InteractionObjectPair>();}
 public class GameObject{public bool HasBeenDestroyed;public ulong ObjectId;public Sims3.Gameplay.Core.Lot LotCurrent;public List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();public ItemComponent ItemComp=new ItemComponent();public void AddInteraction(InteractionDefinition d){Interactions.Add(new InteractionObjectPair(d,this));}public void AddInventoryInteraction(InteractionDefinition d){ItemComp.InteractionsInventory.Add(new InteractionObjectPair(d,this));}public void RemoveInteractionByType(InteractionDefinition d){int n=Interactions.FindIndex(delegate(InteractionObjectPair p){return p.InteractionDefinition.GetType()==d.GetType();});if(n>=0)Interactions.RemoveAt(n);}}
}
namespace Sims3.Gameplay.Core {public class Lot{public ulong LotId=7;public List<Sims3.Gameplay.Abstracts.GameObject> Objects=new List<Sims3.Gameplay.Abstracts.GameObject>();public List<Sims3.Gameplay.Actors.Sim> GetSims(){return Objects.FindAll(delegate(Sims3.Gameplay.Abstracts.GameObject o){return o is Sims3.Gameplay.Actors.Sim;}).ConvertAll<Sims3.Gameplay.Actors.Sim>(delegate(Sims3.Gameplay.Abstracts.GameObject o){return (Sims3.Gameplay.Actors.Sim)o;});}public List<T> GetObjects<T>()where T:class{List<T>r=new List<T>();foreach(object o in Objects)if(o is T)r.Add(o as T);return r;}}}
namespace Sims3.Gameplay.CAS {
 public class Household{}
 public class SimDescription{public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();public ulong SimDescriptionId;public string FullName="Sim";public bool IsHuman=true,IsDead,TeenOrAbove=true,ChildOrAbove=true;public Sims3.Gameplay.Actors.Sim CreatedSim;public CareerManager CareerManager=new CareerManager();public static SimDescription Find(ulong id){SimDescription d;All.TryGetValue(id,out d);return d;}}
 public class CareerManager{public School School=new School();}public class School{public Sims3.Gameplay.Objects.Miscellaneous.Homework OwnersHomework;}
}
namespace Sims3.Gameplay.Actors {
 using Sims3.Gameplay.CAS;using Sims3.Gameplay.ActorSystems;using Sims3.Gameplay.Interactions;
 public class MoodManager{public float MoodValue;}
 public class Sim:Sims3.Gameplay.Abstracts.GameObject{public SimDescription SimDescription;public bool IsSelectable;public MoodManager MoodManager=new MoodManager();public string FullName="Sim";public Queue InteractionQueue=new Queue();public InteractionInstance CurrentInteraction;public Sims3.Gameplay.Autonomy.Motives Motives=new Sims3.Gameplay.Autonomy.Motives();public BuffManager BuffManager=new BuffManager();}
}
namespace Sims3.Gameplay.ActorSystems {
 public enum TraitNames{None}public enum BuffNames:ulong{None}public enum MoodAxis{Happy}public enum Origin{None}
 public class Buff{public class BuffData{public Sims3.SimIFace.CAS.CASAGSAvailabilityFlags mAvailabilityFlags;public List<TraitNames>mNeededTraitList;public List<Sims3.Gameplay.Socializing.SocialManager.SocialEffectiveness>mIncreasedEffectivenessList,mReducedEffectivenessList;public string[]mFacialIdles;public BuffNames mBuffGuid;public string mBuffName,mDescription,mThumbString;public object mThumbKey;public int mEffectValue,mTimeoutSimMinutes;public MoodAxis mAxisEffected;public Sims3.SimIFace.ProductVersion mProductVersion;}public BuffData Data;public Buff(BuffData d){Data=d;}public int EffectValue{get{return Data.mEffectValue;}}public object ThumbKey;public string ThumbString;public BuffInstance CreateBuffInstance(){return new BuffInstance{mBuff=this};}}
 public class BuffInstance{public Buff mBuff;}
 public class BuffManager{public static Dictionary<ulong,BuffInstance>BuffDictionary=new Dictionary<ulong,BuffInstance>();public Dictionary<BuffNames,float>Active=new Dictionary<BuffNames,float>();public bool HasElement(BuffNames n){return Active.ContainsKey(n);}public void AddElement(BuffNames n,float m,MoodAxis a,Origin o){Buff.BuffData data=BuffDictionary[(ulong)n].mBuff.Data;if(data.mAvailabilityFlags==0)return;if(data.mIncreasedEffectivenessList==null||data.mReducedEffectivenessList==null)throw new NullReferenceException("Native AddBuff enumerates both effectiveness lists");Active[n]=m;}public void RemoveElement(BuffNames n){Active.Remove(n);}}
}
namespace Sims3.Gameplay.DreamsAndPromises {public class ActiveDreamNode{public double AchievementPoints;}}
namespace Sims3.Gameplay.EventSystem {
 using Sims3.Gameplay.Actors;using Sims3.Gameplay.DreamsAndPromises;using Sims3.Gameplay.Socializing;
 public enum EventTypeId{kPromisedDreamCompleted,kRelationshipChanged,kRelationshipLTRChanged}public enum ListenerAction{Keep}public class Event{public Sim Actor;}public class DreamEvent:Event{public bool IsFullfilled;public ActiveDreamNode ActiveDreamNode;}public class RelationshipEvent:Event{public Relationship Relationship;}
 public class EventListener{public EventTypeId Kind;public Func<Event,ListenerAction>Callback;}
 public static class EventTracker{public static List<EventListener> List=new List<EventListener>();public static EventListener AddListener(EventTypeId k,Func<Event,ListenerAction> f){EventListener e=new EventListener{Kind=k,Callback=f};List.Add(e);return e;}public static void RemoveListener(EventListener l){List.Remove(l);}public static void Send(EventTypeId k,Event e){foreach(EventListener l in List.ToArray())if(l.Kind==k)l.Callback(e);}}
}
namespace Sims3.Gameplay.Socializing {
 using Sims3.Gameplay.CAS;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;
 public class SocialManager{public enum SocialEffectiveness{None}}
 public class LongTermRelationship{public float Liking;public void UpdateLiking(float v){Liking+=v;}}
 public class Relationship{public static List<Relationship> All=new List<Relationship>();public SimDescription A,B;public bool Known,Friend;public LongTermRelationship LTR=new LongTermRelationship();public bool AreFriendsOrRomantic(){return Friend;}public SimDescription GetOtherSimDescription(SimDescription d){return A==d?B:A;}public static IEnumerable<Relationship>GetRelationships(SimDescription d){return All.FindAll(delegate(Relationship r){return r.A==d||r.B==d;});}public static bool AreStrangers(SimDescription a,SimDescription b){Relationship r=Get(a,b,false);return r==null||!r.Known;}public static Relationship Get(SimDescription a,SimDescription b,bool create){Relationship r=All.Find(delegate(Relationship x){return x.A==a&&x.B==b||x.B==a&&x.A==b;});if(r==null&&create){r=new Relationship{A=a,B=b};All.Add(r);}return r;}public static Relationship Get(Sim a,Sim b,bool create){return Get(a.SimDescription,b.SimDescription,create);}public void MakeAcquaintances(){Known=true;}}
 public class SocialInteractionA:InteractionInstance{public Sim Actor,Target;public void Init(ref InteractionInstanceParameters p){Actor=p.Actor;Target=p.Pair.Target as Sim;InteractionDefinition=p.Pair.InteractionDefinition;}protected virtual bool Run(){return NativeSocial.Result;}public class Definition:InteractionDefinition{public string ActionKey;public Definition(string k,string[] path,object x,bool b){ActionKey=k;}protected virtual string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return ActionKey;}protected virtual InteractionInstance CreateInstance(ref InteractionInstanceParameters p){return new InteractionInstance();}protected virtual bool Test(Sim a,Sim t,bool auto,ref Sims3.UI.GreyedOutTooltipCallback tip){return true;}protected virtual void AddInteractions(InteractionObjectPair p,Sim a,Sim t,List<InteractionObjectPair> rows){rows.Add(p);}public override void AddInteractions(InteractionObjectPair p,Sim a,List<InteractionObjectPair> rows){AddInteractions(p,a,p.Target as Sim,rows);}}}
 public static class NativeSocial{public static bool Result=true;}
}
namespace Sims3.Gameplay.Interactions {
 using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.UI;
 public enum InteractionPriorityLevel{UserDirected}public struct InteractionPriority{public InteractionPriority(InteractionPriorityLevel l){}}
 public enum InteractionTestResult{Pass,GenericFail}public delegate void Callback(Sim s,float v);
 public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;public GameObject Target;public InteractionObjectPair(InteractionDefinition d,GameObject t){InteractionDefinition=d;Target=t;}}
 public struct InteractionInstanceParameters{public InteractionObjectPair Pair;public Sim Actor;public InteractionInstanceParameters(InteractionObjectPair p,Sim a,InteractionPriority pr,bool auto,bool cancel){Pair=p;Actor=a;}}
 public class InteractionInstance{public InteractionDefinition InteractionDefinition;public Callback Completed,Failed;public void Complete(Sim s){if(Completed!=null)Completed(s,0);}public void Fail(Sim s){if(Failed!=null)Failed(s,0);}}
 public class InteractionDefinition{public virtual string[] GetPath(bool female){return new string[0];}public bool Eligible=true;public virtual void AddInteractions(InteractionObjectPair p,Sim a,List<InteractionObjectPair> rows){rows.Add(p);}public virtual InteractionTestResult Test(ref InteractionInstanceParameters p,ref GreyedOutTooltipCallback tip){return Eligible?InteractionTestResult.Pass:InteractionTestResult.GenericFail;}public virtual InteractionInstance CreateInstanceWithCallbacks(GameObject t,Sim a,InteractionPriority p,bool auto,bool c,Callback start,Callback completed,Callback failed){return new InteractionInstance{InteractionDefinition=this,Completed=completed,Failed=failed};}}
 public class Queue{public bool Accept=true;public List<InteractionInstance>InteractionList=new List<InteractionInstance>();public bool AddNext(InteractionInstance a){if(!Accept)return false;InteractionList.Add(a);return true;}public void CancelInteraction(InteractionInstance a,bool b){InteractionList.Remove(a);a.Fail(null);}}
 public class NativeCleanDefinition:InteractionDefinition{}public class NativeRepairDefinition:InteractionDefinition{}public class NativeCookFoodDefinition:InteractionDefinition{}
}
namespace Sims3.Gameplay.Objects.Miscellaneous {public class Homework:Sims3.Gameplay.Abstracts.GameObject{public List<Sims3.Gameplay.Interactions.InteractionObjectPair>GetAllInventoryInteractionsForActor(Sims3.Gameplay.Actors.Sim s){return Interactions;}}}
namespace Sims3.Gameplay.Objects.Electronics {public class Phone:Sims3.Gameplay.Abstracts.GameObject{}}
namespace Sims3.Gameplay {public static class Queries{public static List<T>GetObjects<T>()where T:class{List<T>r=new List<T>();foreach(var d in Sims3.Gameplay.CAS.SimDescription.All.Values)if(d.CreatedSim is T)r.Add(d.CreatedSim as T);return r;}}}
