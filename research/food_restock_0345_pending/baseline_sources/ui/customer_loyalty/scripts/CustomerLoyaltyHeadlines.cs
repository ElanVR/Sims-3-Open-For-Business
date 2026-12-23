using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
    // Presentation only: observe committed loyalty; never route Sims or edit
    // visits, balances, queues, purchase interest or persisted customer data.
    public static class CustomerLoyaltyHeadlines
    {
        private sealed class Head
        {public ulong Id;public int Kind,Generation;public DateTime Queued,Started;public WindowBase Root;}
        private static Window sMain;
        private static readonly List<Head> Pending=new List<Head>();
        private static readonly Dictionary<ulong,Head> Active=new Dictionary<ulong,Head>();
        private static int sShown,sPositive,sNegative;
        public static string Status{get{return "LOYALTY_HEADLINES; attached="+(sMain!=null)+"; active="+Active.Count+"; queued="+Pending.Count+"; shown="+sShown+"; gain="+sPositive+"; loss="+sNegative;}}
        public static void Start()
        {
            if(sMain!=null)return;
            Window main=UIManager.GetMainWindow();if(main==null)return;
            CustomerData.LoyaltyChanged+=Changed;sMain=main;sMain.Tick+=Tick;
            sShown=sPositive=sNegative=0;
        }
        private static void Changed(ulong id,int before,int after)
        {
            try{
                if(!Bootstrap.Ready||sMain==null||id==0)return;
                int kind=CustomerLoyaltyFeedback.Kind(before,after);if(kind==0)return;
                // Preserve opposite signs. Merge only consecutive equal signs
                // still awaiting display, so rapid penalties cannot flood UI.
                for(int n=Pending.Count-1;n>=0;n--)if(Pending[n].Id==id){
                    Head tail=Pending[n];if(Math.Sign(tail.Kind)==Math.Sign(kind)){if(Math.Abs(kind)>Math.Abs(tail.Kind))tail.Kind=kind;return;}break;
                }
                if(Pending.Count>=128)Pending.RemoveAt(0);
                Pending.Add(new Head{Id=id,Kind=kind,Generation=Bootstrap.Generation,Queued=DateTime.UtcNow});
            }catch(Exception ex){Bootstrap.Error("LoyaltyHeadlines.Change",ex);}
        }
        private static void Tick(WindowBase sender,UIEventArgs e)
        {
            if(!Bootstrap.Ready)return;
            try{
                DateTime now=DateTime.UtcNow;
                foreach(ulong id in new List<ulong>(Active.Keys)){
                    Head h=Active[id];SimDescription desc=SimDescription.Find(id);Sim sim=desc==null?null:desc.CreatedSim;
                    double age=(now-h.Started).TotalSeconds;
                    if(h.Generation!=Bootstrap.Generation||age>=4||sim==null||sim.HasBeenDestroyed){Release(h);Active.Remove(id);}
                }
                for(int n=0;n<Pending.Count;){
                    Head h=Pending[n];
                    if(h.Generation!=Bootstrap.Generation||(now-h.Queued).TotalSeconds>=8){Pending.RemoveAt(n);continue;}
                    if(Active.ContainsKey(h.Id)||Active.Count>=64){n++;continue;}
                    Pending.RemoveAt(n);h.Started=now;Active.Add(h.Id,h);
                }
                bool visible=GameStates.IsLiveState&&!UIManager.IsModal()&&!UIManager.GetSceneWindow().MapViewModeEnabled;
                foreach(Head h in Active.Values){
                    SimDescription desc=SimDescription.Find(h.Id);Sim sim=desc==null?null:desc.CreatedSim;
                    Vector2 point=new Vector2();bool show=visible&&sim!=null&&!sim.HasBeenDestroyed&&World.IsObjectOnScreen(sim.ObjectId)&&World.GetObjectScreenSpacePos(sim.ObjectId,new Vector3(0,2.5f,0),out point);
                    if(!show){if(h.Root!=null)h.Root.Visible=false;continue;}
                    if(h.Root==null){
                        h.Root=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.LoyaltyHeadline",0),UICategory.Gameplay).GetWindowByExportID(1);
                        h.Root.IgnoreMouse=true;WindowBase icon=h.Root.GetChildByID(0xd0fb611f,true);icon.IgnoreMouse=true;
                        BadgeArt.Set(icon,new ResourceKey(ResourceUtils.HashString64("Elanvr.OpenForBusiness.Loyalty.Head."+CustomerLoyaltyFeedback.Art(h.Kind)),0x2f7d0004,0));
                        sShown++;if(h.Kind>0)sPositive++;else sNegative++;
                    }
                    double seconds=(now-h.Started).TotalSeconds;point=sMain.ScreenToWindow(point);
                    float rise=(float)seconds*OFBUIScale.Pixels(4);
                    // Left of the existing badge headline and purchase glyph.
                    Vector2 a=new Vector2(point.x-OFBUIScale.Pixels(112),point.y-OFBUIScale.Pixels(72)-rise),b=new Vector2(point.x-OFBUIScale.Pixels(40),point.y-rise);WindowBase parent=h.Root.Parent;
                    if(parent!=null){a=parent.ScreenToWindow(sMain.WindowToScreen(a));b=parent.ScreenToWindow(sMain.WindowToScreen(b));}
                    h.Root.Area=new Rect(a,b);float alpha=(float)Math.Min(1,Math.Min(seconds/.2,(4-seconds)/.7));
                    h.Root.ShadeColor=new Color(((uint)Math.Max(0,alpha*255)<<24)|0xffffff);h.Root.Visible=true;h.Root.MoveToFront();
                }
            }catch(Exception ex){Stop();Bootstrap.Error("LoyaltyHeadlines.Tick",ex);}
        }
        private static void Release(Head h){BadgeArt.Destroy(h.Root);h.Root=null;}
        public static void Stop()
        {
            CustomerData.LoyaltyChanged-=Changed;
            if(sMain!=null&&!sMain.Disposed)sMain.Tick-=Tick;
            foreach(Head h in Active.Values)Release(h);
            Active.Clear();Pending.Clear();sMain=null;
        }
    }
}
