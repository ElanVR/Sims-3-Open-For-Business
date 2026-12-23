using System;using Elanvr.OpenForBusiness;using Sims3.SimIFace;
class SentryHover03521Tests{
 static int Checks;static void Check(bool v,string why){Checks++;if(!v)throw new Exception("FAIL: "+why);}
 static void Main(){try{Run();Console.WriteLine("PASS: "+Checks+" single-object Sentry lifecycle/diagnostic checks; native interfaces simulated");}catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}}
 static void Run(){
  foreach(int recipe in new[]{14,15,17}){var body=Native.Seed();body.Home.RecipeId=recipe;Check(WorkbenchSentryHover.Apply(body)&&Native.Rigs==0,"other robots do not change rig");WorkbenchSentryHover.Restore(body);Check(Native.Rigs==0,"other robots untouched during release");OFBDebug.Enabled=true;Check(WorkbenchSentryHover.Diagnostic(body)=="sentryLift=inactive"&&Native.ProbeReads==0&&Native.ClipReads==0,"no experimental observer on other robots");}
  var b=Native.Seed();Check(WorkbenchSentryHover.Apply(b),"private original-object rig accepted");Check(Native.LastRig.InstanceId==1584779380403907447UL&&b.Hidden==HiddenFlags.Model,"rig change temporarily hides single original model");Check(Native.Docks.Count==1&&Native.Children.Count==0,"no visual child or additional gameplay actor");Check(b.Moves==0&&b.Pre==0&&b.Post==0,"height configuration never changes world position");
  Check(WorkbenchSentryHover.Diagnostic(b)=="sentryLift=inactive"&&Native.ClipReads==0&&Native.ProbeReads==0,"debug off makes no native observer reads");OFBDebug.Enabled=true;string detail=WorkbenchSentryHover.Diagnostic(b);Check(detail.Contains("single-object")&&detail.Contains("1.367")&&detail.Contains("nativeWalk@10000")&&detail.Contains("sentryLift@10000"),"diagnostic distinguishes height and active clip priorities");Check(Native.ClipReads==1&&Native.ClipDisposals==1,"native clip handle disposed every observation");
  WorkbenchSentryHover.Restore(b);Check(Native.LastRig.InstanceId==12592106132765383862UL&&b.Hidden==HiddenFlags.Nothing&&b.VisibilityResets==1,"original rig and visibility restored on release");
  b=Native.Seed();b.Home.Robot=null;Check(WorkbenchSentryHover.Apply(b)&&Native.Rigs==0,"foreign ownership not configured");WorkbenchSentryHover.Restore(b);Check(Native.Rigs==0,"foreign ownership not restored by stale lease");
  b=Native.Seed();b.HasBeenDestroyed=true;Check(WorkbenchSentryHover.Apply(b)&&Native.Rigs==0,"destroyed actor not accessed");
  b=Native.Seed();Native.RigOK=false;Check(!WorkbenchSentryHover.Apply(b),"native rig failure rejected");Native.RigOK=true;WorkbenchSentryHover.Restore(b);Check(b.Hidden==HiddenFlags.Nothing,"failed acquisition can restore visible original body");
 }
}
