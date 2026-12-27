using System;using System.Collections;using System.Collections.Generic;using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Core;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.SimIFace.CAS;
internal static class Engine
{
 public static bool RouteWorks=true,Accept=true,ReceiverAccepted;public static int Pick=1,SyncChecks,FinishCalls,PostWoohoo,Pregnancies,PickerCalls;public static List<Sim> RelationshipQueries=new List<Sim>();public static List<string> Routes=new List<string>();public static List<Sims3.Gameplay.Function> Deferred=new List<Sims3.Gameplay.Function>();public static Sim SyncLead;public static Action<Sim> TimedLoop;public static Action<Sim,GameObject,Slot> RackRoute;public static Action<Sim,string> Walking;
 public static void Reset(){RouteWorks=true;Accept=true;ReceiverAccepted=false;Pick=1;SyncChecks=FinishCalls=PostWoohoo=Pregnancies=PickerCalls=0;Routes.Clear();RelationshipQueries.Clear();Deferred.Clear();SyncLead=null;TimedLoop=null;RackRoute=null;Walking=null;Fake.GraphActors=PackedClothingActors.Build();Fake.GraphTransitions=PackedClothingActors.Transitions();}
 public static void RunDeferred(){foreach(Sims3.Gameplay.Function f in new List<Sims3.Gameplay.Function>(Deferred))f();Deferred.Clear();}
 public static void ServiceReceiver(){if(SyncLead==null)return;BoothRomance receiver=SyncLead.CurrentInteraction.LinkedInteractionInstance as BoothRomance;if(receiver==null||receiver.Pair.Done||receiver.Pair.RouteCompleted>=receiver.Pair.RouteRequest)return;InteractionInstance previous=receiver.Actor.CurrentInteraction;receiver.Actor.CurrentInteraction=receiver;try{receiver.ServiceRouteRequest();}finally{receiver.Actor.CurrentInteraction=previous;}}
}
namespace Sims3.SimIFace
{
 public enum ProductVersion{BaseGame,EP8}
 public enum RouteDistancePreference{PreferNearestToRouteOrigin,NoPreference}
 [AttributeUsage(AttributeTargets.Class)]public sealed class DoesntRequireTuningAttribute:Attribute{}
 public class ResetException:Exception{}
 public struct ObjectGuid{public static readonly ObjectGuid InvalidObjectGuid=new ObjectGuid();}
 public enum Slot{RoutingSlot_0,RoutingSlot_1,RoutingSlot_2,RoutingSlot_3}
 public struct RoutePlanResult{public ulong mBlockerObjectId;public bool Good;public bool Succeeded(){return Good;}}
 public sealed class Route
 {
  public Sim Owner;public bool Stage;public RoutePlanResult PlanResult;public Vector3 Destination,Facing;public FittingBooth Booth;
  public Route(Sim owner){Owner=owner;}public void AddObjectToIgnoreForRoute(ulong id){}
  public void PlanToSlot(FittingBooth booth,Slot slot){Booth=booth;Destination=booth.GetSlotPosition(slot);PlanResult=Plan();}
  public void AddDestination(Sims3.SimIFace.RouteDestinations.PointDestination destination){Stage=true;Destination=destination.mPoint;Facing=destination.mFacingDirection;}
  public RoutePlanResult Plan(){return new RoutePlanResult{Good=Engine.RouteWorks};}
 }
}
namespace Sims3.SimIFace.RouteDestinations{public sealed class PointDestination{public Vector3 mPoint,mFacingDirection;}}
namespace Sims3.Gameplay
{public static class GameStates{public static bool IsGameShuttingDown;}public static class GlobalFunctions{public static GameObject CreateObjectOutOfWorld(string name,ProductVersion version){return new ClothingStepStool();}}}
namespace Sims3.Gameplay.Abstracts
{public partial class GameObject{public List<Sim> ActorsUsingMe{get{return UsingList;}}public int RoomId;public bool SlotFacesOutwards;public void AddToWorld(){InWorld=true;}public Vector3 GetSlotPosition(Slot slot){return Position+ForwardVector*(this is FittingBooth?1.4878453f:-.728f);}public Vector3 GetForwardOfSlot(Slot slot){Vector3 native=this is FittingBooth?-ForwardVector:ForwardVector;return SlotFacesOutwards?-native:native;}}}
namespace Sims3.Gameplay.CAS
{
 public sealed class SimOutfit{public ResourceKey Key;public bool IsValid=true;public SimOutfit(ResourceKey key){Key=key;}public void Uncache(){}}
 public partial class SimDescription
 {
  public bool IsHuman=true,IsUsingMaternityOutfits;public bool IsRobot,IsEP11Bot,IsMummy,Elder,IsPregnant;public int Gender,Species;public bool IsFemale{get{return Gender==1;}}public bool YoungAdultOrAbove{get{return !Child;}}public bool ChildOrAbove{get{return true;}}
  Dictionary<OutfitCategories,ArrayList> outfits=new Dictionary<OutfitCategories,ArrayList>();
  public ArrayList GetOutfits(OutfitCategories c){if(!outfits.ContainsKey(c)){outfits[c]=new ArrayList();if(c!=OutfitCategories.Special)outfits[c].Add(new SimOutfit(new ResourceKey(1,1,0)));}return outfits[c];}
  public SimOutfit GetOutfit(OutfitCategories c,int index){ArrayList list=GetOutfits(c);return index>=0&&index<list.Count?(SimOutfit)list[index]:null;}public int GetOutfitCount(OutfitCategories c){return GetOutfits(c).Count;}public void AddOutfit(SimOutfit o,OutfitCategories c){GetOutfits(c).Add(o);}public void RemoveOutfit(OutfitCategories c,int n,bool remove){GetOutfits(c).RemoveAt(n);}
 }
}
namespace Sims3.Gameplay.ActorSystems
{
 public class FakeHousehold{public bool IsTouristHousehold;public bool CanAddSpeciesToHousehold(int species,int count,bool pregnancy){return true;}}
 public class FakeBuffManager{public bool HasElement(BuffNames b){return false;}public bool HasTransformBuff(){return false;}public bool DisallowClothesChange(){return false;}public void AddElement(BuffNames b,Origin o){}}
 public class FakeOccultManager{public bool DisallowClothesChange(){return false;}}
 public class FakeTraitManager{public bool HasElement(TraitNames t){return false;}}
 public class FakeMotives{public void SetValue(Sims3.Gameplay.Autonomy.CommodityKind c,float n){}public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind c){return 0;}}
 public enum TraitNames{PartyAnimal,Childish}public enum BuffNames{PublicWooHoo,Pregnant}public enum Origin{FromWooHooInPublic}
 public static class Pregnancy{public static bool CanTryForBaby(Sim a,Sim b,ref Sims3.Gameplay.Autonomy.GreyedOutTooltipCallback tip){return true;}public static bool ShouldImpregnate(Sim a,Sim b,float chance){return true;}public static void Start(Sim a,Sim b){Engine.Pregnancies++;}}
}
namespace Sims3.Gameplay.Actors
{
 public sealed class FakeQueue
 {public InteractionInstance Next;public bool AddNext(InteractionInstance action){Next=action;return true;}public bool Add(InteractionInstance action){return AddNext(action);}public void CancelInteraction(InteractionInstance action,bool v){action.Actor.AddExitReason(ExitReason.Canceled);}}
 public partial class Sim
 {
  public int RouteAwayCalls;
  public bool RouteAway(float min,float max,bool a,Sims3.Gameplay.Autonomy.InteractionPriority priority,bool b,bool c,bool d,Sims3.SimIFace.RouteDistancePreference preference){RouteAwayCalls++;return true;}
  public Sims3.Gameplay.Socializing.Genealogy Genealogy=new Sims3.Gameplay.Socializing.Genealogy();public Sims3.Gameplay.ActorSystems.FakeHousehold Household=new Sims3.Gameplay.ActorSystems.FakeHousehold();public object LotHome=new object();public bool IsSelectable=true;public Sims3.Gameplay.ActorSystems.FakeBuffManager BuffManager=new Sims3.Gameplay.ActorSystems.FakeBuffManager();public Sims3.Gameplay.ActorSystems.FakeOccultManager OccultManager=new Sims3.Gameplay.ActorSystems.FakeOccultManager();public Sims3.Gameplay.ActorSystems.FakeTraitManager TraitManager=new Sims3.Gameplay.ActorSystems.FakeTraitManager();public Sims3.Gameplay.ActorSystems.FakeMotives Motives=new Sims3.Gameplay.ActorSystems.FakeMotives();public Sim SelectedPartner;public FakeQueue InteractionQueue=new FakeQueue();public OutfitCategories CurrentOutfitCategory;public int CurrentOutfitIndex;public ExitReason ExitReason{get{return Reasons;}}
  public Sims3.Gameplay.CAS.SimOutfit VisualOutfit;public Sims3.Gameplay.CAS.SimOutfit CurrentOutfit{get{return VisualOutfit??SimDescription.GetOutfit(CurrentOutfitCategory,CurrentOutfitIndex);}}public void SwitchToOutfitWithoutSpin(OutfitCategories c,Sims3.Gameplay.CAS.SimOutfit outfit,int index){VisualOutfit=outfit;CurrentOutfitCategory=c;CurrentOutfitIndex=index;}public GameObject GetObjectInLeftHand(){return Left;}public GameObject GetObjectInRightHand(){return Right;}public bool SwitchToOutfitWithoutSpin(OutfitCategories c,int i){SwitchToOutfitWithoutSpin(c,SimDescription.GetOutfit(c,i),i);return true;}public void MarkUserDirectedClothingChange(){}
  public Sim Proxy{get{return this;}}
  public Route CreateRoute(){return new Route(this);}public bool DoRoute(Route r){if(!Engine.RouteWorks)return false;if(Engine.SyncLead!=null){BoothRomance current=CurrentInteraction as BoothRomance;if(current==null||current.Actor!=this)throw new Exception("Pair route must execute on its owning receiver action");foreach(StateMachineClient d in Fake.Drivers)if(d.Graph.Contains("FittingBoothPair")&&d.DisposeCalls==0)throw new Exception("A pair animation driver still owns a routing actor");}if(Engine.Walking!=null)Engine.Walking(this,"booth");Engine.Routes.Add(r.Stage?"stage":Engine.SyncLead!=null&&!Engine.SyncLead.SimRoutingComponent.Enabled?"front-hidden-lead":"front");SetPosition(r.Destination);SetForward(r.Stage?r.Facing:r.Booth.GetForwardOfSlot(Slot.RoutingSlot_0));return true;}public bool RouteToSlot(GameObject obj,Slot slot){MirrorBoundary mirror=obj as MirrorBoundary;if(mirror!=null){mirror.Calls++;mirror.SawCategory=CurrentOutfitCategory;if(mirror.UseCount!=1||!mirror.UsingList.Contains(this))throw new Exception("Mirror must be reserved before routing");}if(Engine.Walking!=null)Engine.Walking(this,obj is ClothingRack?"rack":"mirror");if(Engine.RackRoute!=null)Engine.RackRoute(this,obj,slot);if(Engine.RouteWorks&&obj is ClothingRack){SetPosition(obj.GetSlotPosition(slot));SetForward(obj.GetForwardOfSlot(slot));}return Engine.RouteWorks;}
  public void RemoveExitReason(ExitReason e){Reasons&=~e;}public void AddExitReason(ExitReason e){Reasons|=e;}public void LoopIdle(){}public bool CanGetRomantic(Sim other,bool b){return true;}public void PlayReaction(Sims3.Gameplay.Autonomy.ReactionTypes t,GameObject target,Sims3.Gameplay.Autonomy.ReactionSpeed speed){}
 }
}
namespace Sims3.Gameplay.Core
{public enum LotType{Commercial,Residential}public partial class Lot{public LotType LotType;public IEnumerable<Sim> GetSims(){return GetObjects<Sim>();}}}
namespace Sims3.Gameplay.Autonomy
{public delegate string GreyedOutTooltipCallback();public enum InteractionPriorityLevel{UserDirected,CriticalNPCBehavior,Autonomous}public sealed class InteractionPriority{public InteractionPriority(InteractionPriorityLevel l){}}public enum CommodityKind{Social,Hunger,Bladder,Fun,Energy}public enum ReactionTypes{WhyMe,Cheer}public enum ReactionSpeed{NowOrLater}}
namespace Sims3.Gameplay.Interactions
{
 public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;public GameObject Target;public InteractionObjectPair(){}public InteractionObjectPair(InteractionDefinition d,GameObject t){InteractionDefinition=d;Target=t;}}
 public struct InteractionInstanceParameters{public object Actor,Target;}
 public interface IImmediate{}
 public partial class InteractionDefinition
 {public virtual string[] GetPath(bool female){return new string[0];}
  public virtual bool Allowed(Sim actor,GameObject target,bool auto){return true;}
  public virtual InteractionInstance CreateInstance(GameObject target,Sim actor,object priority,bool auto,bool cancellable){return null;}
  public Sims3.Gameplay.Autonomy.GreyedOutTooltipCallback CreateTooltipCallback(string text){return delegate{return text;};}
 }
 public abstract class InteractionDefinition<TActor,TTarget,TAction>:InteractionDefinition where TActor:Sim where TTarget:GameObject where TAction:InteractionInstance,new()
 {
  protected virtual void AddInteractions(InteractionObjectPair pair,TActor actor,TTarget target,List<InteractionObjectPair> results){results.Add(pair);}
  protected abstract bool Test(TActor actor,TTarget target,bool auto,ref Sims3.Gameplay.Autonomy.GreyedOutTooltipCallback tip);protected virtual string GetInteractionName(TActor actor,TTarget target,InteractionObjectPair pair){return "test";}
  public override bool Allowed(Sim actor,GameObject target,bool auto){Sims3.Gameplay.Autonomy.GreyedOutTooltipCallback tip=null;return Test((TActor)actor,(TTarget)target,auto,ref tip);}
  public override InteractionInstance CreateInstance(GameObject target,Sim actor,object priority,bool auto,bool cancellable){TAction action=new TAction();action.Autonomous=auto;action.Actor=actor;action.TargetObject=target;action.InteractionDefinition=this;return action;}
  public virtual void PopulatePieMenuPicker(ref InteractionInstanceParameters p,out List<Sims3.UI.ObjectPicker.TabInfo> tabs,out List<Sims3.UI.ObjectPicker.HeaderInfo> headers,out int rows){tabs=null;headers=null;rows=1;}
  protected void PopulateSimPicker(ref InteractionInstanceParameters p,out List<Sims3.UI.ObjectPicker.TabInfo> tabs,out List<Sims3.UI.ObjectPicker.HeaderInfo> headers,List<Sim> partners,bool b){tabs=null;headers=null;}
 }
 public partial class InteractionInstance
 {
  public bool Autonomous;public Sim Actor;public GameObject TargetObject;public InteractionDefinition InteractionDefinition;InteractionInstance linked;public InteractionInstance LinkedInteractionInstance{get{return linked;}set{linked=value;if(value!=null)value.linked=this;}}
  public bool Execute(){InteractionInstance old=Actor.CurrentInteraction;if(!(this is IImmediate))Actor.CurrentInteraction=this;try{return Run();}finally{Actor.CurrentInteraction=old;}}
  protected virtual bool Run(){return false;}public virtual void Cleanup(){}
  protected void StandardEntry(){StandardEntry(true);}protected void StandardEntry(bool add){if(add)TargetObject.AddToUseList(Actor);}protected void StandardExit(){StandardExit(true,true);}protected void StandardExit(bool remove,bool idle){if(remove)TargetObject.RemoveFromUseList(Actor);}
  protected void BeginCommodityUpdates(){}protected void EndCommodityUpdates(bool success){}protected bool DoTimedLoop(float time,ExitReason reasons){if(Engine.TimedLoop!=null)Engine.TimedLoop(Actor);return !Actor.HasExitReason(reasons);}
  protected bool SafeToSync(){return LinkedInteractionInstance!=null;}protected bool StartSync(bool lead,bool ignore,object cb,float mins,bool socialize){if(lead){Engine.SyncChecks++;Engine.ReceiverAccepted=LinkedInteractionInstance.InteractionDefinition.Allowed(LinkedInteractionInstance.Actor,TargetObject,false);Engine.SyncLead=Actor;return Engine.ReceiverAccepted;}return true;}
  protected void FinishLinkedInteraction(bool lead){if(lead){if(mCurrentStateMachine!=null)throw new Exception("Linked completion while owner still has animation driver");foreach(StateMachineClient driver in Fake.Drivers)if(driver.Graph.Contains("FittingBoothPair")&&driver.DisposeCalls!=1)throw new Exception("Shared scene must be disposed before finishing native pair");}Engine.FinishCalls++;}protected void WaitForSyncComplete(){}protected void CopyExitReasonToLinkedInteraction(){}protected object GetSelectedObject(){return Actor.SelectedPartner;}
 }
 public abstract class Interaction<TActor,TTarget>:InteractionInstance where TActor:Sim where TTarget:GameObject{public TTarget Target{get{return (TTarget)TargetObject;}}}
 public abstract class ImmediateInteraction<TActor,TTarget>:Interaction<TActor,TTarget>,IImmediate where TActor:Sim where TTarget:GameObject{}
 public abstract class ImmediateInteractionDefinition<TActor,TTarget,TAction>:InteractionDefinition<TActor,TTarget,TAction> where TActor:Sim where TTarget:GameObject where TAction:InteractionInstance,new(){}
}
namespace Sims3.Gameplay.Objects.Miscellaneous
{public static class ActorTrailer{public static List<Sim> GetPotentialLovers(Sim actor){List<Sim> result=new List<Sim>();foreach(Sim other in actor.LotCurrent.GetSims())if(other!=actor)result.Add(other);return result;}public static List<Sim> GetSimsValidForTryForBaby(Sim actor){return GetPotentialLovers(actor);}}}
namespace Sims3.Gameplay.Socializing
{
 public class Genealogy{public List<Genealogy> Relatives=new List<Genealogy>();public bool IsSufficientlyRelatedToRuleOutRomance(Genealogy o){return Relatives.Contains(o)||o.Relatives.Contains(this);}}
 public class LTR{public static float Changed;public float Liking=100;public void UpdateLiking(float v){Changed+=v;Liking+=v;}}public class STC{public bool InNegativeContext;}
 public class Relationship{public LTR LTR=new LTR();public STC STC=new STC();public int CurrentLTR;public static Relationship Get(Sim a,Sim b,bool c){if(!c)Engine.RelationshipQueries.Add(a);Relationship r=new Relationship();if(!Engine.Accept)r.LTR.Liking=-100;return r;}}
 public class LTRData{public bool IsRomantic;public static LTRData Get(int n){return new LTRData();}}
 public class ReactionBroadcasterParams{public float PulseRadius;public bool AffectBroadcasterRoomOnly,ReactToMultiplePulses;}
 public sealed class ReactionBroadcaster:IDisposable{public delegate void Callback(Sim witness,ReactionBroadcaster broadcaster);public ReactionBroadcaster(GameObject obj,ReactionBroadcasterParams p,Callback c){}public void Dispose(){}}
 public static class Conversation{public static readonly ReactionBroadcasterParams ReactToSocialParams=new ReactionBroadcasterParams();}
 public static class SocialComponent{public static void ReactToJealousEventHigh(Sim s,ReactionBroadcaster b){}public static void SendCheatingEvents(Sim a,Sim b,bool c){}}
 public static class SocialCallback{public static void RunPostWoohoo(Sim a,Sim b,GameObject obj){Engine.PostWoohoo++;}}
}
namespace Sims3.Gameplay.Utilities{public static class RandomUtil{public static int GetInt(int a,int b){return a;}}}
namespace Sims3.UI{public static class ObjectPicker{public class TabInfo{}public class HeaderInfo{}public class RowInfo{}}}
namespace Elanvr.OpenForBusiness
{
 public static partial class Bootstrap{public static void Defer(Sims3.Gameplay.Function f){Engine.Deferred.Add(f);}}
 public static partial class Market{public static VisitData Visit(Sim actor){return null;}}
 public partial class BusinessSession{public static bool HasPendingInteraction(Sim actor){return false;}}
 public partial class VisitData{public bool Pending;public int BasketCount{get{return BasketItems.Count;}}}
 public class CustomerBag:GameObject{}
 public static class CustomerBasket{public static void EnsureCarry(VisitData visit){}public static void ExitCarry(Sim s,GameObject o){}public static void RemoveCarry(VisitData visit){}public static void DeferCarryRecovery(VisitData visit){}}
 public static class CustomerAttention{public static int Personality(Sim actor,bool b){return 500;}}
 public static class BusinessUI{public static Sims3.UI.ObjectPicker.RowInfo Row(int n,string name,string info){return new Sims3.UI.ObjectPicker.RowInfo();}public static object Pick(string title,List<Sims3.UI.ObjectPicker.RowInfo> rows){Engine.PickerCalls++;return Engine.Pick;}}
 public partial class ClothingOutfitLine{public bool CollectionOnly;public int CollectionCategory;public bool Wear;public Sims3.Gameplay.CAS.SimOutfit Outfit=new Sims3.Gameplay.CAS.SimOutfit(new ResourceKey(99,1,0));}
 public static class ClothingOutfits{public static ClothingCategory? ChooseCategory(Sim actor,Sims3.Gameplay.CAS.SimDescription recipient){return ChooseCategory(actor);}public static ClothingCategory? ChooseCategory(Sim actor){return ClothingCategory.Everyday;}public static OutfitCategories NativeCategory(ClothingCategory c){return OutfitCategories.Everyday;}public static void Release(ClothingOutfitLine line){}}
 public static partial class ClothingActions{public static bool RouteRack(Sim actor,ClothingRack rack){return ClothingRackUse.Route(actor,rack);}public static ClothingParcel Parcel(){return new ClothingParcel();}public static ClothingOutfitLine Select(Sim actor,Sims3.Gameplay.CAS.SimDescription recipient,ClothingCategory category,bool purchase){return Select(actor,recipient);}public static ClothingOutfitLine Select(Sim actor,Sims3.Gameplay.CAS.SimDescription recipient){return new ClothingOutfitLine();}}
}

namespace Sims3.Gameplay.Interfaces{public interface IMirror{bool Route(Sims3.Gameplay.Interactions.InteractionInstance i);}}
namespace Elanvr.OpenForBusiness{
 public static class ClothingTrialSelection{public static ClothingOutfitLine Automatic(Sim actor){return new ClothingOutfitLine();}}public static class ClothingCollection{public static bool Enabled=false;public static Sims3.Gameplay.CAS.SimOutfit DefaultOutfit(Sims3.Gameplay.CAS.SimDescription sim,ClothingCategory category){return sim.GetOutfit(ClothingOutfits.NativeCategory(category),0);}}
 public static class ClothingCollectionDialog{public static ClothingOutfitLine Choose(Sim a,Sims3.Gameplay.CAS.SimDescription s,ClothingCategory c,bool catalog){return null;}}
 public static partial class ClothingAccess{public static int Install(Sim s,ClothingOutfitLine l,bool d){throw new Exception("Collection tested by ClothingCollectionTests");}}
 public static class ClothingCommunity{public static int Price(ClothingParcel p){return 200*p.Quantity;}}
}

namespace Sims3.Gameplay{public static class Queries{public static T[] GetObjects<T>(){return new T[0];}}}

namespace Sims3.SimIFace{public static class Slots{public static Slot Hash(string name){return Slot.RoutingSlot_0;}}}
namespace Elanvr.OpenForBusiness{public static class GameUtils{public static bool IsInstalled(Sims3.SimIFace.ProductVersion p){return true;}public static bool IsUniversityWorld(){return false;}}}
