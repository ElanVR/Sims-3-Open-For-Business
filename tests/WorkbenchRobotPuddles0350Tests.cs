using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
static class PuddleTests
{
 static int Count;static void Check(bool v,string text){Count++;if(!v)throw new Exception("FAIL: "+text);}
 static WorkbenchRobotDock Fresh(){Bootstrap.Generation++;Bootstrap.Ready=true;ModRemoval.InProgress=false;WorkbenchRobotPuddles.Stop();PuddleNative.Lots.Clear();PuddleNative.Blocked.Clear();PuddleNative.Points.Clear();PuddleNative.Available=PuddleNative.RouteOK=PuddleNative.PhaseOK=true;PuddleNative.Routes=PuddleNative.Removed=PuddleNative.WearJobs=0;PuddleNative.RouteHook=null;PuddleNative.PhaseHook=null;PuddleNative.WearHook=null;Lot l=new Lot{LotId=(ulong)Bootstrap.Generation};PuddleNative.Lots.Add(l);var d=new WorkbenchRobotDock{LotCurrent=l,Robot=new WorkbenchRobotBody{RoutingComponent=new WorkbenchRobotRouting()}};return d;}
 static LotLocation Add(WorkbenchRobotDock d,int x,int z,int level){LotLocation l=new LotLocation{mX=x,mZ=z,mLevel=(sbyte)level,mRoom=99};d.LotCurrent.PuddleManager.Add(l);return l;}
 static void Clean(WorkbenchRobotDock d){int generation=Bootstrap.Generation;WorkbenchRobotPuddles.Clean(d,delegate{return Bootstrap.Ready&&generation==Bootstrap.Generation;},delegate{return true;});}
 static void Main(){try{
  var d=Fresh();Add(d,3,0,0);Add(d,1,0,0);Add(d,2,0,1);Clean(d);Check(PuddleNative.Removed==2&&PuddleNative.Routes==2,"native removal on own floor only");Check(PuddleNative.Points[0].x==1,"nearest puddle first");Check(PuddleNative.RouteRoom==World.Room,"fresh room after building edits");
  Check(PuddleNative.WearJobs==2,"each removed puddle counts as one completed wear job");
  d=Fresh();Add(d,1,0,0);Add(d,2,0,0);PuddleNative.WearHook=delegate(WorkbenchRobotDock dock){dock.Powered=false;};Clean(d);Check(PuddleNative.Removed==1&&PuddleNative.WearJobs==1,"work stops between puddles after wear switches the robot off");
  d=Fresh();var l=Add(d,1,0,0);PuddleNative.Blocked.Add(l);Clean(d);Check(PuddleNative.Routes==0&&PuddleNative.Removed==0,"occupied puddle excluded");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.RouteHook=delegate{PuddleNative.Blocked.Add(l);};Clean(d);Check(PuddleNative.Removed==0,"new obstruction after route protected");PuddleNative.Blocked.Clear();PuddleNative.RouteHook=null;Clean(d);Check(PuddleNative.Removed==1,"puddle still eligible after transient obstruction");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.PhaseHook=delegate(string s){if(s=="Work")PuddleNative.Blocked.Add(l);};Clean(d);Check(PuddleNative.Removed==0,"new obstruction during animation protected");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.RouteHook=delegate{Bootstrap.Generation++;};Clean(d);Check(PuddleNative.Removed==0,"world switch during route protected");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.PhaseHook=delegate(string s){if(s=="Work")Bootstrap.Generation++;};Clean(d);Check(PuddleNative.Removed==0,"world switch during work protected");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.RouteHook=delegate{d.Powered=false;};Clean(d);Check(PuddleNative.Removed==0,"switch off during route protected");d.Powered=true;PuddleNative.RouteHook=null;Clean(d);Check(PuddleNative.Removed==1,"cancel releases target reservation");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.RouteOK=false;Clean(d);Clean(d);Check(PuddleNative.Routes==1,"unreachable puddle is not retried endlessly");WorkbenchRobotPuddles.Forget(d);Clean(d);Check(PuddleNative.Routes==2,"explicit reset clears failed location");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.RouteOK=false;Clean(d);int initial=PuddleNative.Routes;PuddleNative.RouteOK=true;Bootstrap.Now+=4;Clean(d);Check(PuddleNative.Routes==initial,"cooldown prevents immediate repeat sortie");Bootstrap.Now+=1;Clean(d);Check(PuddleNative.Removed==1&&PuddleNative.Routes==initial+1,"same failed puddle retried after five minutes without power cycle");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.RouteOK=false;Clean(d);PuddleNative.RouteOK=true;World.Room++;Clean(d);Check(PuddleNative.Removed==1,"wall edit changing room invalidates failed puddle immediately");
  d=Fresh();l=Add(d,1,0,0);var second=new WorkbenchRobotDock{LotCurrent=d.LotCurrent,Robot=new WorkbenchRobotBody{RoutingComponent=new WorkbenchRobotRouting()}};bool other=false;PuddleNative.RouteHook=delegate{if(other)return;other=true;Clean(second);};Clean(d);Check(other&&PuddleNative.Routes==1&&PuddleNative.Removed==1,"one lease across yielding robots");
  d=Fresh();l=Add(d,1,0,0);PuddleNative.RouteHook=delegate{throw new InvalidOperationException();};bool threw=false;try{Clean(d);}catch(InvalidOperationException){threw=true;}PuddleNative.RouteHook=null;Clean(d);Check(threw&&PuddleNative.Removed==1,"exception releases only owned reservation");
  d=Fresh();Add(d,1,0,0);var otherLot=new Lot{LotId=999};PuddleNative.Lots.Add(otherLot);otherLot.PuddleManager.Add(l);Clean(d);Check(otherLot.PuddleManager.Has(l)&&PuddleNative.Removed==1,"foreign lot untouched");
  d=Fresh();Add(d,1,0,0);d.RecipeId=14;Clean(d);Check(PuddleNative.Routes==0,"hydro does not clean puddles");d.RecipeId=15;d.Powered=false;Clean(d);Check(PuddleNative.Routes==0,"off robot does not clean");
  Console.WriteLine("Robot puddles PASS: "+Count+" checks");
 }catch(Exception ex){Console.WriteLine("FAIL: "+ex.Message);Environment.Exit(1);}}
}
