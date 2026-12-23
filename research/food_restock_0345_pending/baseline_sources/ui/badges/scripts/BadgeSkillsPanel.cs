using System;
using System.Collections.Generic;
using System.Reflection;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;
using Sims3.UI.CAS;
namespace Elanvr.OpenForBusiness
{
    // Attach private layouts to the native Skills panel. Native skill entries,
    // journal handlers, resize/drag controls and model events remain native.
    public static class BadgeSkillsPanel
    {
        private const uint Base=0xd0fb6000;
        private static Window sMain;private static IHudModel sModel;
        private static WindowBase sPanel,sContainer,sTabs,sEmpty;
        private static WindowBase sSkills,sBadges;private static WindowBase sContent;
        private static readonly List<WindowBase> Rows=new List<WindowBase>();
        private static readonly Dictionary<WindowBase,Rect> Moved=new Dictionary<WindowBase,Rect>();
        private static readonly Dictionary<WindowBase,bool> Hidden=new Dictionary<WindowBase,bool>();
        private static bool sBadgeView,sDirty=true;private static ulong sSim;
        private static DateTime sNext;private static string sError="none";
        public static string Status{get{return "BADGE_SKILLS_UI; attached="+(sPanel!=null&&!sPanel.Disposed)+"; view="+(sBadgeView?"badges":"skills")+"; sim="+sSim+"; rows="+Rows.Count+"; error="+sError;}}
        public static void Dirty(){sDirty=true;}
        public static void Start()
        {if(sMain!=null)return;sMain=UIManager.GetMainWindow();sModel=Responder.Instance.HudModel;if(sMain!=null)sMain.Tick+=Tick;if(sModel!=null)sModel.SimChanged+=Changed;}
        private static void Changed(ObjectGuid id){sSim=0;sDirty=true;}
        private static bool Shown(WindowBase w){for(int n=0;w!=null&&n<32;n++,w=w.Parent)if(!w.Visible)return false;return true;}
        private static WindowBase Child(uint id){return sContainer==null||sContainer.Disposed?null:sContainer.GetChildByID(id,true);}
        private static void Tick(WindowBase sender,UIEventArgs e)
        {
            if(!Bootstrap.Ready||DateTime.UtcNow<sNext)return;sNext=DateTime.UtcNow.AddMilliseconds(150);
            try{
                if(sPanel==null||sPanel.Disposed){Detach(false);Attach();}
                if(sPanel==null||!Shown(sPanel))return;
                Position();ISimDescription description=sModel==null?null:sModel.GetSimDescription();ulong id=description==null?0:description.SimDescriptionId;
                if(id!=sSim){sSim=id;sDirty=true;}if(sBadgeView){HideNative();if(sDirty)Populate();}
            }catch(Exception ex){sError=ex.GetType().Name+": "+ex.Message;Bootstrap.Error("BadgeSkillsPanel",ex);Detach(true);sNext=DateTime.UtcNow.AddSeconds(10);}
        }
        private static void Attach()
        {
            if(sMain==null||sMain.Disposed)return;
            sSkills=sMain.GetChildByID(0x2fa51a02,true);if(sSkills==null)return;
            sContainer=sSkills.Parent;WindowBase panel=sContainer;
            while(panel!=null&&panel.GetType().FullName!="Sims3.UI.Hud.SkillsPanel")panel=panel.Parent;
            if(panel==null){sSkills=null;sContainer=null;return;}sPanel=panel;
            sTabs=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.TalentTabs",0),sContainer).GetWindowByExportID(1);
            Button skills=sTabs.GetChildByID(Base+1,true) as Button,badges=sTabs.GetChildByID(Base+2,true) as Button;
            skills.TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Habilidades");badges.TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Insignias de talento");
            skills.Visible=badges.Visible=true;skills.Enabled=badges.Enabled=true;
            skills.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;Select(false);};
            badges.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;Select(true);};
            sBadges=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.TalentScroll",0),sContainer).GetWindowByExportID(1);
            sContent=sBadges.GetChildByID(Base+11,true);sContent.MouseWheel+=Wheel;Bar(sBadges).ScrollToIncrement=true;
            sEmpty=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.TalentEmpty",0),sContainer).GetWindowByExportID(1);sEmpty.IgnoreMouse=true;
            ((Text)sEmpty).Caption=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Este Sim todavía no tiene insignias de talento.");
            MoveRight(sSkills,34);MoveRight(Child(0x2fa51a07),34);
            // The native background belongs to the outer panel, whereas the
            // list and its border belong to the inner Info Panel. Move all
            // three together; keep the unused right-hand panel inside the HUD.
            WindowBase background=sPanel.GetChildByID(0x2fa51a09,true);MoveRight(background,34);
            WindowBase right=background==null?null:background.GetChildByID(0x2fa51a07,false);Inset(right,0,34);
            foreach(uint id in new uint[]{0x2fa51a05,0x2fa51a08,0x2fa51a0a,0x0bfba561})Inset(Child(id),34,0);
            sBadgeView=false;sDirty=true;Select(false);Position();Bootstrap.Trace("BADGE_SKILLS_UI; attached native panel; two left tabs installed");
        }
        // ScrollWindow is internal in the shipped UI.dll. Use its public native
        // members through reflection; no custom replacement for its algorithm.
        private static Scrollbar Bar(WindowBase window)
        {return (Scrollbar)window.GetType().GetProperty("VerticalScrollBar",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(window,null);}
        private static void Update(WindowBase window)
        {window.GetType().GetMethod("Update",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,Type.EmptyTypes,null).Invoke(window,null);}
        private static void MoveRight(WindowBase w,float amount)
        {if(w==null)return;amount=OFBUIScale.Pixels(amount);Rect r=w.Area;Moved[w]=r;w.Area=new Rect(r.TopLeft.x+amount,r.TopLeft.y,r.BottomRight.x+amount,r.BottomRight.y);}
        private static void Inset(WindowBase w,float left,float right)
        {if(w==null)return;left=OFBUIScale.Pixels(left);right=OFBUIScale.Pixels(right);Rect r=w.Area;Moved[w]=r;w.Area=new Rect(r.TopLeft.x+left,r.TopLeft.y,r.BottomRight.x-right,r.BottomRight.y);}
        private static void Position()
        {
            if(sSkills==null||sTabs==null)return;Rect r=sSkills.Area;
            sTabs.Area=new Rect(r.TopLeft.x-OFBUIScale.Pixels(34),r.TopLeft.y+OFBUIScale.Pixels(6),r.TopLeft.x-OFBUIScale.Pixels(2),r.TopLeft.y+OFBUIScale.Pixels(78));
            sBadges.Area=r;WindowBase message=Child(0x2fa51a05);Rect empty=message==null?r:message.Area;
            sEmpty.Area=new Rect(Math.Max(r.TopLeft.x,empty.TopLeft.x),empty.TopLeft.y,empty.BottomRight.x,empty.BottomRight.y);
            sContainer.MoveToFront();if(sBadgeView){sBadges.MoveToFront();sEmpty.MoveToFront();}sTabs.MoveToFront();
        }
        private static void NativeVisible(WindowBase w,bool visible)
        {if(w==null||w.Disposed)return;if(!Hidden.ContainsKey(w))Hidden.Add(w,w.Visible);w.Visible=visible;}
        private static void RestoreHidden()
        {foreach(KeyValuePair<WindowBase,bool> entry in Hidden)if(!entry.Key.Disposed)entry.Key.Visible=entry.Value;Hidden.Clear();}
        private static void RestoreNative()
        {
            RestoreHidden();if(sSkills==null||sSkills.Disposed||sPanel==null||sPanel.Disposed)return;
            // Native PopulateSkills updates the CONTENT and age-specific
            // messages, but never makes its parent ScrollWindow visible.
            sSkills.Visible=true;
            MethodInfo populate=sPanel.GetType().GetMethod("PopulateSkills",BindingFlags.Instance|BindingFlags.NonPublic);
            if(populate==null)throw new MissingMethodException("SkillsPanel","PopulateSkills");populate.Invoke(sPanel,null);
        }
        private static void HideNative()
        {
            NativeVisible(sSkills,false);
            foreach(uint id in new uint[]{0x2fa51a05,0x2fa51a08,0x2fa51a0a,0x0bfba561,0x2fa51a06})NativeVisible(Child(id),false);
            NativeVisible(Child(0x2fa51a07),Rows.Count>0);NativeVisible(sPanel.GetChildByID(0x2fa51a09,true),Rows.Count>0);
            sBadges.Visible=Rows.Count>0;sEmpty.Visible=Rows.Count==0;
        }
        private static void Select(bool badges)
        {
            bool previous=sBadgeView;sBadgeView=badges;sDirty=true;
            if(sTabs==null)return;((Button)sTabs.GetChildByID(Base+1,true)).Selected=!badges;((Button)sTabs.GetChildByID(Base+2,true)).Selected=badges;
            if(badges){HideNative();Populate();}
            else{
                sBadges.Visible=false;sEmpty.Visible=false;
                if(previous)RestoreNative();
            }
        }
        private static void Populate()
        {
            foreach(WindowBase row in Rows)BadgeArt.Destroy(row);Rows.Clear();sDirty=false;
            ISimDescription description=sModel==null?null:sModel.GetSimDescription();sSim=description==null?0:description.SimDescriptionId;
            if(sSim!=0&&!description.IsPet&&!description.ToddlerOrBelow){TalentData t=Registry.Talents(sSim);
                foreach(int n in BadgeRules.DisplayOrder){BadgeKind kind=(BadgeKind)n;int level=t.Badge(kind);if(level==0)continue;
                    WindowBase row=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.TalentRow",0),sContent).GetWindowByExportID(1);Rows.Add(row);float y=(Rows.Count-1)*42;row.Area=OFBUIScale.Design(0,y,216,y+42);
                    BadgeArt.Set(row.GetChildByID(Base+21,true),BadgeArt.Key(kind,level,false,false));
                    ((Text)row.GetChildByID(Base+22,true)).Caption=BadgeRules.Names[n];((Text)row.GetChildByID(Base+23,true)).Caption=BadgeRules.Levels[level];
                    foreach(uint part in new uint[]{21,22,23}){WindowBase child=row.GetChildByID(Base+part,true);child.Visible=true;child.IgnoreMouse=true;}
                    row.TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} · {1}\n{2} / 1000 puntos{3}",BadgeRules.Names[n],BadgeRules.Levels[level],(int)t.Experience[n],(level<3?global::Elanvr.OpenForBusiness.OFBLocalization.Text("\nSiguiente insignia: {0} puntos",((level+1)*333)):global::Elanvr.OpenForBusiness.OFBLocalization.Text("\nMáximo nivel obtenido")));
                    row.MouseWheel+=Wheel;
                }
            }
            sContent.Area=OFBUIScale.Design(0,0,216,Math.Max(1,Rows.Count*42));sContent.Position=new Vector2(0,0);Bar(sBadges).Value=0;Bar(sBadges).TargetValue=0;Bar(sBadges).ArrowDelta=(int)OFBUIScale.Pixels(42);Update(sBadges);
            sBadges.Visible=sBadgeView&&Rows.Count>0;sEmpty.Visible=sBadgeView&&Rows.Count==0;
            if(sBadgeView)HideNative();
        }
        private static void Wheel(WindowBase sender,UIMouseEventArgs e)
        {
            if(!sBadgeView||sBadges==null)return;Scrollbar bar=Bar(sBadges);if(bar==null||!bar.Visible)return;
            int sign=e.MouseWheelDelta<0?1:-1,delta=sign*(int)OFBUIScale.Pixels(42);
            delta=Math.Max(bar.MinValue-bar.Value,Math.Min(bar.UpperBoundValue-bar.VisibleRange-bar.Value,delta));
            sContent.Position=new Vector2(sContent.Position.x,sContent.Position.y-delta);Update(sBadges);e.Handled=true;
        }
        private static void Detach(bool restore)
        {
            RestoreHidden();
            foreach(KeyValuePair<WindowBase,Rect> entry in Moved)if(!entry.Key.Disposed)entry.Key.Area=entry.Value;Moved.Clear();
            foreach(WindowBase row in Rows)BadgeArt.Destroy(row);Rows.Clear();BadgeArt.Destroy(sTabs);BadgeArt.Destroy(sEmpty);BadgeArt.Destroy(sBadges);
            sPanel=sContainer=sTabs=sEmpty=sContent=null;sSkills=sBadges=null;sBadgeView=false;sSim=0;sDirty=true;
        }
        public static void Stop(){if(sMain!=null&&!sMain.Disposed)sMain.Tick-=Tick;if(sModel!=null)sModel.SimChanged-=Changed;Detach(Bootstrap.Ready);sMain=null;sModel=null;sNext=DateTime.MinValue;}
    }
}
