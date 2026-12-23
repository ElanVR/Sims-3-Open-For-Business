using System;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
static class RemoteTests
{
 static int Count;static void Check(bool v,string m){Count++;if(!v)throw new Exception("FAIL: "+m);}
 static Sim Fresh(){Bootstrap.Ready=true;Bootstrap.Generation++;ModRemoval.InProgress=false;RemoteNative.Drivers.Clear();RemoteNative.Props.Clear();RemoteNative.FactoryHook=RemoteNative.ParentHook=RemoteNative.AcquireHook=RemoteNative.EnterHook=RemoteNative.RequestHook=RemoteNative.IdleHook=RemoteNative.ExitHook=null;RemoteNative.ParentOK=true;RemoteNative.ResetFail=RemoteNative.DisposeFail=RemoteNative.UnparentFail=RemoteNative.BindBridge=false;return new Sim{CurrentInteraction=new InteractionInstance()};}
 static bool Play(Sim s){return WorkbenchRemoteScene.Play(s.CurrentInteraction,s);}
 static void Clean(){foreach(var p in RemoteNative.Props)Check(p.Destroyed==1&&p.Parent==null,"owned prop removed once");foreach(var d in RemoteNative.Drivers)Check(d.Resets==1&&d.Disposals==1,"owned driver released once");}
 static void Main()
 {
  try{
   Sim s=Fresh();Check(Play(s)&&RemoteNative.Drivers[0].Graph=="ElanvrOFB0350Remote","adult original graph");Clean();
   s=Fresh();s.SimDescription.Child=true;Check(Play(s)&&RemoteNative.Drivers[0].Graph=="ElanvrOFB0350RemoteChild","child original graph");Clean();
   s=Fresh();s.SimDescription.ChildOrAbove=false;Check(!Play(s)&&RemoteNative.Props.Count==0,"no toddler adult fallback");
   s=Fresh();s.Held=new object();Check(!Play(s)&&RemoteNative.Props.Count==0,"no replacement of held object");
   s=Fresh();s.InWorld=false;Check(!Play(s)&&RemoteNative.Props.Count==0,"no unloaded actor");
   s=Fresh();ModRemoval.InProgress=true;Check(!Play(s)&&RemoteNative.Props.Count==0,"no removal-time scene");
   for(int stage=0;stage<7;stage++){
    s=Fresh();Action change=delegate{Bootstrap.Generation++;};if(stage==0)RemoteNative.IdleHook=change;if(stage==1)RemoteNative.FactoryHook=change;if(stage==2)RemoteNative.ParentHook=change;if(stage==3)RemoteNative.AcquireHook=change;if(stage==4)RemoteNative.EnterHook=change;if(stage==5)RemoteNative.RequestHook=change;if(stage==6)RemoteNative.ExitHook=change;Check(!Play(s),"world switch stage "+stage);if(stage<5&&RemoteNative.Drivers.Count>0)Check(RemoteNative.Drivers[0].Requests==0,"no body request after world switch");Clean();
   }
   s=Fresh();RemoteNative.AcquireHook=delegate{s.CurrentInteraction=new InteractionInstance();};Check(!Play(s)&&RemoteNative.Drivers[0].Requests==0,"replacement interaction not animated");Clean();
   s=Fresh();RemoteNative.ParentOK=false;Check(!Play(s)&&RemoteNative.Drivers.Count==0,"failed attach never acquires scene");Clean();
   s=Fresh();RemoteNative.RequestHook=delegate{throw new InvalidOperationException();};bool thrown=false;try{Play(s);}catch(InvalidOperationException){thrown=true;}Check(thrown,"native error remains visible to caller");Clean();
   s=Fresh();RemoteNative.BindBridge=true;Check(Play(s)&&s.BridgeOrigin==null,"remove own released bridge");Clean();
   s=Fresh();RemoteNative.BindBridge=true;var foreign=new Sims3.SimIFace.BridgeOrigin{Owner=new Sims3.SimIFace.SACS.StateMachineClient()};RemoteNative.RequestHook=delegate{s.BridgeOrigin=foreign;};Check(Play(s)&&s.BridgeOrigin==foreign,"preserve successor bridge");Clean();
   for(int fault=0;fault<3;fault++){
    s=Fresh();RemoteNative.ResetFail=fault==0;RemoteNative.DisposeFail=fault==1;RemoteNative.UnparentFail=fault==2;thrown=false;try{Play(s);}catch(InvalidOperationException){thrown=true;}Check(thrown,"cleanup fault propagates "+fault);Clean();
   }
   Console.WriteLine("Remote lifecycle PASS: "+Count+" checks");
  }catch(Exception e){Console.WriteLine("FAIL: "+e.Message);Environment.Exit(1);}
 }
}
