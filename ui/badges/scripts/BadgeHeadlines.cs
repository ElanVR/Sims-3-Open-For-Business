using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
    public static class BadgeArt
    {
        private static readonly string[] Heads={"sales","register","stocking","cosmotology","flowercrafting","toymaking","robot"};
        private static readonly uint[] Groups={0x7f00facb,0x7fad17e1,0x7fbf272f,0x7faa8142,0x7f1ca6f1,0x7f2eba31,0x7f75ee7f};
        public static ResourceKey Key(BadgeKind kind,int level,bool doublePlus,bool headline)
        {
            int n=(int)kind;string name;
            if(!headline&&level>0)name="Elanvr.OpenForBusiness.TS2."+Groups[n].ToString("x8")+"."+level.ToString("x8");
            else{
                string suffix=Heads[n];if(level>0){if(kind==BadgeKind.Restock)suffix="restocking";if(kind==BadgeKind.Robotics)suffix="robotcrafting";name=level==3?"gold":level==2?"silver":"bronze";name+=suffix+"badge";}
                else{if(kind==BadgeKind.Restock&&doublePlus)suffix="stock";name="badge"+suffix+(doublePlus?"doubleplus":"singleplus");}
                name="Elanvr.OpenForBusiness.Badges.Head."+name;
            }
            return new ResourceKey(ResourceUtils.HashString64(name),0x2f7d0004,0);
        }
        public static void Set(WindowBase w,ResourceKey key){Window window=w as Window;if(window==null)return;ImageDrawable d=window.Drawable as ImageDrawable;if(d!=null){window.ShadeColor=new Color(0xffffffff);d.Image=UIManager.LoadUIImage(key);window.Invalidate();}}
        public static void Destroy(WindowBase w){if(w==null||w.Disposed)return;w.Visible=false;if(w.Parent!=null&&!w.Parent.Disposed)w.Parent.RemoveChild(w);w.DestroyAllChildren();if(!w.Disposed)w.Dispose();}
    }
    public static class BadgeHeadlines
    {
        private sealed class Head {public ulong Id;public BadgeKind Kind;public int Level;public bool Double;public DateTime Started;public WindowBase Root;}
        private static Window sMain;private static readonly Dictionary<ulong,Head> Heads=new Dictionary<ulong,Head>();
        private static readonly List<Head> Pending=new List<Head>();
        public static string Status{get{return "BADGE_HEADLINES; attached="+(sMain!=null)+"; active="+Heads.Count+"; queued="+Pending.Count;}}
        public static void Enqueue(ulong id,BadgeKind kind,int level,bool doublePlus)
        {
            foreach(Head h in Pending)if(h.Id==id&&h.Kind==kind){h.Level=Math.Max(level,h.Level);h.Double|=doublePlus;return;}
            if(Pending.Count>=128)Pending.RemoveAt(0);Pending.Add(new Head{Id=id,Kind=kind,Level=level,Double=doublePlus});
        }
        public static void Start(){if(sMain!=null)return;sMain=UIManager.GetMainWindow();if(sMain!=null)sMain.Tick+=Tick;}
        private static void Tick(WindowBase sender,UIEventArgs e)
        {
            if(!Bootstrap.Ready)return;
            try{
                foreach(Head h in Pending){Head old;if(Heads.TryGetValue(h.Id,out old)){BadgeArt.Destroy(old.Root);Heads.Remove(h.Id);}h.Started=DateTime.UtcNow;Heads.Add(h.Id,h);}Pending.Clear();
                bool visible=GameStates.IsLiveState&&!UIManager.IsModal()&&!UIManager.GetSceneWindow().MapViewModeEnabled;
                foreach(ulong id in new List<ulong>(Heads.Keys)){
                    Head h=Heads[id];double seconds=(DateTime.UtcNow-h.Started).TotalSeconds;
                    SimDescription desc=SimDescription.Find(id);Sim sim=desc==null?null:desc.CreatedSim;
                    if(seconds>=4||sim==null||sim.HasBeenDestroyed){BadgeArt.Destroy(h.Root);Heads.Remove(id);continue;}
                    Vector2 point;bool show=visible&&World.IsObjectOnScreen(sim.ObjectId)&&World.GetObjectScreenSpacePos(sim.ObjectId,new Vector3(0,2.5f,0),out point);
                    if(!show){if(h.Root!=null)h.Root.Visible=false;continue;}
                    // Original headline textures already contain their + / ++ symbols.
                    if(h.Root==null){h.Root=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.TalentHeadline",0),UICategory.Gameplay).GetWindowByExportID(1);h.Root.IgnoreMouse=true;WindowBase icon=h.Root.GetChildByID(0xd0fb601f,true);icon.IgnoreMouse=true;BadgeArt.Set(icon,BadgeArt.Key(h.Kind,h.Level,h.Double,true));}
                    World.GetObjectScreenSpacePos(sim.ObjectId,new Vector3(0,2.5f,0),out point);point=sMain.ScreenToWindow(point);float rise=(float)seconds*OFBUIScale.Pixels(4);
                    Vector2 a=new Vector2(point.x-OFBUIScale.Pixels(36),point.y-OFBUIScale.Pixels(72)-rise),b=new Vector2(point.x+OFBUIScale.Pixels(36),point.y-rise);WindowBase parent=h.Root.Parent;
                    if(parent!=null){a=parent.ScreenToWindow(sMain.WindowToScreen(a));b=parent.ScreenToWindow(sMain.WindowToScreen(b));}
                    h.Root.Area=new Rect(a,b);float alpha=(float)Math.Min(1,Math.Min(seconds/.2,(4-seconds)/.7));h.Root.ShadeColor=new Color(((uint)Math.Max(0,alpha*255)<<24)|0xffffff);h.Root.Visible=true;h.Root.MoveToFront();
                }
            }catch(Exception ex){Stop();Bootstrap.Error("BadgeHeadlines",ex);}
        }
        public static void Stop(){if(sMain!=null&&!sMain.Disposed)sMain.Tick-=Tick;foreach(Head h in Heads.Values)BadgeArt.Destroy(h.Root);Heads.Clear();Pending.Clear();sMain=null;}
    }
}
