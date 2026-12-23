// Runs the production lesson and scene lifecycle. Routing/rendering are controlled
// native boundaries; this executable does not start TS3 or claim visual parity.
using System;using System.Collections.Generic;using System.IO;using System.Xml.Serialization;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.SimIFace;
public static class PerkInteractionsTests0334
{
 static int checks;static void Check(bool v,string why){if(!v)throw new Exception(why);checks++;}
 static Sim Make(ulong id,object household,Lot lot){Sim sim=new Sim{SimDescription=new Description{SimDescriptionId=id},Household=household,LotCurrent=lot};lot.Sims.Add(sim);return sim;}
 static TalentData T(ulong id){return Registry.Talents(id);}
 static BusinessPerkLesson Lesson(Sim a,Sim b,PerkTrack track){var i=new BusinessPerkLesson();var p=new InteractionInstanceParameters(new InteractionObjectPair(new BusinessPerkLesson.Definition(track),b),a,new InteractionPriority(),false,true);i.Init(ref p);a.CurrentInteraction=i;return i;}
 static bool Run(BusinessPerkLesson i){return (bool)typeof(BusinessPerkLesson).GetMethod("Run",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(i,null);}
 static void ResetNative(Sim a,Sim b){a.Exit=b.Exit=0;NativeSocial.Result=true;NativeSocial.After=null;NativeSocial.Begin=true;Bootstrap.Ready=true;}
 public static void Main()
 {
  TalentData teacher=new TalentData{SimId=1},learner=new TalentData{SimId=2};teacher.PerkPoints=17;learner.PerkPoints=9;
  foreach(PerkTrack track in Enum.GetValues(typeof(PerkTrack))){int n=(int)track;teacher.Perks[n]=5;Check(PerkStudyRules.CanLearn(teacher,learner,track)==(n!=0),"only four transferable branches");if(n==0)continue;
   for(int j=0;j<99;j++)Check(!PerkStudyRules.Complete(teacher,learner,track,0),"partial exchange cannot grant level");
   Check(learner.Perks[n]==0&&PerkStudyRules.Find(learner,1,track,false).CompletedExchanges==99,"99 exchanges saved");
   var serializer=new XmlSerializer(typeof(TalentData));var w=new StringWriter();serializer.Serialize(w,learner);learner=(TalentData)serializer.Deserialize(new StringReader(w.ToString()));
   Check(PerkStudyRules.Complete(teacher,learner,track,0)&&learner.Perks[n]==1,"100th completed exchange grants exactly one level after roundtrip");
   Check(!PerkStudyRules.Complete(teacher,learner,track,0)&&PerkStudyRules.Find(learner,1,track,false)==null,"stale completion cannot grant next level");
  }
  Check(teacher.PerkPoints==17&&learner.PerkPoints==9,"teaching costs neither participant perk points");
  learner.PerkStudies=null;Check(PerkStudyRules.Find(learner,1,PerkTrack.Connections,false)==null&&learner.PerkStudies==null,"legacy read does not mutate data");
  PerkStudyData s=PerkStudyRules.Find(learner,1,PerkTrack.Connections,true);s.CompletedExchanges=45;learner.Perks[1]++;
  Check(PerkStudyRules.Find(learner,1,PerkTrack.Connections,false)==null&&s.CompletedExchanges==45,"read cannot repair stale rank");
  Check(PerkStudyRules.Find(learner,1,PerkTrack.Connections,true).CompletedExchanges==0,"rank change starts new lesson");
  s.CompletedExchanges=999;PerkStudyRules.Complete(teacher,learner,PerkTrack.Connections,2);Check(learner.Perks[1]==3,"corrupt overprogress cannot skip multiple levels");
  learner.Perks[1]=5;Check(!PerkStudyRules.Complete(teacher,learner,PerkTrack.Connections,5),"five-level cap");
  teacher.SimId=2;Check(!PerkStudyRules.CanLearn(teacher,learner,PerkTrack.Perception),"same identity cannot teach itself");teacher.SimId=1;
  learner.Perks=null;Check(!PerkStudyRules.CanLearn(teacher,learner,PerkTrack.Perception),"legacy corrupt array fails closed");
  Lot lot=new Lot();object family=new object();Sim a=Make(11,family,lot),b=Make(12,family,lot),stranger=Make(13,new object(),lot);T(11).Perks[1]=2;
  Check(BusinessPerkLesson.Eligible(a,b)&&!BusinessPerkLesson.Eligible(a,stranger),"household lesson eligibility");
  Registry.Business=new BusinessData{OwnerSimId=11};Registry.Business.Employees.Add(new StaffData{SimId=13,Manager=true});
  Check(BusinessPerkLesson.Eligible(a,stranger),"owner can teach manager at business");Registry.Business.OwnerSimId=99;Check(!BusinessPerkLesson.Eligible(a,stranger),"employee manager does not authorize outsider");Registry.Business=null;
  b.SimDescription.YoungAdultOrAbove=false;Check(!BusinessPerkLesson.Eligible(a,b),"teaching adult age restriction");b.SimDescription.YoungAdultOrAbove=true;
  b.LotCurrent=new Lot();Check(!BusinessPerkLesson.Eligible(a,b),"must share lot");b.LotCurrent=lot;
  Relationship.Liking=25;Check(!BusinessPerkLesson.Accepts(a,b),"strict acceptance threshold25");Relationship.Liking=26;Check(BusinessPerkLesson.Accepts(a,b),"approved acceptance26");
  for(int j=0;j<99;j++){ResetNative(a,b);Check(Run(Lesson(a,b,PerkTrack.Connections)),"completed lesson queues continuation");}
  Check(T(12).Perks[1]==0&&T(12).PerkStudies[0].CompletedExchanges==99,"runtime does not grant from click or partial lesson");
  ResetNative(a,b);Check(Run(Lesson(a,b,PerkTrack.Connections))&&T(12).Perks[1]==1&&b.InteractionQueue.Items.Count==0,"runtime grants one level and ends continuation");
  Check(a.ProgressMeter==null&&b.ProgressMeter==null&&Sims3.Gameplay.Utilities.AlarmManager.Global.Count==0,"meters and alarm released after all exchanges");
  ResetNative(a,b);NativeSocial.Result=false;Check(!Run(Lesson(a,b,PerkTrack.Connections))&&T(12).PerkStudies.Count==0,"failed native conversation cannot advance");
  ResetNative(a,b);Relationship.Liking=25;NativeSocial.After=delegate{Relationship.Liking=80;};Check(!Run(Lesson(a,b,PerkTrack.Connections))&&T(12).PerkStudies.Count==0,"chat bonus cannot bypass initial acceptance");
  ResetNative(a,b);NativeSocial.After=delegate{a.AddExitReason(ExitReason.UserCanceled);};Check(!Run(Lesson(a,b,PerkTrack.Connections))&&T(12).PerkStudies.Count==0,"cancelled conversation cannot advance");
  ResetNative(a,b);NativeSocial.After=delegate{Bootstrap.Generation++;};Check(!Run(Lesson(a,b,PerkTrack.Connections))&&T(12).PerkStudies.Count==0,"world generation change cannot advance");
  ResetNative(a,b);b.ProgressMeter=new ProgressMeter();ProgressMeter foreign=b.ProgressMeter;Check(Run(Lesson(a,b,PerkTrack.Connections))&&b.ProgressMeter==foreign,"foreign progress meter preserved");b.ProgressMeter=null;
  ResetNative(a,b);a.InteractionQueue.Accept=false;Check(!Run(Lesson(a,b,PerkTrack.Connections))&&T(12).PerkStudies[0].CompletedExchanges==2,"queue refusal retains partial progress without retry");a.InteractionQueue.Accept=true;
  a.CurrentInteraction=new InteractionInstance();StateMachineClient.ResetAll();var scene=BusinessPerkRallyScene.Create(a);Check(scene!=null&&scene.Ready,"scene acquires actor and hidden prop");var prop=Sims3.Gameplay.GlobalFunctions.Last;
  StateMachineClient.Last.Event(101);Check(prop.Parent==a&&prop.Hidden==HiddenFlags.Nothing&&a.Right==prop,"original event attaches megaphone to right hand");
  StateMachineClient.Last.Event(102);Check(prop.Parent==null&&prop.Hidden==HiddenFlags.Everything&&a.Right==null,"stop event hides and unparents megaphone");
  scene.Finish();scene.Dispose();scene.Dispose();Check(prop.Destroyed&&StateMachineClient.Last.Disposals==1&&ClothingAnimationHandoff.Exits==1,"normal finite finish and idempotent cleanup");
  StateMachineClient.ResetAll();a.Right=new object();Check(BusinessPerkRallyScene.Create(a)==null,"occupied hand never overwritten");a.Right=null;
  StateMachineClient.OnAcquire=delegate{BusinessPerkRallyScene.Shutdown();};Check(BusinessPerkRallyScene.Create(a)==null&&Sims3.Gameplay.GlobalFunctions.Last.Destroyed&&StateMachineClient.Last.Disposals==1,"shutdown while acquisition yields releases late driver and prop");StateMachineClient.OnAcquire=null;
  scene=BusinessPerkRallyScene.Create(a);StateMachineClient driver=StateMachineClient.Last;prop=Sims3.Gameplay.GlobalFunctions.Last;scene.Dispose();driver.Event(101);Check(prop.Destroyed&&a.Right==null,"late attach event cannot resurrect disposed accessory");
  scene=BusinessPerkRallyScene.Create(a);prop=Sims3.Gameplay.GlobalFunctions.Last;a.Right=new object();driver=StateMachineClient.Last;driver.Event(101);Check(!scene.Ready,"hand stolen during scene fails without stealing it back");scene.Dispose();Check(a.Right!=null&&a.Right!=prop,"foreign hand object preserved");a.Right=null;
  scene=BusinessPerkRallyScene.Solo(a,"ElanvrOFBAssessOriginal");Check(scene!=null&&scene.Phase("Start"),"observation-only original clip works without receiver or prop");scene.Dispose();
  a.CurrentInteraction=new InteractionInstance();a.Motives=new Sims3.Gameplay.Autonomy.Motives();b.Motives=new Sims3.Gameplay.Autonomy.Motives();b.Position=new Vector3{X=1};stranger.Position=new Vector3{X=6};stranger.Motives=new Sims3.Gameplay.Autonomy.Motives();NativeSelf.Phases.Clear();
  BusinessPerkSelf rally=new BusinessPerkSelf{Actor=a,Target=a,InteractionDefinition=new BusinessPerkSelf.Definition(BusinessPerkSelf.ActionKind.Rally)};a.CurrentInteraction=rally;Check(NativeSelf.Run(rally),"rally completes finite original sequence");
  Check(NativeSelf.Phases.Count==5&&NativeSelf.Phases[0]=="Start"&&NativeSelf.Phases[4]=="End","start three random cycles end, never infinite");
  Check(b.Motives.GetValue(Sims3.Gameplay.Autonomy.CommodityKind.Energy)==20&&stranger.Motives.GetValue(Sims3.Gameplay.Autonomy.CommodityKind.Energy)==0,"audience receives one20point pulse only within original range");
  Check(a.Motives.GetValue(Sims3.Gameplay.Autonomy.CommodityKind.Energy)<0,"owner pays motives during original scene");
  NativeSelf.CancelAt="Loop";b.Motives=new Sims3.Gameplay.Autonomy.Motives();a.Exit=0;a.CurrentInteraction=rally;Check(!NativeSelf.Run(rally)&&b.Motives.GetValue(Sims3.Gameplay.Autonomy.CommodityKind.Energy)==0,"cancelled rally cannot reward audience");NativeSelf.CancelAt=null;a.Exit=0;
  BusinessPerkSelf.Highlight(b);Check(Sims3.SimIFace.World.Highlighted==b.ObjectId,"scope marks target using approved native highlight");BusinessPerkSelf.ClearHighlight();Check(Sims3.SimIFace.World.Highlighted==0,"highlight released on cleanup");
  b.Household=new object();var visit=new VisitData{Business=new BusinessData(),Shopping=new CustomerBrain{Shopping=-45},Sim=b};Market.Visits[b]=visit;var visit2=new VisitData{Business=visit.Business,Shopping=new CustomerBrain{Shopping=-80},Sim=stranger};Market.Visits[stranger]=visit2;stranger.RoomId=1;
  Check(BusinessPerkSelf.FindMark(a)==b,"scope excludes different room even when score is stronger");stranger.RoomId=0;stranger.CurrentInteraction=new Browse();Check(BusinessPerkSelf.FindMark(a)==b,"scope excludes customer currently examining item");stranger.CurrentInteraction=null;Check(BusinessPerkSelf.FindMark(a)==stranger,"scope uses inverse shopping loyalty mood");
  Console.WriteLine(checks+" production lesson, persistence-value, finite rally, scope and scene-lifecycle assertions; native routes/render not executed.");
 }
}
namespace Sims3.SimIFace
{
 [AttributeUsage(AttributeTargets.Class|AttributeTargets.Field)]public sealed class PersistableAttribute:Attribute{public PersistableAttribute(bool b){}}
 public sealed class DoesntRequireTuningAttribute:Attribute{}public class ResetException:Exception{}public class SacsErrorException:Exception{}
 [Flags]public enum ExitReason{None=0,Finished=1,Canceled=2,UserCanceled=4,CanceledByScript=8,InterruptionRequested=16,Default=30}
 public enum HiddenFlags{Nothing,Everything}public enum ProductVersion{BaseGame}public interface IEvent{}
 public struct Vector3{public float X;public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3{X=a.X-b.X};}public float LengthSqr(){return X*X;}}
 public static class World{public static ulong Highlighted;public static void SetObjectHighlight(ulong id,bool show){Highlighted=show?id:0;}}
 public class StateMachineClient:IDisposable
 {
  public static StateMachineClient Last;public static Action OnAcquire;public int Disposals;private Dictionary<int,Action<StateMachineClient,IEvent>> Events=new Dictionary<int,Action<StateMachineClient,IEvent>>();
  public static void ResetAll(){OnAcquire=null;}public static StateMachineClient Acquire(Sim a,string name){Last=new StateMachineClient();if(OnAcquire!=null)OnAcquire();return Last;}
  private Sim Actor;public void SetActor(string n,object a){if(n=="x")Actor=(Sim)a;}public void AddPersistentSynchronousScriptEventHandler(int n,Action<StateMachineClient,IEvent> a){Events[n]=a;}public void Event(int n){if(Events.ContainsKey(n))Events[n](this,null);}public void EnterState(string a,string s){}public void RequestState(bool b,string a,string s){NativeSelf.Phases.Add(s);Bootstrap.Now+=1;if(NativeSelf.CancelAt!=null&&s.StartsWith(NativeSelf.CancelAt))Actor.AddExitReason(ExitReason.UserCanceled);}public void FlushEventQueue(){}public void Reset(){}public void Dispose(){Disposals++;}
 }
}
namespace Sims3.UI{public delegate string GreyedOutTooltipCallback();public static class SimpleMessageDialog{public static void Show(string t,string s){}}}
namespace Sims3.Gameplay.Autonomy{public enum CommodityKind{Hunger,Energy,Bladder,Fun,Social,Hygiene}public class Motives{float[] values=new float[6];public float GetValue(CommodityKind k){return values[(int)k];}public void SetValue(CommodityKind k,float v){values[(int)k]=v;}}}
namespace Sims3.Gameplay.CAS{public class SimDescription{public enum DeathType{Starve}}}
namespace Sims3.Gameplay.Interfaces{public class Empty{}}
namespace Sims3.Gameplay.Abstracts{public class Empty{}}
namespace Sims3.Gameplay.ActorSystems{public class Empty{}}
namespace Sims3.Gameplay.Objects.Electronics{public class Empty{}}
namespace Sims3.Gameplay.Actors
{
 public sealed class Description:Sims3.Gameplay.CAS.SimDescription{public ulong SimDescriptionId;public bool IsHuman=true,YoungAdultOrAbove=true,TeenOrAbove=true,IsDead;}
 public class Sim
 {
  public bool HasBeenDestroyed;public Lot LotCurrent;public object Household,Right,Left;public Description SimDescription;public string FullName="Learner";public ProgressMeter ProgressMeter;public InteractionInstance CurrentInteraction;public Queue InteractionQueue=new Queue();public ExitReason Exit;
  public ulong ObjectId{get{return SimDescription.SimDescriptionId;}}public int RoomId;public bool IsSleeping;public Vector3 Position;public Sims3.Gameplay.Autonomy.Motives Motives=new Sims3.Gameplay.Autonomy.Motives();public Mood MoodManager=new Mood();public bool CanBeKilled(){return true;}public void Kill(Sims3.Gameplay.CAS.SimDescription.DeathType d){SimDescription.IsDead=true;}
  public enum ContainmentSlots{RightHand}public object GetObjectInRightHand(){return Right;}public object GetObjectInLeftHand(){return Left;}public bool HasExitReason(ExitReason reasons){return (Exit&reasons)!=0;}public void AddExitReason(ExitReason reason){Exit|=reason;}
 }
 public class Mood{public double MoodValue;}
}
namespace Sims3.Gameplay.Core
{
 public class Lot{public List<Sim>Sims=new List<Sim>();public IEnumerable<Sim>GetSims(){return Sims;}}public class ProgressMeter
 {public enum GlowType{None}public static void ShowProgressMeterBase(Sim s,float v,GlowType glow,string name){s.ProgressMeter=new ElanvrBusinessLessonMeter();}public static void HideProgressMeter(Sim s,bool b){s.ProgressMeter=null;}}
}
namespace Sims3.Gameplay.Utilities
{
 public enum AlarmType{NeverPersisted}public enum TimeUnit{Minutes}public struct AlarmHandle{public int N;public static AlarmHandle kInvalidHandle=new AlarmHandle{N=-1};public static bool operator==(AlarmHandle a,AlarmHandle b){return a.N==b.N;}public static bool operator!=(AlarmHandle a,AlarmHandle b){return a.N!=b.N;}public override bool Equals(object o){return o is AlarmHandle&&((AlarmHandle)o).N==N;}public override int GetHashCode(){return N;}}
 public class AlarmManager{public static AlarmManager Global=new AlarmManager();public int Count;public AlarmHandle AddAlarm(float f,TimeUnit u,Action a,string s,AlarmType t,Sim sim){Count++;return new AlarmHandle{N=Count};}public void RemoveAlarm(AlarmHandle h){Count--;}}
}
namespace Sims3.Gameplay.Interactions
{
 public class InteractionPriority{}public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;public Sim Target;public InteractionObjectPair(InteractionDefinition d,Sim t){InteractionDefinition=d;Target=t;}}
 public struct InteractionInstanceParameters{public Sim Actor;public InteractionObjectPair Pair;public InteractionInstanceParameters(InteractionObjectPair p,Sim a,InteractionPriority i,bool b,bool c){Actor=a;Pair=p;}}
 public class InteractionInstance{public InteractionDefinition InteractionDefinition;public InteractionPriority GetPriority(){return new InteractionPriority();}public string GetInteractionName(){return "Lesson";}}
 public class Interaction<A,T>:InteractionInstance{public Sim Actor,Target;protected virtual bool Run(){return true;}public void StandardEntry(){}public void StandardExit(){}}
 public class InteractionDefinition<A,T,I>:InteractionDefinition{protected virtual string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return "Self";}protected virtual bool Test(Sim a,Sim t,bool auto,ref Sims3.UI.GreyedOutTooltipCallback tip){return true;}protected virtual void AddInteractions(InteractionObjectPair p,Sim a,Sim t,List<InteractionObjectPair> rows){rows.Add(p);}}
 public class InteractionDefinition{public virtual string[] GetPath(bool female){return new string[0];}public InteractionInstance CreateInstance(Sim t,Sim a,InteractionPriority i,bool b,bool c){return new InteractionInstance{InteractionDefinition=this};}}
 public class Queue{public bool Accept=true;public List<InteractionInstance> Items=new List<InteractionInstance>();public bool PushAsContinuation(InteractionInstance i,bool b){Items.Clear();if(!Accept)return false;Items.Add(i);return true;}}
}
namespace Sims3.Gameplay.Socializing
{
 public class Relationship{public static float Liking=26;public class LongTerm{public float Liking{get{return Relationship.Liking;}}}public LongTerm LTR=new LongTerm();public static Relationship Get(Sim a,Sim b,bool c){return new Relationship();}}
 public static class NativeSocial{public static bool Result=true,Begin=true;public static Action After;}
 public class SocialInteractionB:InteractionInstance{public class Definition:InteractionDefinition{public string Key;public bool AllowCarryChild;public Definition(string key,string name,bool allow){Key=key;AllowCarryChild=allow;}}}
 public class SocialInteractionA:InteractionInstance
 {
  public Sim Actor,Target;public void Init(ref InteractionInstanceParameters p){Actor=p.Actor;Target=p.Pair.Target;InteractionDefinition=p.Pair.InteractionDefinition;}
  protected virtual SocialInteractionB CreateSocialB(InteractionDefinition d){return new SocialInteractionB{InteractionDefinition=d};}protected virtual bool OnBeginSocialInteractionDone(){return NativeSocial.Begin;}
  protected virtual bool Run(){Target.CurrentInteraction=CreateSocialB(new SocialInteractionB.Definition("Chat","Chat",false));bool start=OnBeginSocialInteractionDone();if(NativeSocial.After!=null)NativeSocial.After();Actor.InteractionQueue.Items.Clear();return start&&NativeSocial.Result;}
  public class Definition:InteractionDefinition{public Definition(string a,string[] p,object c,bool b){}protected virtual InteractionInstance CreateInstance(ref InteractionInstanceParameters p){return new InteractionInstance();}protected virtual string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return "Chat";}protected virtual bool Test(Sim a,Sim t,bool auto,ref Sims3.UI.GreyedOutTooltipCallback tip){return true;}protected virtual void AddInteractions(InteractionObjectPair p,Sim a,Sim t,List<InteractionObjectPair> rows){rows.Add(p);}}
 }
}
namespace Sims3.Gameplay
{public static class GlobalFunctions{public static Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp Last;public static object CreateObjectOutOfWorld(string n,ProductVersion v){return Last=new Sims3.Gameplay.Objects.ElanvrBusiness.BusinessAnimationProp();}}}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 public class BusinessAnimationProp
 {public bool Destroyed;public bool HasBeenDestroyed{get{return Destroyed;}}public HiddenFlags Hidden;public Sim Parent;public void SetHiddenFlags(HiddenFlags f){Hidden=f;}public void AddToWorld(){}public bool ParentToSlot(Sim s,Sim.ContainmentSlots slot){Parent=s;s.Right=this;return true;}public void UnParent(){if(Parent!=null&&Parent.Right==this)Parent.Right=null;Parent=null;}public void Destroy(){Destroyed=true;}}
}
namespace Elanvr.OpenForBusiness
{
 public static class Bootstrap{public static bool Ready=true;public static int Generation=1;public static double Now;public static void Trace(string s){}public static void Error(string s,Exception e){}public static void Notify(Sim a,string s,bool b){}}
 public static class OFBLocalization{public static string Text(string s,params object[] a){return a.Length==0?s:string.Format(s,a);}}
 public static class Registry{static Dictionary<ulong,TalentData> All=new Dictionary<ulong,TalentData>();public static BusinessData Business;public static BusinessData At(Lot l){return Business;}public static bool Owns(Sim s,BusinessData b){return b.OwnerSimId==s.SimDescription.SimDescriptionId;}public static TalentData Talents(ulong id){if(!All.ContainsKey(id))All[id]=new TalentData{SimId=id};return All[id];}}
 public static class BusinessManagers{public static bool IsManager(StaffData s){return s!=null&&s.IsManager;}}
 public static class BusinessPerkRuntime{public static Sims3.Gameplay.Autonomy.CommodityKind[]Motives=(Sims3.Gameplay.Autonomy.CommodityKind[])Enum.GetValues(typeof(Sims3.Gameplay.Autonomy.CommodityKind));public static void Acquired(Description d){}public static int Level(Sim s,PerkTrack t){return 5;}public static int Points(Sim s){return 0;}public static int Capacity(Description d){return 2000;}}
 public static class NativeSelf{public static List<string>Phases=new List<string>();public static string CancelAt;public static bool Run(BusinessPerkSelf self){return (bool)typeof(BusinessPerkSelf).GetMethod("Run",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(self,null);}}
 public class VisitData{public Sim Sim;public ulong SimId{get{return Sim.SimDescription.SimDescriptionId;}}public bool Completed;public VisitPhase Phase=VisitPhase.Browsing;public BusinessData Business;public CustomerBrain Shopping;}
 public class CustomerBrain{public double Shopping;}public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Shopping;}}
 public static class Market{public static Dictionary<Sim,VisitData>Visits=new Dictionary<Sim,VisitData>();public static VisitData Visit(Sim s){return Visits.ContainsKey(s)?Visits[s]:null;}}
 public class Browse:InteractionInstance{}public class ClothingBrowse:InteractionInstance{}public class PetShopBrowse:InteractionInstance{}public class BuyDisplayCar:InteractionInstance{}public class TicketUse:InteractionInstance{}
 public class BusinessSocialReceiver{public class Definition:SocialInteractionB.Definition{public Definition(string k,string n,bool b):base(k,n,b){}}}
 public static class ClothingAnimationHandoff{public static int Exits;public static void Exit(Sim a,StateMachineClient d,int g){Exits++;}}
}
