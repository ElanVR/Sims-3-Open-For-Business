using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;

namespace Sims3.SimIFace
{
    public enum ProductVersion { BaseGame }
    public enum HiddenFlags { Nothing, Model, Everything }
    public enum ExitReason { Default }
    public enum Slot { LeftHand, RightHand }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}
        public static Vector3 operator*(Vector3 a,float b){return new Vector3(a.x*b,a.y*b,a.z*b);}
    }
    public static class ResourceUtils
    {
        public static uint HashString32(string name){return UInt32.Parse(name.Substring(name.LastIndexOf('_')+1));}
    }
    public interface IEvent {}
    public sealed class StateMachineClient:IDisposable
    {
        public string Name;
        public bool UseActorBridgeOrigins=true;
        public int Resets,Disposals;
        public readonly Dictionary<string,object> Actors=new Dictionary<string,object>();
        private readonly Dictionary<uint,Action<StateMachineClient,IEvent>> handlers=new Dictionary<uint,Action<StateMachineClient,IEvent>>();
        public static StateMachineClient Acquire(Sim actor,string name)
        {
            if(Native.AcquireHook!=null)Native.AcquireHook();
            Native.Driver=new StateMachineClient{Name=name};return Native.Driver;
        }
        public void SetActor(string role,object actor){Actors[role]=actor;}
        public void AddPersistentSynchronousScriptEventHandler(uint id,Action<StateMachineClient,IEvent> callback){handlers[id]=callback;}
        public void EnterState(string actor,string state){}
        public void RequestState(bool wait,string actor,string state,Sims3.SimIFace.SACS.DriverRequestFlags flags,int priority)
        {
            Native.States.Add(state);
            if(Native.PhaseHook!=null)Native.PhaseHook();
        }
        public void Emit(uint id){handlers[id](this,null);}
        public void FlushEventQueue(){}
        public void Reset(){Resets++;}
        public void Dispose(){Disposals++;}
    }
}
namespace Sims3.SimIFace.SACS { public enum DriverRequestFlags { kRequestEmulateEdith } }
namespace Sims3.Gameplay
{
    public static class GlobalFunctions
    {
        public static object CreateObjectOutOfWorld(string name,ProductVersion version)
        {
            if(Native.FactoryNull)return null;
            var prop=new BusinessAnimationProp();
            Native.Props.Add(prop);return prop;
        }
    }
}
namespace Sims3.Gameplay.Abstracts
{
    public class GameObject
    {
        public bool HasBeenDestroyed,InWorld=true,InInventory;
        public object LotCurrent=Native.Lot;
        public GameObject Parent;
        public Vector3 Position,ForwardVector=new Vector3(0,0,1);
        public HiddenFlags Hidden;
        private Slot parentSlot;
        public void SetHiddenFlags(HiddenFlags flags){Hidden=flags;}
        public void SetPosition(Vector3 value){Position=value;}
        public void SetForward(Vector3 value){ForwardVector=value;}
        public void AddToWorld(){if(Native.AddHook!=null)Native.AddHook();}
        public bool ParentToSlot(GameObject parent,Slot slot)
        {
            Sim actor=parent as Sim;
            if(actor!=null&&actor.Slots.ContainsKey(slot)&&actor.Slots[slot]!=this)return false;
            UnParent();Parent=parent;parentSlot=slot;
            if(actor!=null)actor.Slots[slot]=this;
            return true;
        }
        public void UnParent()
        {
            Sim actor=Parent as Sim;
            if(actor!=null&&actor.Slots.ContainsKey(parentSlot)&&actor.Slots[parentSlot]==this)actor.Slots.Remove(parentSlot);
            Parent=null;
        }
        public void Destroy(){UnParent();HasBeenDestroyed=true;}
    }
}
namespace Sims3.Gameplay.Interactions { public class InteractionInstance {} }
namespace Sims3.Gameplay.Actors
{
    public sealed class Description { public bool Child; }
    public sealed class Bridge { public bool IsOnStateMachine(StateMachineClient driver){return true;} }
    public sealed class Sim:Sims3.Gameplay.Abstracts.GameObject
    {
        public Description SimDescription=new Description();
        public InteractionInstance CurrentInteraction;
        public bool Exit;
        public Bridge BridgeOrigin;
        public readonly Dictionary<Slot,Sims3.Gameplay.Abstracts.GameObject> Slots=new Dictionary<Slot,Sims3.Gameplay.Abstracts.GameObject>();
        public static class ContainmentSlots { public const Slot LeftHand=Slot.LeftHand,RightHand=Slot.RightHand; }
        public object GetContainedObject(Slot slot){return Slots.ContainsKey(slot)?Slots[slot]:null;}
        public bool HasExitReason(ExitReason reason){return Exit;}
        public bool RouteToSlot(Sims3.Gameplay.Abstracts.GameObject target,Slot slot){Native.RouteSlot=(int)slot;return Native.RouteOk;}
        public bool RouteToPointRadius(Vector3 point,float radius){Native.Radial=true;return Native.RouteOk;}
        public bool RouteTurnToFace(Vector3 point){return Native.RouteOk;}
    }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
    public class WorkbenchArtifact:Sims3.Gameplay.Abstracts.GameObject { public Sim User;public bool Defective,HiddenForPlay,InProgress; }
    public sealed class CraftBrick:WorkbenchArtifact {}
    public sealed class CraftFireTruck:WorkbenchArtifact {}
    public sealed class CraftToyRobot:WorkbenchArtifact {}
    public sealed class CraftKite:WorkbenchArtifact {}
    public sealed class CraftKiteEvil:WorkbenchArtifact {}
    public sealed class CraftSprinkler:WorkbenchArtifact {}
    public sealed class CraftSprinklerEvil:WorkbenchArtifact {}
    public sealed class CraftJackBox:WorkbenchArtifact {}
    public sealed class BusinessAnimationProp:Sims3.Gameplay.Abstracts.GameObject {}
}
namespace Elanvr.OpenForBusiness
{
    public static class Bootstrap { public static int Generation=1;public static bool Ready=true; }
    public static class ModRemoval { public static bool InProgress; }
    public static class SaleUse { public static bool Blocked(object toy){return Native.ForSale;} }
    public static class BusinessAnimationHandoff
    {
        public static bool Idle(Sim actor,int generation){return true;}
        public static bool Exit(Sim actor,StateMachineClient driver,int generation){Native.Exits++;return true;}
    }
}
public static class Native
{
    public static readonly object Lot=new object();
    public static StateMachineClient Driver;
    public static bool FactoryNull,RouteOk=true,ForSale,Radial;
    public static int RouteSlot,Exits;
    public static Action AcquireHook,AddHook,PhaseHook;
    public static readonly List<BusinessAnimationProp> Props=new List<BusinessAnimationProp>();
    public static readonly List<string> States=new List<string>();
    public static void Reset()
    {
        Driver=null;FactoryNull=ForSale=Radial=false;RouteOk=true;RouteSlot=-1;Exits=0;
        AcquireHook=AddHook=PhaseHook=null;Props.Clear();States.Clear();
        Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;
    }
}
class OriginalToySceneTests
{
    private static int checks;
    private static void Check(bool condition,string name){checks++;if(!condition)throw new Exception("FAIL: "+name);}
    private static WorkbenchOriginalToyScene Scene(WorkbenchArtifact toy,out Sim actor)
    {
        actor=new Sim{CurrentInteraction=new InteractionInstance()};
        toy.User=actor;return new WorkbenchOriginalToyScene(actor,toy,actor.CurrentInteraction);
    }
    private static void Cleared(WorkbenchArtifact target,StateMachineClient driver)
    {
        Check(!target.HasBeenDestroyed,"original unit survives");
        Check(!target.HiddenForPlay&&target.Hidden==HiddenFlags.Nothing,"visible target restored");
        foreach(var prop in Native.Props)Check(prop.HasBeenDestroyed&&prop.Parent==null,"owned accessory removed");
        if(driver!=null)Check(driver.Resets==1&&driver.Disposals==1,"one native driver release");
    }
    static void Main()
    {
        foreach(bool child in new[]{false,true})
            foreach(WorkbenchArtifact toy in new WorkbenchArtifact[]{new CraftBrick(),new CraftFireTruck(),new CraftToyRobot(),new CraftKite(),new CraftSprinkler(),new CraftJackBox()})
            {
                Native.Reset();Sim actor;var scene=Scene(toy,out actor);actor.SimDescription.Child=child;
                Check(scene.Route(),"native route accepted");
                Check(scene.Start(false),"original graph acquired");
                Check(Native.Driver.Name.StartsWith("ElanvrOFB0351Toy")&&Native.Driver.Name.EndsWith(child?"c":"a"),"original graph and age");
                Check(!Native.Driver.UseActorBridgeOrigins,"bridge origin is disabled");
                Check(scene.Phase("Start")&&scene.Phase("Start"),"finite repeated phase requests");
                Check(Native.States[1]=="Start2","repeated phase has separate finite state");
                scene.Dispose();scene.Dispose();Cleared(toy,Native.Driver);
            }
        Native.Reset();Sim repairer;var robot=new CraftToyRobot();var repair=Scene(robot,out repairer);
        Check(repair.Start(true),"prepare original repair props");
        Native.Driver.Emit(101);Native.Driver.Emit(102);Native.Driver.Emit(105);
        Check(repairer.GetContainedObject(Slot.RightHand)!=null&&repairer.GetContainedObject(Slot.LeftHand)!=null,"robot right, screwdriver left");
        Native.Driver.Emit(106);Native.Driver.Emit(103);Native.Driver.Emit(104);
        Check(!robot.HiddenForPlay,"original robot reappears on its event");
        repair.Dispose();Cleared(robot,Native.Driver);

        Native.Reset();Sim pilot;var kite=new CraftKite();var fly=Scene(kite,out pilot);
        Check(fly.Start(false),"prepare kite");
        Native.Driver.Emit(101);Native.Driver.Emit(103);Native.Driver.Emit(111);
        Check(pilot.GetContainedObject(Slot.RightHand)!=null&&pilot.GetContainedObject(Slot.LeftHand)!=null,"kite and spool follow original hand events");
        Native.Driver.Emit(102);Native.Driver.Emit(112);Native.Driver.Emit(104);
        fly.Dispose();Cleared(kite,Native.Driver);

        Native.Reset();Sim cancelledActor;var interrupted=new CraftKite();var interruptedScene=Scene(interrupted,out cancelledActor);
        Check(interruptedScene.Start(false),"prepare interruption");
        Native.PhaseHook=delegate{cancelledActor.Exit=true;};
        Check(!interruptedScene.Phase("Play1"),"native cancellation rejects completion");
        interruptedScene.Dispose();Cleared(interrupted,Native.Driver);

        Native.Reset();Sim failureActor;var failureToy=new CraftToyRobot();var failure=Scene(failureToy,out failureActor);
        Native.AddHook=delegate{throw new InvalidOperationException("native AddToWorld failure");};
        bool threw=false;
        try{failure.Start(false);}catch(InvalidOperationException){threw=true;}finally{failure.Dispose();}
        Check(threw,"actual native error propagates");Cleared(failureToy,Native.Driver);

        Native.Reset();Sim staleActor;var staleToy=new CraftKite();var stale=Scene(staleToy,out staleActor);
        Native.AddHook=delegate{Bootstrap.Generation++;};
        Check(!stale.Start(false),"world change during accessory creation stops scene");
        stale.Dispose();
        foreach(var prop in Native.Props)Check(prop.HasBeenDestroyed,"uncommitted world-change accessory removed");
        Console.WriteLine("PASS: "+checks+" original toy scene lifecycle assertions; native calls simulated");
    }
}
