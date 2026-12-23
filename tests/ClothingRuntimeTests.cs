// Compiles the production session, retail, fixture, rules, and generated clip
// contracts against deterministic engine doubles. No retail/session algorithms
// are copied here. Native SMC rendering/routing still requires TS3 validation.
using System;
using System.Collections.Generic;
using Sims3.Gameplay.Interactions;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

public static class ClothingRuntimeTests
{
    private static int checks;
    private static void Check(bool condition,string message)
    { checks++; if(!condition)throw new Exception(message); }
    private static void Test(string name,Action test)
    { Fake.Reset();test();ClothingAnimationSession.Shutdown();Console.WriteLine("PASS "+name); }
    private static Sim Actor()
    { return new Sim(); }
    private static void Ends(StateMachineClient driver,int count,int after)
    { Fake.Schedule(after,delegate{for(int i=0;i<count;i++)driver.Emit(49000);}); }
    public static int Main()
    {
        try
        {
            Test("native command completion releases all converted roots",delegate{
                Sim actor=Actor();ClothingRack rack=new ClothingRack();
                Fake.OnRequest=delegate(StateMachineClient d,string phase){Ends(d,2,60);};
                using(ClothingAnimationSession session=ClothingAnimationSession.Rack(actor,rack,null))
                {Check(session.Phase("Start",true),"Native completion should finish Start");Check(Fake.Sleeps==4,"Native outgoing bridge and body completion both use cooperative engine ticks");session.Stop();Check(Fake.Drivers[0].Requests.Contains("Exit"),"Native exit must complete before reset");}
                Check(Fake.Drivers[0].ResetCalls==1&&Fake.Drivers[0].DisposeCalls==1,"One reset and dispose");
            });
            Test("prop script event counts do not veto native completion",delegate{
                for(int received=0;received<2;received++)
                {
                    Fake.Reset();int signals=received;
                    Fake.OnRequest=delegate(StateMachineClient d,string phase){Ends(d,signals,30);};
                    using(ClothingAnimationSession session=ClothingAnimationSession.Rack(Actor(),new ClothingRack(),null))
                    {Check(session.Phase("Start",true),"Completed native command does not require prop callbacks");Check(session.Ready,"Completed scene stays available for Exit");Check(Fake.Sleeps==4,"Bridge and body command complete without relying on prop event count");}
                }
            });
            Test("native timeout fails without an unbounded wait",delegate{
                Fake.NeverComplete=true;bool timedOut=false;
                using(ClothingAnimationSession session=ClothingAnimationSession.Booth(Actor(),new FittingBooth(),null)){
                    try{session.Phase("GetIn",true);}catch(SacsErrorException){timedOut=true;}
                    Check(timedOut&&!session.Ready,"Native timeout invalidates this session");Check(Fake.Sleeps>0&&Fake.Sleeps<=75,"Native default 60 Sim-minute timeout is finite");
                }
            });
            Test("cancellation and world generation invalidate sessions",delegate{
                Sim actor=Actor();ClothingAnimationSession canceled=ClothingAnimationSession.Rack(actor,new ClothingRack(),null);
                Fake.OnSleep=delegate{actor.Reasons=ExitReason.Canceled;};
                Check(!canceled.Phase("Start",true),"Canceled actor must stop waiting");int requests=Fake.Drivers[0].Requests.Count;
                Check(!canceled.Phase("End",true)&&Fake.Drivers[0].Requests.Count==requests,"No state request after cancel");canceled.Dispose();
                Fake.Reset();ClothingAnimationSession stale=ClothingAnimationSession.Rack(Actor(),new ClothingRack(),null);
                Fake.OnSleep=delegate{Bootstrap.Generation++;};
                Check(!stale.Phase("Start",true),"World generation switch stops scene");requests=Fake.Drivers[0].Requests.Count;
                stale.Stop();Check(Fake.Drivers[0].Requests.Count==requests,"Stop must not access old generation");stale.Dispose();
                Check(Fake.Drivers[0].DisposeCalls==1,"Old scene gets disposed");
            });
            Test("destroyed target and unknown phases never request animation",delegate{
                ClothingRack rack=new ClothingRack();using(ClothingAnimationSession session=ClothingAnimationSession.Rack(Actor(),rack,null))
                {Check(!session.Phase("ThisDoesNotExist",true),"Missing graph phase is rejected");Check(Fake.Drivers[0].Requests.Count==0,"Unknown phase does not reach native SMC");rack.Destroy();Check(!session.Phase("Start",true),"Destroyed target cannot animate");Check(Fake.Drivers[0].Requests.Count==0,"Destroyed target does not reach SMC");}
            });
            Test("outfit event 101 is pumped outside synchronous event",delegate{
                int applied=0;
                Fake.OnRequest=delegate(StateMachineClient d,string phase){d.Emit(101);d.Emit(101);Ends(d,1,60);};
                using(ClothingAnimationSession session=ClothingAnimationSession.Booth(Actor(),new FittingBooth(),null))
                {Check(session.Change(delegate{Check(!Fake.InEvent,"Outfit must not change in native script callback");Simulator.Sleep(0);applied++;}),"Change should complete after marker");Check(applied==1,"Repeated 101 must apply outfit once");}
                Fake.Reset();applied=0;Fake.OnRequest=delegate(StateMachineClient d,string phase){Ends(d,1,30);};
                using(ClothingAnimationSession session=ClothingAnimationSession.Booth(Actor(),new FittingBooth(),null))
                {Check(!session.Change(delegate{applied++;}),"Terminal marker without outfit event cannot finish Change");Check(applied==0,"No synthetic outfit change without event 101");}
            });
            Test("parcel visibility and right-hand attachment on 100/101",delegate{
                Sim actor=Actor();GameObject left=new GameObject();left.ParentToSlot(actor,Sim.ContainmentSlots.LeftHand);ClothingParcel parcel=new ClothingParcel();
                Fake.OnRequest=delegate(StateMachineClient d,string phase){d.Emit(100);Check(parcel.GetHiddenFlags()==HiddenFlags.Everything,"100 hides the unattached prop");Fake.Schedule(30,delegate{d.Emit(101);});Ends(d,2,60);};
                using(ClothingAnimationSession session=ClothingAnimationSession.Rack(actor,new ClothingRack(),parcel))
                {Check(parcel.Parent==actor&&actor.Right==parcel&&parcel.GetHiddenFlags()==HiddenFlags.Everything,"Hidden parcel parent prepared before CLIP");Check(session.Phase("GetClothes",true),"Prop acquisition should finish");Check(session.ParcelAttached&&actor.Right==parcel&&parcel.Parent==actor,"101 shows prepared right-hand parcel");Check(actor.Left==left&&left.Parent==actor,"Existing left-hand object stays intact");Check(parcel.GetHiddenFlags()==HiddenFlags.Nothing,"Attached prop is visible");}
                Fake.Reset();actor=Actor();parcel=new ClothingParcel();Fake.OnRequest=delegate(StateMachineClient d,string phase){d.Emit(101);Ends(d,2,30);};
                using(ClothingAnimationSession session=ClothingAnimationSession.Rack(actor,new ClothingRack(),parcel))
                {Check(session.Phase("Start",true),"Normal rack phase still completes");Check(!session.ParcelAttached&&parcel.Parent==actor&&parcel.GetHiddenFlags()==HiddenFlags.Everything,"101 only shows garments during GetClothes");}
            });
            Test("occupied right hand fails acquisition without deleting props",delegate{
                Sim actor=Actor();GameObject held=new GameObject();held.ParentToSlot(actor,Sim.ContainmentSlots.RightHand);ClothingParcel parcel=new ClothingParcel();
                Fake.OnRequest=delegate(StateMachineClient d,string phase){d.Emit(101);Ends(d,2,30);};
                bool rejected=false;try{using(ClothingAnimationSession session=ClothingAnimationSession.Rack(actor,new ClothingRack(),parcel)){session.Phase("GetClothes",true);}}catch(InvalidOperationException){rejected=true;}
                Check(rejected&&actor.Right==held&&parcel.Parent==null,"Occupied hand is rejected before native binding");Check(!held.HasBeenDestroyed&&!parcel.HasBeenDestroyed,"Acquisition cannot destroy either prop");
            });
            Test("published session tolerates yielding acquisition and partial init shutdown",delegate{
                Sim actor=Actor();ClothingAnimationSession scene=ClothingAnimationSession.PrepareBooth(actor,new FittingBooth(),null);Check(Fake.Drivers.Count==0,"Allocation performs no native Acquire");
                Fake.OnAcquire=delegate{Simulator.Sleep(0);};scene.Initialize(null);Check(scene.Ready&&Fake.Sleeps==1,"Fully constructed scene survives native yield");scene.Dispose();
                Fake.Reset();scene=ClothingAnimationSession.PrepareBooth(Actor(),new FittingBooth(),null);Fake.OnAcquire=delegate{Bootstrap.Ready=false;Bootstrap.Generation++;ClothingAnimationSession.Shutdown();};bool aborted=false;try{scene.Initialize(null);}catch(InvalidOperationException){aborted=true;}finally{scene.Dispose();}
                Check(aborted&&Fake.Drivers[0].Actors.Count==0&&Fake.Drivers[0].DisposeCalls==1,"Acquire interrupted by world switch must release late driver before binding actors");
            });
            Test("shutdown and reset exceptions dispose owned SMC once",delegate{
                ClothingAnimationSession a=ClothingAnimationSession.Rack(Actor(),new ClothingRack(),null);ClothingAnimationSession b=ClothingAnimationSession.Booth(Actor(),new FittingBooth(),null);
                Fake.Drivers[0].FailReset=true;ClothingAnimationSession.Shutdown();a.Dispose();b.Dispose();
                foreach(StateMachineClient d in Fake.Drivers)Check(d.ResetCalls==1&&d.DisposeCalls==1,"All drivers disposed once even if Reset throws");Check(Bootstrap.Errors.Count==1,"Reset failure is diagnosed");
            });
            Test("last clothing unit leaves fixture and changes empty model",delegate{
                Fixture f=Fixture.Create(1);ClothingParcel parcel=new ClothingParcel();
                Check(ClothingRetail.Take(f.Visit,f.Stock,parcel),"Available last unit should enter basket");
                Check(f.Rack.Quantity==0&&!f.Rack.HasBeenDestroyed&&f.Rack.DestroyCalls==0,"Sale never destroys permanent rack");
                Check(f.Stock.Display==f.Rack&&f.Stock.Sign==f.Rack&&f.Stock.SoldOut,"Sold-out stock continues to reference rack");
                Check(f.Rack.LastModel.InstanceId==ClothingModels.RackEmptyModel,"Fixture switches to its original empty model");
                Check(f.Visit.BasketItems.Count==1&&f.Visit.BasketItems[0].Object==parcel&&f.Visit.BasketItems[0].Price==200,"One clothing token enters normal checkout basket");
                Check(parcel.BuyerId==f.Actor.SimDescription.SimDescriptionId&&!parcel.InWorld&&Household.Persistence.Attached.Count==1,"Purchase token is persisted for buyer");
                Check(f.Owner.FamilyFunds==1000,"Selecting merchandise does not charge checkout money");
                Check(!ClothingRetail.Take(f.Visit,f.Stock,new ClothingParcel())&&f.Visit.BasketItems.Count==1&&f.Rack.Quantity==0,"No second sale of empty fixture");
                ClothingRetail.RecoverStock(f.Stock);Check(!f.Stock.Removed&&f.Stock.Display==f.Rack,"Save recovery keeps empty fixture restockable");
            });
            Test("budget, quantity and canceled visit reject without mutation",delegate{
                Fixture f=Fixture.Create(1);CustomerBehaviour.CurrentBudget=199;
                Check(!ClothingRetail.Take(f.Visit,f.Stock,new ClothingParcel()),"Over-budget purchase rejected");f.Unchanged();
                CustomerBehaviour.CurrentBudget=1000;ClothingParcel tooMany=new ClothingParcel();tooMany.Quantity=2;
                Check(!ClothingRetail.Take(f.Visit,f.Stock,tooMany),"No partially fulfilled clothing selection");f.Unchanged();
                f.Visit.Phase=VisitPhase.Leaving;Check(!ClothingRetail.Take(f.Visit,f.Stock,new ClothingParcel()),"Canceled visit cannot buy");f.Unchanged();
                f.Visit.Phase=VisitPhase.Browsing;f.Business.Open=false;Check(!ClothingRetail.Take(f.Visit,f.Stock,new ClothingParcel()),"Closed business cannot sell");f.Unchanged();
                f.Business.Open=true;Market.CurrentSession.Reserved=true;Check(!ClothingRetail.Take(f.Visit,f.Stock,new ClothingParcel()),"Reserved rack cannot be taken by another visit");f.Unchanged();
                Market.CurrentSession.Reserved=false;Market.CurrentSession.Visit=new VisitData();Check(!ClothingRetail.Take(f.Visit,f.Stock,new ClothingParcel()),"Stale visit cannot mutate stock");f.Unchanged();
            });
            Test("restock is affordable, authorized and switches full model",delegate{
                Fixture f=Fixture.Create(0);f.Owner.FamilyFunds=250;
                Check(ClothingRetail.NeedsRestock(f.Stock),"Sold-out fixture should be restockable");
                Check(ClothingRetail.Restock(f.Stock,f.Actor),"Owner can restock affordable units");
                Check(f.Rack.Quantity==2&&f.Owner.FamilyFunds==50&&f.Business.StockExpenses==200,"Restock buys only two affordable units");
                Check(!f.Stock.SoldOut&&f.Stock.Sign==null&&f.Stock.Display==f.Rack&&f.Rack.LastModel.InstanceId==ClothingModels.RackModel,"Restock restores full model and clears sold-out marker");
                Check(!ClothingRetail.Restock(f.Stock,f.Actor)&&f.Rack.Quantity==2&&f.Owner.FamilyFunds==50,"No restock without enough funds");
                f.Owner.FamilyFunds=1000;Registry.OwnsFlag=false;Check(!ClothingRetail.Restock(f.Stock,f.Actor)&&f.Rack.Quantity==2,"Unassigned nonowner cannot restock");
                Registry.OwnsFlag=true;f.Rack.UseCount=1;Check(!ClothingRetail.NeedsRestock(f.Stock),"Busy rack should not be selected for restock");
            });
            Test("fixture variants use correct capacity and save visibility cleanup",delegate{
                ClothingRackPremium rack=new ClothingRackPremium();rack.OnStartup();Check(rack.Quantity==15&&rack.Maximum==15&&rack.LastModel.InstanceId==ClothingModels.RackPremiumModel,"Premium stock/model must stay distinct");
                rack.Quantity=0;rack.RefreshModel();Check(rack.LastModel.InstanceId==ClothingModels.RackPremiumEmptyModel,"Premium depleted model is original variant");
                Sim a=Actor(),b=Actor();a.SetHiddenFlags(HiddenFlags.Effects);FittingBooth booth=new FittingBooth();Check(booth.Claim(a,b),"Pair claims booth");Check(booth.UseCount==2&&booth.UsingList.Contains(a)&&booth.UsingList.Contains(b),"Native use list reserves fixture for both actors");booth.HideActor(a);booth.HideActor(b);booth.HideActor(a);
                Check(booth.HiddenActors.Count==2,"Visibility ledger must not duplicate lead");Check(!a.SimRoutingComponent.Enabled&&!b.SimRoutingComponent.Enabled,"Hidden occupants must not block the shared entrance");booth.Recover();
                Check(a.GetHiddenFlags()==HiddenFlags.Effects&&b.GetHiddenFlags()==HiddenFlags.Nothing&&!booth.Busy&&booth.HiddenActors.Count==0&&booth.UseCount==0&&a.SimRoutingComponent.Enabled&&b.SimRoutingComponent.Enabled,"Save recovery restores previous visibility and footprint and clears booth/native use claim");
                Check(booth.Claim(a,null)&&booth.UseCount==1,"Single entrant reserves booth");Check(booth.AdoptPartner(a,b)&&booth.UseCount==2,"Joined partner is added to native use list");
                booth.Release(b);Check(booth.Busy&&booth.UseCount==2,"Partner cannot release lead-owned scene");booth.Release(a);Check(!booth.Busy&&booth.UseCount==0,"Lead release removes both native uses");
                Fixture f=Fixture.Create(3);ClothingRack occupied=new ClothingRack();occupied.LotCurrent=f.Rack.LotCurrent;occupied.AddToUseList(f.Actor);Check(ClothingRetail.Mark(f.Business,occupied)==null,"Occupied rack cannot be marked for sale");Check(occupied.Quantity==10&&!occupied.HasBeenDestroyed&&occupied.UseCount==1,"Rejected marking preserves occupied fixture");
            });
            Console.WriteLine("Clothing production runtime PASS; checks="+checks);return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{ClothingAnimationSession.Shutdown();}
    }
    private sealed class Fixture
    {
        public Sim Actor;public ClothingRack Rack;public BusinessData Business;public StockData Stock;public VisitData Visit;public Household Owner;private int OriginalQuantity;
        public static Fixture Create(int quantity)
        {
            Fixture f=new Fixture();f.Actor=ClothingRuntimeTests.Actor();f.Rack=new ClothingRack();f.Rack.Quantity=quantity;f.OriginalQuantity=quantity;
            Lot lot=new Lot();f.Actor.LotCurrent=lot;f.Rack.LotCurrent=lot;lot.Items.Add(f.Rack);
            f.Business=new BusinessData();f.Owner=new Household();f.Owner.FamilyFunds=1000;
            Registry.CurrentBusiness=f.Business;Registry.CurrentLot=lot;Registry.Owner=f.Owner;
            f.Stock=ClothingRetail.Mark(f.Business,f.Rack);Check(f.Stock!=null,"Production Mark must create fixture stock");
            f.Visit=new VisitData();f.Visit.Business=f.Business;f.Visit.Sim=f.Actor;f.Visit.Stock=f.Stock;
            Market.CurrentSession=new BusinessSession();Market.CurrentSession.Visit=f.Visit;return f;
        }
        public void Unchanged()
        {Check(Rack.Quantity==OriginalQuantity&&Visit.BasketItems.Count==0&&Visit.Basket.Count==0&&Household.Persistence.Attached.Count==0&&!Rack.HasBeenDestroyed,"Rejected sale must preserve rack, basket and persistence");}
    }
}

internal static partial class Fake
{
    internal sealed class Pending{public long At;public Action Action;}
    public static long Ticks;public static int Sleeps;public static bool InEvent,NeverComplete;public static Action<StateMachineClient> OnReset;
    public static List<StateMachineClient> Drivers=new List<StateMachineClient>();
    private static List<Pending> Events=new List<Pending>();
    public static Action<StateMachineClient,string> OnRequest;public static Action OnSleep,OnAcquire;
    public static Dictionary<string,uint[]> GraphActors;
    public static Dictionary<string,Dictionary<string,string[]>> GraphTransitions;
    public static uint HashActor(string name){uint hash=2166136261;foreach(char ch in name.ToLowerInvariant()){hash*=16777619;hash^=ch;}return hash;}
    public static void Schedule(int after,Action action){Events.Add(new Pending{At=Ticks+after,Action=action});}
    public static void Sleep()
    {
        if(InEvent)throw new Exception("Simulator.Sleep was called from synchronous native event");Sleeps++;Ticks+=30;
        Action hook=OnSleep;OnSleep=null;if(hook!=null)hook();
#if BOOTH_TEST
        Engine.ServiceReceiver();
#endif
        foreach(Pending pending in new List<Pending>(Events))if(pending.At<=Ticks){Events.Remove(pending);pending.Action();}
    }
    public static void Reset()
    {
        ClothingAnimationSession.Shutdown();Ticks=0;Sleeps=0;InEvent=false;NeverComplete=false;Drivers.Clear();Events.Clear();OnRequest=null;OnSleep=null;OnAcquire=null;OnReset=null;GraphActors=null;GraphTransitions=null;
        Bootstrap.Ready=true;Bootstrap.Generation=1;Bootstrap.Errors.Clear();Registry.Data=new RegistryData();Registry.CurrentBusiness=null;Registry.CurrentLot=null;Registry.Owner=null;Registry.OwnsFlag=true;Registry.EmployeeFlag=false;
        Market.CurrentSession=null;Market.OwnsProperty=true;Market.RestockCost=100;CustomerBehaviour.CurrentPrice=200;CustomerBehaviour.CurrentBudget=1000;Household.Persistence=new PersistGroup();
    }
}

namespace Sims3.SimIFace
{
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Field)]public class PersistableAttribute:Attribute{public PersistableAttribute(){}public PersistableAttribute(bool value){}}
    [Flags]public enum HiddenFlags:uint{Nothing=0,Model=1,Effects=2,Everything=uint.MaxValue}
    [Flags]public enum ExitReason{None=0,Canceled=1,RouteFailed=2,SynchronizationFailed=4,InterruptionRequested=8,Finished=16,TimedOut=32,ObjectInUse=64,UserCanceled=128,CanceledByScript=256,Default=Canceled|RouteFailed|SynchronizationFailed|InterruptionRequested|Finished}
    public struct ResourceKey{public ulong InstanceId;public uint TypeId,GroupId;public ResourceKey(ulong instance,uint type,uint group){InstanceId=instance;TypeId=type;GroupId=group;}public static readonly ResourceKey kInvalidResourceKey=new ResourceKey();public static bool operator ==(ResourceKey a,ResourceKey b){return a.InstanceId==b.InstanceId&&a.TypeId==b.TypeId&&a.GroupId==b.GroupId;}public static bool operator !=(ResourceKey a,ResourceKey b){return !(a==b);}public override bool Equals(object obj){return obj is ResourceKey&&this==(ResourceKey)obj;}public override int GetHashCode(){return InstanceId.GetHashCode();}}
    public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;}public float Length(){return(float)Math.Sqrt(x*x+y*y+z*z);}public static Vector3 operator *(Vector3 a,float b){return new Vector3(a.x*b,a.y*b,a.z*b);}public static Vector3 operator -(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}public static Vector3 operator -(Vector3 a){return new Vector3(-a.x,-a.y,-a.z);}public static Vector3 operator +(Vector3 a,Vector3 b){return new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);}}
    public interface IEvent{uint EventSubType{get;}uint EventId{get;}string EventMessage{get;}}
    public class SacsErrorException:Exception{}
    public static class Simulator{public static long TicksElapsed(){return Fake.Ticks;}public static void Sleep(uint ticks){Fake.Sleep();}}
    public static class Objects{public static void EnableDropShadow(ulong id,bool enabled){}}
    public sealed class StateMachineClient:IDisposable
    {
        public delegate void Handler(StateMachineClient driver,IEvent ev);
        public event Handler EventFired;
        private Dictionary<uint,List<Handler>> handlers=new Dictionary<uint,List<Handler>>();
        public readonly string Graph;public int ResetCalls,DisposeCalls;public bool FailReset;public bool UseActorBridgeOrigins=true;
        public string Name{get{return Graph;}}
        public readonly List<string> Entries=new List<string>();public readonly List<string> Requests=new List<string>();public readonly List<Sims3.SimIFace.SACS.DriverRequestFlags> RequestFlags=new List<Sims3.SimIFace.SACS.DriverRequestFlags>();public readonly Dictionary<string,GameObject> Actors=new Dictionary<string,GameObject>();
        private StateMachineClient(string graph){Graph=graph;}
        public static StateMachineClient Acquire(Sim actor,string graph){foreach(System.Diagnostics.StackFrame frame in new System.Diagnostics.StackTrace().GetFrames())if(frame.GetMethod().IsConstructor&&frame.GetMethod().DeclaringType==typeof(ClothingAnimationSession))throw new Exception("Native Acquire during clothing constructor is unsafe");if(Fake.OnAcquire!=null)Fake.OnAcquire();StateMachineClient d=new StateMachineClient(graph);Fake.Drivers.Add(d);return d;}
        public static StateMachineClient Acquire(ulong actorId,string graph){return Acquire((Sim)null,graph);}
        public static StateMachineClient NativeStanding(Sim actor){StateMachineClient d=new StateMachineClient("NativeStanding");d.SetActor("x",actor);return d;}
        public void SetActor(string name,GameObject actor){if(Fake.GraphActors!=null&&Fake.GraphActors.ContainsKey(Graph)&&Array.IndexOf(Fake.GraphActors[Graph],Fake.HashActor(name))<0)throw new SacsErrorException();Actors[name]=actor;}
        public void AddPersistentSynchronousScriptEventHandler(uint id,Handler callback){if(!handlers.ContainsKey(id))handlers[id]=new List<Handler>();handlers[id].Add(callback);}
        private string State="Enter";
        public void EnterState(string actor,string state){Entries.Add(actor+":"+state);State=state;}
        private void Request(bool wait,string actor,string phase,int timeout,Sims3.SimIFace.SACS.DriverRequestFlags flags){if(timeout<=0)throw new Exception("Missing native timeout");GameObject obj;Sim sim=Actors.TryGetValue(actor,out obj)?obj as Sim:null;if(UseActorBridgeOrigins&&sim!=null&&sim.BridgeOrigin!=null){BridgeOrigin origin=sim.BridgeOrigin;sim.BridgeOrigin=null;if(origin.Driver!=this)origin.Driver.RequestState(true,origin.Actor,origin.State);}if(Fake.GraphTransitions!=null&&Fake.GraphTransitions.ContainsKey(Graph)){string[] next=Fake.GraphTransitions[Graph][State];if(Array.IndexOf(next,phase)<0)throw new SacsErrorException();}State=phase;long due=Fake.Ticks+60,limit=Fake.Ticks+(long)(60*timeout/1.6);Requests.Add(phase);RequestFlags.Add(flags);if(Fake.OnRequest!=null)Fake.OnRequest(this,phase);if(wait){while(Fake.Ticks<limit&&(Fake.NeverComplete||Fake.Ticks<due))Simulator.Sleep(0);if(Fake.NeverComplete)throw new SacsErrorException();}}
        public void RequestState(bool wait,string actor,string phase){Request(wait,actor,phase,60,Sims3.SimIFace.SACS.DriverRequestFlags.kNone);}
        public void RequestState(string actor,string phase){Request(true,actor,phase,60,Sims3.SimIFace.SACS.DriverRequestFlags.kNone);}
        public void RequestState(bool wait,string actor,string phase,Sims3.SimIFace.SACS.DriverRequestFlags flags){Request(wait,actor,phase,60,flags);}
        public void RequestState(bool wait,string actor,string phase,Sims3.SimIFace.SACS.DriverRequestFlags flags,int timeout){Request(wait,actor,phase,timeout,flags);}
        public void FlushEventQueue(){}public void RemoveAllEventHandlers(){handlers.Clear();}
        public void Emit(uint id){if(EventFired!=null)EventFired(this,null);if(!handlers.ContainsKey(id))return;bool prior=Fake.InEvent;Fake.InEvent=true;try{foreach(Handler h in handlers[id])h(this,null);}finally{Fake.InEvent=prior;}}
        public void Reset(){ResetCalls++;if(Fake.OnReset!=null)Fake.OnReset(this);if(FailReset)throw new SacsErrorException();}
        public void Dispose(){DisposeCalls++;}
    }
}
namespace Sims3.SimIFace.CAS{public enum OutfitCategories{Everyday,Formalwear,Sleepwear,Swimwear,Athletic,Outerwear,Special}}
namespace Sims3.SimIFace.SACS{[Flags]public enum DriverRequestFlags{kNone=0,kInterrupt=2,kShortest=4,kClearQueue=1,kRequestEmulateEdith=64,kRequestInterruptThisMachineOnly=2048,kFastExit=5,kNoRedundancyProtection=384,kRequestEnsureAnimation=512}}
namespace Sims3.Gameplay
{public interface ICustomCarryable{}public delegate void Function();}
namespace Sims3.Gameplay.Abstracts
{
    public partial class GameObject
    {public virtual int Cost{get{return 0;}}
        private static ulong next;public readonly ulong ObjectId=++next;public bool HasBeenDestroyed,InWorld=true;public int UseCount,DestroyCalls,ParentCalls,UnParentCalls,HiddenChanges;public readonly List<Sim> UsingList=new List<Sim>();public GameObject Parent;public Lot LotCurrent;public Vector3 Position,ForwardVector;public ResourceKey LastModel;private HiddenFlags hidden;
        public virtual void OnStartup(){}public virtual string GetLocalizedName(){return "object";}public virtual void Dispose(){HasBeenDestroyed=true;}
        public void Destroy(){DestroyCalls++;Dispose();}public void SetModel(ResourceKey key){LastModel=key;}public void SetPosition(Vector3 value){Position=value;}public void SetForward(Vector3 value){ForwardVector=value;}
        public HiddenFlags GetHiddenFlags(){return hidden;}public void SetHiddenFlags(HiddenFlags flags){if(hidden!=flags)HiddenChanges++;hidden=flags;}
        public bool ParentToSlot(GameObject owner,Sim.ContainmentSlots slot)
        {ParentCalls++;Sim sim=owner as Sim;if(sim==null)return false;GameObject held=slot==Sim.ContainmentSlots.RightHand?sim.Right:sim.Left;if(held!=null&&held!=this)return false;if(Parent!=null)return false;Parent=owner;if(slot==Sim.ContainmentSlots.RightHand)sim.Right=this;else sim.Left=this;return true;}
        public bool UnParent(){UnParentCalls++;Sim sim=Parent as Sim;if(sim!=null){if(sim.Right==this)sim.Right=null;if(sim.Left==this)sim.Left=null;}Parent=null;return true;}
        public void RemoveFromWorld(){InWorld=false;}public List<InteractionObjectPair> Interactions=new List<InteractionObjectPair>();public void AddInteraction(object value){Interactions.Add(new InteractionObjectPair{InteractionDefinition=(InteractionDefinition)value});}public void RemoveInteractionByType(object value){for(int n=0;n<Interactions.Count;n++)if(Interactions[n].InteractionDefinition.GetType()==value.GetType()){Interactions.RemoveAt(n);break;}}
        public bool IsActorUsingMe(Sim actor){return UsingList.Contains(actor);}public void AddToUseList(Sim actor){UsingList.Add(actor);UseCount++;}public void RemoveFromUseList(Sim actor){if(UsingList.Remove(actor))UseCount--;}public void ClearUseList(){UsingList.Clear();UseCount=0;}
        public uint[] GetFootprintNameHashes(){return new uint[0];}public void DisableFootprint(uint value){}
    }
}
namespace Sims3.Gameplay.CAS
{
    public partial class SimDescription
    {private static ulong next;private static Dictionary<ulong,SimDescription> all=new Dictionary<ulong,SimDescription>();public ulong SimDescriptionId;public bool Child;public Sim CreatedSim;public SimDescription(){SimDescriptionId=++next;all[SimDescriptionId]=this;}public static SimDescription Find(ulong id){SimDescription value;return all.TryGetValue(id,out value)?value:null;}}
}
namespace Sims3.Gameplay.Actors
{
    public class FakeSimRouting{public bool Enabled=true;public void EnableDynamicFootprint(){Enabled=true;}public void DisableDynamicFootprint(){Enabled=false;}}
    public partial class Sim:GameObject
    {public StateMachineClient CarryStateMachine;public ClothingNativePosture Posture,Standing;public BridgeOrigin BridgeOrigin;public void SetPostureIdleBridgeOrigin(BridgeOrigin origin){BridgeOrigin=origin;}public enum ContainmentSlots{RightHand,LeftHand}public Sims3.Gameplay.CAS.SimDescription SimDescription;public GameObject Right,Left;
#if !BOOTH_TEST
public GameObject GetObjectInRightHand(){return Right;}
#endif
public Sims3.Gameplay.Interactions.InteractionInstance CurrentInteraction;public ExitReason Reasons;public FakeSimRouting SimRoutingComponent=new FakeSimRouting();public Sim(){Standing=new StandingPosture(this);Posture=Standing;SimDescription=new Sims3.Gameplay.CAS.SimDescription();SimDescription.CreatedSim=this;}public bool HasExitReason(ExitReason reason){return(Reasons&reason)!=0;}public object InheritedPriority(){return null;}}
}
namespace Sims3.Gameplay.Core
{
    public partial class Lot{public List<GameObject> Items=new List<GameObject>();public IEnumerable<T> GetObjects<T>()where T:GameObject{foreach(GameObject obj in Items)if(obj is T)yield return(T)obj;}}
    public class PersistGroup{public List<GameObject> Attached=new List<GameObject>();public void AttachObject(GameObject obj){Attached.Add(obj);}}
    public class Household{public int FamilyFunds;public static PersistGroup Persistence=new PersistGroup();public static PersistGroup GetPersistGroup(){return Persistence;}public void ModifyFamilyFunds(int delta){FamilyFunds+=delta;}}
}
namespace Sims3.Gameplay.Skills{public enum SkillNames{Athletic}}
namespace Sims3.Gameplay.Autonomy{public delegate void Callback();}
namespace Sims3.Gameplay.Interfaces{public interface IHasCustomPrice{int CustomPrice{get;}}public interface INonPurgeableFromNPCInventory{}}
namespace Sims3.Gameplay.Interactions
{public partial class InteractionInstance{public StateMachineClient mCurrentStateMachine;public void AcquireStateMachine(string graph){mCurrentStateMachine=StateMachineClient.Acquire(null,graph);}}public partial class InteractionDefinition{public InteractionInstance CreateInstanceWithCallbacks(GameObject target,Sim actor,object priority,bool autonomous,bool cancellable,object a,object b,Sims3.Gameplay.Autonomy.Callback callback){return new InteractionInstance();}}}
namespace Sims3.Gameplay.ActorSystems
{public static partial class CarrySystem{public static class PutDownHeldObject{public static readonly Sims3.Gameplay.Interactions.InteractionDefinition Singleton=new Sims3.Gameplay.Interactions.InteractionDefinition();}}}

namespace Elanvr.OpenForBusiness
{
    // DTOs and external services are engine/domain boundaries, not copied
    // implementations of the production classes under test.
    public enum BusinessKind{Retail,Restaurant}public enum BadgeKind{Restock}public enum VisitPhase{Browsing,Leaving}
    public class BusinessData{public bool PublicClothing;public object World;public ulong LotId=1,OwnerHouseholdId=1;public BusinessKind Kind=BusinessKind.Retail;public bool Open=true;public int PricePercent=100;public long StockExpenses;public object Employee(ulong id){return Registry.EmployeeFlag?new object():null;}public void Record(double now,string message,int funds){}}
    public class StockData{public bool Pets;public object World;public ulong LotId;public GameObject Display,Sign,Template;public Vector3 Position,Forward;public string Name;public int Value,PricePercent;public bool Clothing,SoldOut,Removed,Manufactured;public bool Available{get{return !SoldOut&&!Removed;}}}
    public partial class VisitData{public BusinessData Business;public Sim Sim;public ulong SimId{get{return Sim==null?0:Sim.SimDescription.SimDescriptionId;}}public VisitPhase Phase=VisitPhase.Browsing;public StockData Stock;public List<BasketItem> BasketItems=new List<BasketItem>();public List<StockData> Basket=new List<StockData>();}
    public class BasketItem{public StockData Stock;public GameObject Object;public int Price,Refund;public ulong OwnerHouseholdId;}
    public partial class BusinessSession{public VisitData Visit;public bool Reserved;public VisitData Find(ulong id){return Visit!=null&&Visit.SimId==id?Visit:null;}public bool IsReserved(StockData stock,VisitData visit){return Reserved;}}
    public class RegistryData{
#if BOOTH_TEST
public List<ClothingBoothMemory> ClothingMemories=new List<ClothingBoothMemory>();
#endif
public List<StockData> Stock=new List<StockData>();}
    public class Talent{public int Badge(BadgeKind kind){return 0;}public void Gain(BadgeKind kind,int amount,int skill){}}
    public static class Registry
    {public static BusinessData At(Lot lot){return null;}public static RegistryData Data=new RegistryData();public static BusinessData CurrentBusiness;public static Lot CurrentLot;public static Household Owner;public static bool OwnsFlag=true,EmployeeFlag;public static Lot Lot(BusinessData b){return CurrentLot;}public static Household Household(BusinessData b){return b==null?null:Owner;}public static bool Owns(Sim s,BusinessData b){return OwnsFlag;}public static Talent Talents(ulong id){return new Talent();}public static StockData StockFor(GameObject obj){foreach(StockData s in Data.Stock)if(s.Display==obj)return s;return null;}public static BusinessData ForStock(StockData stock){return stock!=null&&Data.Stock.Contains(stock)?CurrentBusiness:null;}}
    public static partial class Market{public static BusinessSession CurrentSession;public static bool OwnsProperty=true;public static int RestockCost=100;public static BusinessSession Session(BusinessData b,bool create){return b==Registry.CurrentBusiness?CurrentSession:null;}public static bool OwnsBusinessProperty(BusinessData b){return OwnsProperty;}public static int CostToRestock(StockData s){return RestockCost;}public static int SkillLevel(Sim s,Sims3.Gameplay.Skills.SkillNames name){return 0;}}
    public static class CustomerBehaviour{public static int CurrentPrice=200;public static long CurrentBudget=1000;public static int OfferedPrice(VisitData v,StockData s){return CurrentPrice;}public static long Budget(VisitData v){return CurrentBudget;}}
    public static partial class Bootstrap{public static bool Ready=true;public static int Generation=1;public static List<Exception> Errors=new List<Exception>();public static double Now{get{return Fake.Ticks;}}public static void Notify(Sim a,string m,bool e){}public static void Trace(string message){}public static void Error(string message,Exception error){Errors.Add(error);}public static void Bind(GameObject obj){}}
    public partial class ClothingOutfitLine{}
    public static partial class ClothingActions{public static void Release(ClothingParcel parcel){}}
    public static class ClothingDiagnostics{public static List<string> Lines=new List<string>();public static void Begin(string action,Sim actor,GameObject obj){Record(action,"begin",actor,obj);}public static void Record(string action,string stage,Sim actor,GameObject obj){Lines.Add(action+": "+stage);}}
#if !BOOTH_TEST
    public static class ClothingTrial{public static void Recover(FittingBooth booth){}}
    public static class ClothingBoothInteractions{public static void Bind(FittingBooth booth){}}
    public static class ClothingBoothSocials{public static void BindRack(ClothingRack rack){}}
#endif
    public static class Browse{public sealed class Definition:InteractionDefinition{}public static readonly InteractionDefinition Singleton=new Definition();}
    public static class ClothingBrowse{public static readonly InteractionDefinition Singleton=new Definition();public sealed class Definition:InteractionDefinition{public Definition(){}public Definition(StockData s){} }}
    public static class ClothingBuy{public sealed class Definition:InteractionDefinition{}public static readonly InteractionDefinition Singleton=new Definition();}
#if !BOOTH_TEST
    public static class ClothingTryOn{public sealed class Definition:InteractionDefinition{}public static readonly InteractionDefinition Singleton=new Definition();}
#endif
    public static class ClothingRestock{public sealed class Definition:InteractionDefinition{}public static readonly InteractionDefinition Singleton=new Definition();}
    public static class ClothingSuggest{public sealed class Definition:InteractionDefinition{}public static readonly InteractionDefinition Singleton=new Definition();}
}

namespace Elanvr.OpenForBusiness{public static class TalentBadges{public static void Completed(object sim,object kind){}}}

namespace Sims3.SimIFace{public sealed class BridgeOrigin{public StateMachineClient Driver;public bool IsOnStateMachine(StateMachineClient driver){return Driver==driver;}public StateMachineClient StateMachineClient{get{return Driver;}}public bool UseInterrupt;private Sims3.SimIFace.SACS.DriverRequestFlags flags;public Sims3.SimIFace.SACS.DriverRequestFlags GetRequestFlags(){return flags|(UseInterrupt?Sims3.SimIFace.SACS.DriverRequestFlags.kRequestInterruptThisMachineOnly:0);}public string Actor,State;public BridgeOrigin(StateMachineClient d,string a,bool interrupt,params string[] states):this(d,a,Sims3.SimIFace.SACS.DriverRequestFlags.kFastExit|Sims3.SimIFace.SACS.DriverRequestFlags.kRequestEmulateEdith,states){UseInterrupt=interrupt;}public BridgeOrigin(StateMachineClient d,string a,Sims3.SimIFace.SACS.DriverRequestFlags f,params string[] states){Driver=d;Actor=a;State=states[0];flags=f;}}}
namespace Sims3.Gameplay.Actors{public class ClothingNativePosture{private readonly Sim actor;public StateMachineClient CurrentStateMachine;public int Calls,StartCalls;public ClothingNativePosture(Sim a){actor=a;}public void StartHighLODIdle(){StartCalls++;if(CurrentStateMachine==null)CurrentStateMachine=StateMachineClient.NativeStanding(actor);}public BridgeOrigin Idle(){Calls++;BridgeOrigin outgoing=actor.BridgeOrigin;actor.BridgeOrigin=null;if(outgoing!=null&&outgoing.Driver!=CurrentStateMachine){if(outgoing.Driver.DisposeCalls!=0||outgoing.Driver.ResetCalls!=0)throw new Exception("Bridge source was disposed/reset before idle");outgoing.Driver.RequestState(true,outgoing.Actor,outgoing.State);}return CurrentStateMachine==null?null:new BridgeOrigin(CurrentStateMachine,"x",true,"standing");}}}

namespace Sims3.Gameplay.Actors{public partial class Sim{public sealed class StandingPosture:ClothingNativePosture{public StandingPosture(Sim a):base(a){}}}}
// 0.36.15: RestaurantAnimationBridge recognises seated diners.
namespace Sims3.Gameplay.ActorSystems{public class SittingPosture:Sims3.Gameplay.Actors.ClothingNativePosture{public Sims3.Gameplay.Abstracts.GameObject Container;public SittingPosture(Sims3.Gameplay.Actors.Sim a):base(a){}}}

#if !BOOTH_TEST
namespace Sims3.Gameplay.Interactions{public class InteractionObjectPair{public InteractionDefinition InteractionDefinition;}}
#endif
