using System;using Elanvr.OpenForBusiness;using Sims3.SimIFace;
class MunchieHover03522Tests{
 static int Checks;static void Check(bool v,string why){Checks++;if(!v)throw new Exception("FAIL: "+why);}
 static void Main(){try{Run();Console.WriteLine("PASS: "+Checks+" single-object Munchie lifecycle/diagnostic checks; native interfaces simulated");}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
 static Sims3.Gameplay.Objects.ElanvrBusiness.WorkbenchRobotBody Seed(){var b=Native.Seed();b.Home.RecipeId=17;return b;}
 static void Run(){
  foreach(int recipe in new[]{14,15,16}){var body=Seed();body.Home.RecipeId=recipe;Check(WorkbenchMunchieHover.Apply(body)&&Native.Rigs==0,"other robots do not change rig");WorkbenchMunchieHover.Restore(body);Check(Native.Rigs==0,"other robots untouched during release");OFBDebug.Enabled=true;Check(WorkbenchMunchieHover.Diagnostic(body)=="munchieLift=inactive"&&Native.ProbeReads==0&&Native.ClipReads==0,"no experimental observer on other robots");}
  var b=Seed();Check(WorkbenchMunchieHover.Apply(b),"private original-object rig accepted");Check(Native.LastRig.InstanceId==4639460664396580014UL&&b.Hidden==HiddenFlags.Model,"rig change temporarily hides single original model");Check(Native.Docks.Count==1&&Native.Children.Count==0,"no visual child or additional gameplay actor");Check(b.Moves==0&&b.Pre==0&&b.Post==0,"height configuration never changes world position");
  Check(WorkbenchMunchieHover.Diagnostic(b)=="munchieLift=inactive"&&Native.ClipReads==0&&Native.ProbeReads==0,"debug off makes no native observer reads");OFBDebug.Enabled=true;string detail=WorkbenchMunchieHover.Diagnostic(b);Check(detail.Contains("single-object")&&detail.Contains("1.367")&&detail.Contains("nativeWalk@10000")&&detail.Contains("munchieLift@10000"),"diagnostic distinguishes height and active clip priorities");Check(Native.ClipReads==1&&Native.ClipDisposals==1,"native clip handle disposed every observation");
  WorkbenchMunchieHover.Restore(b);Check(Native.LastRig.InstanceId==16650866307438779612UL&&b.Hidden==HiddenFlags.Nothing&&b.VisibilityResets==1,"original rig and visibility restored on release");
  b=Seed();b.Home.Robot=null;Check(WorkbenchMunchieHover.Apply(b)&&Native.Rigs==0,"foreign ownership not configured");WorkbenchMunchieHover.Restore(b);Check(Native.Rigs==0,"foreign ownership not restored by stale lease");
  b=Seed();b.HasBeenDestroyed=true;Check(WorkbenchMunchieHover.Apply(b)&&Native.Rigs==0,"destroyed actor not accessed");
  b=Seed();Native.RigOK=false;Check(!WorkbenchMunchieHover.Apply(b),"native rig failure rejected");Native.RigOK=true;WorkbenchMunchieHover.Restore(b);Check(b.Hidden==HiddenFlags.Nothing,"failed acquisition can restore visible original body");
 }
}
