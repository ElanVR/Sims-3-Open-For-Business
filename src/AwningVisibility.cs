using System;using System.Collections.Generic;
using Sims3.Gameplay;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.UI;using Sims3.UI.Hud;
namespace Elanvr.OpenForBusiness
{
 // The HUD model is shared by Live/Buy/Build, including keyboard wall changes.
 // Its callback only invalidates state. Object updates run on the simulator.
 public static class AwningVisibility
 {
  private static readonly List<CommercialAwning> Tracked=new List<CommercialAwning>();
  private static IHudModel Hud;private static Window Main;private static bool Running,Dirty,Queued;
  private static int Epoch,LastMode=-1;private static DateTime Next;private const uint Model=(uint)HiddenFlags.Model;
  public static void Bind(CommercialAwning obj)
  {if(obj==null||obj.HasBeenDestroyed)return;if(!Tracked.Contains(obj))Tracked.Add(obj);Dirty=true;if(Running&&Hud!=null)try{Apply(obj,Hud.WallMode==WallMode.WallsUp);}catch(Exception ex){Bootstrap.Error("Awning.VisibilityBind",ex);}}
  public static void Start()
  {
   if(Running)return;Epoch++;LastMode=-1;Running=true;Next=DateTime.MinValue;
   foreach(CommercialAwning obj in Sims3.Gameplay.Queries.GetObjects<CommercialAwning>())Bind(obj);
   Main=UIManager.GetMainWindow();if(Main!=null&&!Main.Disposed)Main.Tick+=Tick;Connect();Schedule();
  }
  private static void Connect()
  {
   IHudModel current=Responder.Instance==null?null:Responder.Instance.HudModel;
   if(object.ReferenceEquals(Hud,current))return;
   if(Hud!=null)Hud.WallModeChanged-=Changed;Hud=current;
   if(Hud!=null)Hud.WallModeChanged+=Changed;Dirty=true;
  }
  private static void Changed(){Dirty=true;}
  private static void Tick(WindowBase sender,UIEventArgs e)
  {if(!Running||DateTime.UtcNow<Next)return;Next=DateTime.UtcNow.AddMilliseconds(100);try{Connect();Schedule();}catch(Exception ex){Bootstrap.Error("Awning.VisibilityTick",ex);}}
  private static void Schedule()
  {
   if(!Running||!Dirty||Queued||Hud==null)return;Queued=true;int generation=Bootstrap.Generation,epoch=Epoch;
   BusinessBuildTools.Defer(delegate{
    if(epoch!=Epoch)return;Queued=false;if(!Running||generation!=Bootstrap.Generation||Hud==null)return;Dirty=false;bool visible=Hud.WallMode==WallMode.WallsUp;
    if(LastMode!=(int)Hud.WallMode){LastMode=(int)Hud.WallMode;Bootstrap.Trace("AWNING_WALL_VIEW; mode="+Hud.WallMode+"; models="+Tracked.Count);}
    for(int i=Tracked.Count-1;i>=0;i--){CommercialAwning obj=Tracked[i];if(obj==null||obj.HasBeenDestroyed){Tracked.RemoveAt(i);continue;}
     try{Apply(obj,visible);}catch(Exception ex){Bootstrap.Error("Awning.Visibility",ex);}
    }
   });
  }
  private static void Apply(CommercialAwning obj,bool visible)
  {
   uint before=World.ObjectGetHiddenFlags(obj.ObjectId),after=before;
   if(!visible){if((before&Model)==0){after=before|Model;obj.WallViewHidden=true;}}
   else if(obj.WallViewHidden){after=before&~Model;obj.WallViewHidden=false;}
   if(after!=before)World.ObjectSetHiddenFlags(obj.ObjectId,after);
  }
  public static void Stop()
  {
   Epoch++;Running=false;Dirty=Queued=false;
   if(Main!=null&&!Main.Disposed)Main.Tick-=Tick;Main=null;
   if(Hud!=null)Hud.WallModeChanged-=Changed;Hud=null;
   foreach(CommercialAwning obj in Tracked)if(obj!=null&&!obj.HasBeenDestroyed)try{Apply(obj,true);}catch(Exception ex){Bootstrap.Error("Awning.VisibilityStop",ex);}
   Tracked.Clear();
  }
 }
}
