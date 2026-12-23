using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Objects.CookingObjects;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.Gameplay.Objects.Decorations;
using Sims3.Gameplay.Objects.Environment;
using Sims3.Gameplay.Objects.Miscellaneous;
using Sims3.Gameplay.Services;
using Sims3.SimIFace;

internal static class SentryTracking03524Tests
{
    private static int checks;

    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception("FAIL: " + message);
    }

    private static WorkbenchRobotDock Setup(bool hungry)
    {
        WorkbenchRobotWorker.Stop();
        Bootstrap.Tasks.Clear();
        Bootstrap.Traces.Clear();RobotWorkNative.Phases.Clear();
        Bootstrap.Generation++;
        Bootstrap.Errors = 0;
        Bootstrap.Now = 0;
        Bootstrap.Ready = true;
        GameStates.IsLiveState = true;
        ModRemoval.InProgress = false;
        Registry.BusinessLot = null;
        RobotWorkNative.RouteHook = RobotWorkNative.SleepHook = RobotWorkNative.AddHook = null;
        RobotWorkNative.FactoryHook = RobotWorkNative.ParentHook = RobotWorkNative.FindHook = null;
        RobotWorkNative.RouteOK = RobotWorkNative.HomeOK = RobotWorkNative.PhaseOK = true;
        RobotWorkNative.ParentOK = RobotWorkNative.FindOK = true;
        RobotWorkNative.WrongFactory = false;
        RobotWorkNative.Routes = RobotWorkNative.Homes = RobotWorkNative.BadDraws = 0;
        RobotWorkNative.Sample = 199;
        RobotWorkNative.BadSample = 99;
        RobotWorkNative.FoodSample = 500;
        RobotWorkNative.Created.Clear();
        Recipe.NameToRecipeHash.Clear();
        Recipe.NameToRecipeHash.Add("DimSum", new Recipe { Key = "DimSum" });
        Recipe.NameToRecipeHash.Add("AutumnSalad", new Recipe { Key = "AutumnSalad" });
        Household.ActiveHousehold = new Household { FamilyFunds = 100 };
        Lot lot = new Lot();
        RobotWorkNative.PlacementLot = lot;
        RobotWorkNative.PointLot = lot.LotId;
        RobotWorkNative.PointLevel = 0;
        RobotWorkNative.Point = new Vector3(4, 0);
        lot.Objects.Add(new Sim { IsSelectable = hungry, Motives = new Motives { Hunger = -60 }, LotCurrent = lot });
        WorkbenchRobotDock dock = new WorkbenchRobotDock { RecipeId = 17, LotCurrent = lot };
        WorkbenchRobots.EnsureBody(dock);
        WorkbenchRobotWorker.Bind(dock);
        return dock;
    }

    private static void Drain()
    {
        int remaining = 12;
        while (Bootstrap.Tasks.Count != 0)
        {
            if (--remaining == 0) throw new Exception("FAIL: runaway delivery scheduling");
            Bootstrap.Tasks.Dequeue()();
        }
    }

    private static void Activate(WorkbenchRobotDock dock)
    {
        Check(WorkbenchRobotWorker.Request(dock, true), "can switch on MunchieBot from the regular command");
        Drain();
    }

    private static T Place<T>(WorkbenchRobotDock dock, T obj) where T : GameObject
    {
        obj.LotCurrent = dock.LotCurrent;
        dock.LotCurrent.Objects.Add(obj);
        return obj;
    }

    private static Sim Burglar(out WorkbenchRobotDock dock){dock=Setup(false);dock.RecipeId=16;var sim=Place(dock,new Sim());sim.Position=new Vector3(10,0);sim.Situation=new BurglarSituation{Worker=sim,Lot=dock.LotCurrent,Child=new BurglarSituation.Stealing()};return sim;}
    private static void Run(){
        WorkbenchRobotDock dock;Sim sim=Burglar(out dock);var d=dock;var s=sim;
        RobotWorkNative.RouteHook=delegate{Check(RobotWorkNative.Homes==0,"moving target is tracked before docking");Check(!WorkbenchSentry.HasThreat(d),"same target remains reserved throughout pursuit");if(RobotWorkNative.Routes<3){d.Robot.Position=s.Position;s.Position=new Vector3(s.Position.x+10,0);}else d.Robot.Position=s.Position;};
        Activate(dock);Check(RobotWorkNative.Routes==3&&RobotWorkNative.Homes==1,"three native legs share one sortie and return once");Check(sim.Reactions==1&&dock.Wear==50,"one intervention and wear charge after catching moving burglar");Check(RobotWorkNative.Phases.FindAll(delegate(string p){return p.StartsWith("Undock:");}).Count==1,"no extra takeoff during tracking");
        sim=Burglar(out dock);d=dock;s=sim;RobotWorkNative.RouteHook=delegate{Check(RobotWorkNative.Homes==0,"long pursuit stays away from base");if(RobotWorkNative.Routes<8){d.Robot.Position=s.Position;s.Position=new Vector3(s.Position.x+10,0);}else d.Robot.Position=s.Position;};Activate(dock);Check(RobotWorkNative.Routes==8&&sim.Reactions==1&&RobotWorkNative.Homes==1,"no arbitrary small retry limit on a moving valid threat");
        sim=Burglar(out dock);d=dock;s=sim;RobotWorkNative.RouteHook=delegate{d.Robot.Position=s.Position;s.Position=new Vector3(s.Position.x+10,0);if(RobotWorkNative.Routes==4)d.Powered=false;};Activate(dock);Check(RobotWorkNative.Routes==4&&sim.Reactions==0&&dock.Wear==0,"power off stops a continuing pursuit");
        sim=Burglar(out dock);s=sim;RobotWorkNative.RouteHook=delegate{s.LotCurrent=new Lot();};Activate(dock);Check(RobotWorkNative.Routes==1&&sim.Reactions==0,"do not follow threat to another lot");
        sim=Burglar(out dock);s=sim;RobotWorkNative.RouteHook=delegate{s.Level=1;};Activate(dock);Check(RobotWorkNative.Routes==1&&sim.Reactions==0,"do not follow to a different floor");
        sim=Burglar(out dock);s=sim;RobotWorkNative.RouteHook=delegate{((BurglarSituation)s.Situation).Child=new BurglarSituation.LeaveUnsuccessful();};Activate(dock);Check(RobotWorkNative.Routes==1&&sim.Reactions==0&&dock.Wear==0,"departing burglar is no longer a threat");
        sim=Burglar(out dock);s=sim;RobotWorkNative.RouteHook=delegate{s.HasBeenDestroyed=true;};Activate(dock);Check(RobotWorkNative.Routes==1&&dock.Wear==0,"destroyed target stops pursuit safely");
        sim=Burglar(out dock);RobotWorkNative.RouteOK=false;Activate(dock);Check(RobotWorkNative.Routes==1&&RobotWorkNative.Homes==1&&sim.Reactions==0,"real native route failure does not spin");
        RobotWorkNative.RouteOK=true;d=dock;s=sim;RobotWorkNative.RouteHook=delegate{d.Robot.Position=s.Position;};WorkbenchRobotWorker.Pulse();Drain();Check(sim.Reactions==1,"failed pursuit releases target reservation for a later real attempt");
        sim=Burglar(out dock);Activate(dock);Check(RobotWorkNative.Routes==3&&RobotWorkNative.Homes==1&&sim.Reactions==0,"false success without movement is bounded");
        dock=Setup(false);dock.RecipeId=16;d=dock;sim=Place(dock,new Sim());s=sim;s.Position=new Vector3(10,0);s.CurrentInteraction=Place(dock,new Flamingo()).Kick();RobotWorkNative.RouteHook=delegate{d.Robot.Position=s.Position;s.Position=new Vector3(s.Position.x+10,0);if(RobotWorkNative.Routes==2)s.CurrentInteraction=null;};Activate(dock);Check(RobotWorkNative.Routes==2&&sim.Reactions==0&&sim.InteractionQueue.Cancellations==0,"completed mischief is not treated as an ongoing crime");
        sim=Burglar(out dock);d=dock;s=sim;dock.Powered=true;dock.Defective=true;RobotWorkNative.RouteHook=delegate{d.Robot.Position=s.Position;s.Level=1;};Check(!WorkbenchSentry.Intervene(dock,delegate{return true;},delegate{return true;},true)&&sim.Reactions==0,"malfunction also rechecks eligibility after reaching moving target");
        sim=Burglar(out dock);RobotWorkNative.RouteHook=delegate{Bootstrap.Generation++;};Activate(dock);Check(RobotWorkNative.Routes==1&&RobotWorkNative.Homes==0&&dock.Wear==0,"world transition aborts without mutating the old world");
    }
    private static void Main(){try{Run();Console.WriteLine("PASS: "+checks+" actual Sentry moving-target pursuit checks; native route boundaries simulated");}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
}
