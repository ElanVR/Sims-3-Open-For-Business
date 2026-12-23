using System;using System.Collections.Generic;using System.Reflection;using Elanvr.OpenForBusiness;using Sims3.UI;using Sims3.UI.Hud;using Sims3.SimIFace;using Sims3.Gameplay.Objects.ElanvrBusiness;
class AwningVisibilityTests0308
{
 static int Checks;static void Check(bool ok,string text){Checks++;if(!ok)throw new Exception(text);}
 static void Tick(){typeof(AwningVisibility).GetField("Next",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,DateTime.MinValue);UIManager.Main.Pulse();}
 static CommercialAwning Obj(uint flags,bool owned){var o=new CommercialAwning{ObjectId=new ObjectGuid((ulong)CommercialAwning.All.Count+1),Flags=flags,WallViewHidden=owned};CommercialAwning.All.Add(o);return o;}
 static void Mode(Hud h,WallMode mode){h.Set(mode);Tick();BusinessBuildTools.Flush();}
 static void Main(){
  var hud=new Hud();Responder.Instance.HudModel=hud;var a=Obj(0,false);var preview=Obj(2,false);var legacy=Obj(4,false);var foreign=Obj(1,false);var saved=Obj(5,true);
  AwningVisibility.Start();AwningVisibility.Start();BusinessBuildTools.Flush();Check(hud.Subscribers==1&&UIManager.Main.Subscribers==1,"start idempotently subscribes to real shared HUD contract");Check(saved.Flags==4&&!saved.WallViewHidden,"saved owned hide flag restored on loading walls-up");
  hud.Set(WallMode.WallsCutaway);Check(a.Flags==0&&preview.Flags==2,"wall event only invalidates state, no native object mutation in callback");Tick();Check(BusinessBuildTools.Queue.Count==1,"batch deferred to simulator");BusinessBuildTools.Flush();
  Check(a.Flags==1&&preview.Flags==3&&legacy.Flags==5,"cutaway hides root/support/preview and preserves other hidden bits");Check(foreign.Flags==1&&!foreign.WallViewHidden,"pre-existing foreign model hide is not acquired");
  Mode(hud,WallMode.WallsDown);Check(a.Flags==1&&a.WallViewHidden,"walls-down remains hidden");
  var created=Obj(6,false);AwningVisibility.Bind(created);Check(created.Flags==7,"newly instantiated awning is hidden immediately while walls down");
  Mode(hud,WallMode.WallsUp);Check(a.Flags==0&&preview.Flags==2&&legacy.Flags==4&&created.Flags==6,"walls-up restores only owned model bit");Check(foreign.Flags==1,"foreign model hide survives restoring walls up");
  var replacement=new Hud();replacement.Set(WallMode.WallsDown);Responder.Instance.HudModel=replacement;Tick();BusinessBuildTools.Flush();Check(hud.Subscribers==0&&replacement.Subscribers==1&&a.Flags==1,"HUD replacement rebinds once without relying on build mode");
  replacement.Set(WallMode.WallsUp);Tick();AwningVisibility.Stop();int writes=World.Writes;BusinessBuildTools.Flush();Check(World.Writes==writes&&a.Flags==0,"queued old-world batch cannot hide after Stop");Check(replacement.Subscribers==0&&UIManager.Main.Subscribers==0,"shutdown releases both native event subscriptions");
  replacement.Set(WallMode.WallsDown);AwningVisibility.Start();Tick();AwningVisibility.Stop();AwningVisibility.Start();BusinessBuildTools.Flush();Check(a.Flags==1&&replacement.Subscribers==1,"stop/start with same world generation isolates old queued epoch");
  replacement.Set(WallMode.WallsUp);Tick();Bootstrap.Generation++;BusinessBuildTools.Flush();Check(a.Flags==1,"old-generation work rejected");Tick();BusinessBuildTools.Flush();Check(a.Flags==0,"dirty state retried in new generation");
  a.Fail=true;Mode(replacement,WallMode.WallsDown);Check(created.Flags==7&&Bootstrap.Errors>0,"one failing object does not prevent others updating");a.Fail=false;
  AwningVisibility.Stop();Responder.Instance.HudModel=null;AwningVisibility.Start();Tick();BusinessBuildTools.Flush();Check(UIManager.Main.Subscribers==1,"no HUD at startup remains recoverable");var late=new Hud();late.Set(WallMode.WallsCutaway);Responder.Instance.HudModel=late;Tick();BusinessBuildTools.Flush();Check(a.Flags==1&&late.Subscribers==1,"late HUD availability applies selected wall view");
  AwningVisibility.Stop();Check(a.Flags==0&&created.Flags==6&&foreign.Flags==1,"cleanup preserves original flags");Console.WriteLine("PASS "+Checks+" production wall-view ownership, live/build, queued work and save-recovery assertions; native renderer not executed");
 }
}
namespace Sims3.Gameplay{public delegate void Function();public static class Queries{public static T[] GetObjects<T>(){return CommercialAwning.All.ConvertAll<T>(delegate(CommercialAwning x){return(T)(object)x;}).ToArray();}}}
namespace Sims3.SimIFace{
 public enum HiddenFlags:uint{Nothing=0,Model=1,Footprint=2,Darklot=4}
 public struct ObjectGuid{public ulong Id;public ObjectGuid(ulong x){Id=x;}}
 public static class World{public static int Writes;public static uint ObjectGetHiddenFlags(ObjectGuid id){var o=CommercialAwning.All.Find(delegate(CommercialAwning x){return x.ObjectId.Id==id.Id;});if(o.Fail)throw new Exception("stale native object");return o.Flags;}public static void ObjectSetHiddenFlags(ObjectGuid id,uint f){Writes++;CommercialAwning.All.Find(delegate(CommercialAwning x){return x.ObjectId.Id==id.Id;}).Flags=f;}}
}
namespace Sims3.UI{
 public class UIEventArgs{}public class WindowBase{public bool Disposed;}
 public class Window:WindowBase{private event Action<WindowBase,UIEventArgs> Callback;public int Subscribers;public event Action<WindowBase,UIEventArgs> Tick{add{Callback+=value;Subscribers++;}remove{Callback-=value;Subscribers--;}}public void Pulse(){if(Callback!=null)Callback(this,new UIEventArgs());}}
 public static class UIManager{public static readonly Window Main=new Window();public static Window GetMainWindow(){return Main;}}
 public class Responder{public static readonly Responder Instance=new Responder();public IHudModel HudModel;}
}
namespace Sims3.UI.Hud{
 public enum WallMode{WallsUp,WallsCutaway,WallsDown,Count}public delegate void WallModeChangedCallback();
 public interface IHudModel{WallMode WallMode{get;set;}event WallModeChangedCallback WallModeChanged;}
 public class Hud:IHudModel{public WallMode WallMode{get;set;}public int Subscribers;private event WallModeChangedCallback Callback;public event WallModeChangedCallback WallModeChanged{add{Callback+=value;Subscribers++;}remove{Callback-=value;Subscribers--;}}public void Set(WallMode mode){WallMode=mode;if(Callback!=null)Callback();}}
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class CommercialAwning{public static readonly List<CommercialAwning> All=new List<CommercialAwning>();public ObjectGuid ObjectId;public bool HasBeenDestroyed,WallViewHidden,Fail;public uint Flags;}}
namespace Elanvr.OpenForBusiness{
 public static class Bootstrap{public static int Generation=1,Errors;public static void Trace(string text){}public static void Error(string stage,Exception ex){Errors++;}}
 public static class BusinessBuildTools{public static readonly List<Sims3.Gameplay.Function> Queue=new List<Sims3.Gameplay.Function>();public static void Defer(Sims3.Gameplay.Function f){Queue.Add(f);}public static void Flush(){while(Queue.Count>0){var f=Queue[0];Queue.RemoveAt(0);f();}}}
}
