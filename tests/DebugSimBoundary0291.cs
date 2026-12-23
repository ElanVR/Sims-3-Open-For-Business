using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
namespace Sims3.Gameplay{}
namespace Sims3.SimIFace{public class ResetException:Exception{}}
namespace Sims3.Gameplay.Autonomy{[AttributeUsage(AttributeTargets.Class)]public class DoesntRequireTuningAttribute:Attribute{}}
namespace Sims3.Gameplay.Core{public class Lot{public ulong LotId;}public static class GameUtils{public static int World=1;public static int GetCurrentWorld(){return World;}}}
namespace Sims3.Gameplay.CAS{
 public class SimDescription{
  public static Dictionary<ulong,SimDescription> All=new Dictionary<ulong,SimDescription>();
  public ulong SimDescriptionId;public bool TeenOrAbove=true,IsPet,IsDead;public object Household=new object();public string FullName="Sim";
  public static SimDescription Find(ulong id){SimDescription d;return All.TryGetValue(id,out d)?d:null;}
 }
}
namespace Sims3.Gameplay.Actors{
 public class Sim{
  public SimDescription SimDescription;public Lot LotCurrent;public bool HasBeenDestroyed;public List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();public string FullName{get{return SimDescription.FullName;}}
  public Sim(ulong id){SimDescription=new SimDescription{SimDescriptionId=id,FullName="Sim "+id};SimDescription.All[id]=SimDescription;}
  public void RemoveInteractionByType(InteractionDefinition d){foreach(InteractionObjectPair pair in Interactions)if(pair.InteractionDefinition.GetType()==d.GetType()){Interactions.Remove(pair);break;}}
  public void AddInteraction(InteractionDefinition d){Interactions.Add(new InteractionObjectPair{InteractionDefinition=d});}
 }
}
namespace Sims3.Gameplay.Interactions{
 public delegate string GreyedOutTooltipCallback();public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;}public class InteractionDefinition{}
 public class ImmediateInteraction<A,T>{public A Actor;public T Target;public InteractionDefinition InteractionDefinition;protected virtual bool Run(){return true;}public bool Invoke(){return Run();}}
 public class ImmediateInteractionDefinition<A,T,I>:InteractionDefinition{
  public virtual string[] GetPath(bool female){return null;}
  protected virtual string GetInteractionName(A actor,T target,InteractionObjectPair pair){return null;}
  protected virtual bool Test(A actor,T target,bool autonomous,ref GreyedOutTooltipCallback tip){return true;}
 }
}
namespace Elanvr.OpenForBusiness{
 public class SaveData{public List<BusinessData> Businesses=new List<BusinessData>();}
 public static class Bootstrap{
  public static bool Ready=true;public static double Now=100;public static List<string> Traces=new List<string>(),Errors=new List<string>(),Notices=new List<string>();
  public static void Trace(string text){Traces.Add(text);}public static void Error(string name,Exception ex){Errors.Add(name+":"+ex.Message);}public static void Notify(Sim sim,string text,bool error){Notices.Add(text);}
 }
 public static class OFBDebug{public static bool Enabled;}
 public static class Registry{
  public static SaveData Data=new SaveData();public static Dictionary<ulong,TalentData> TalentsById=new Dictionary<ulong,TalentData>();public static Dictionary<BusinessData,Lot> Lots=new Dictionary<BusinessData,Lot>();
  public static TalentData Talents(ulong id){TalentData t;if(!TalentsById.TryGetValue(id,out t)){t=new TalentData{SimId=id};TalentsById[id]=t;}return t;}
  public static Lot Lot(BusinessData b){Lot lot;return Lots.TryGetValue(b,out lot)?lot:null;}
 }
 public static class Market{public static HashSet<BusinessData> Owned=new HashSet<BusinessData>();public static bool OwnsBusinessProperty(BusinessData b){return b!=null&&Owned.Contains(b);}}
 public static class BadgeSkillsPanel{public static int Dirties;public static void Dirty(){Dirties++;}}
 public static class BadgeHeadlines{
  public static bool Throw;public static List<string> Entries=new List<string>();
  public static void Enqueue(ulong id,BadgeKind kind,int level,bool practice){if(Throw)throw new InvalidOperationException("presentation failure");Entries.Add(id+":"+kind+":"+level+":"+practice);}
 }
}
