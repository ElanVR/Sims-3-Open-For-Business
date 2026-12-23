using System;
using System.Reflection;
using Sims3.Gameplay;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.GameEntry;
namespace Elanvr.OpenForBusiness
{
    // 0.38.33 (user 12/12/2026): in Edit Town, when the selected lot has an active business, the native lot panel
    // (EditTownInfoPanel) gets one more strip, with the background of the Evict / Merge / Split group, holding two round
    // glass buttons: the schedule of that business and its information window (Elanvr.OpenForBusiness.TownBar,
    // tools/build_town_business_ui_03833.py). The native panel, its buttons and its layout code stay untouched: the strip
    // is added under the native button row and the panel is lengthened by its height; any native re-layout (another lot,
    // another section shown) is detected through the panel area and the strip is placed again.
    public static class TownBusinessBar
    {
        private const uint Base=0xD0FDD000;private const string Layout="Elanvr.OpenForBusiness.TownBar";
        private const float Gap=2f,Margin=27f;
        private static Window sMain;private static DateTime sNext;private static string sError="none";
        private static FieldInfo fInstance,fMain,fInfo,fSource,fLotPanel,fButtonPanel,fAdjust;
        private static WindowBase sBar,sHost,sLotPanel,sButtonPanel;
        private static BusinessData sBusiness;private static ulong sLot;
        private static bool sGrown;private static Rect sNative,sApplied;private static Vector2 sLotPos,sButtonPos,sButtonMoved;
        // Test bench / diagnostics.
        internal static BusinessData Business{get{return sBar!=null&&!sBar.Disposed&&sBar.Visible?sBusiness:null;}}
        internal static WindowBase Bar{get{return sBar;}}
        internal static string Status{get{return "TOWN_BAR; shown="+(Business!=null)+"; lot="+sLot+"; grown="+sGrown+"; native="+sNative+"; applied="+sApplied+"; bar="+(sBar==null||sBar.Disposed?"none":sBar.Area.ToString())+"; error="+sError;}}
        public static void Start()
        {
            if(sMain!=null&&!sMain.Disposed)return;sMain=UIManager.GetMainWindow();if(sMain!=null)sMain.Tick+=Tick;
            Type t=typeof(EditTownInfoPanel);const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
            fInstance=t.GetField("sInstance",BindingFlags.Static|BindingFlags.NonPublic);fMain=t.GetField("mMainPanel",F);fInfo=t.GetField("mInfo",F);fSource=t.GetField("mSource",F);
            fLotPanel=t.GetField("mLotPanel",F);fButtonPanel=t.GetField("mButtonPanel",F);fAdjust=t.GetField("mAdjustYPos",F);
            if(fInstance==null||fMain==null||fInfo==null||fLotPanel==null||fButtonPanel==null){sError="EditTownInfoPanel fields not found";Bootstrap.Trace(Status);}
        }
        private static bool Shown(WindowBase w){for(int n=0;w!=null&&n<32;n++,w=w.Parent)if(w.Disposed||!w.Visible)return false;return true;}
        private static void Tick(WindowBase sender,UIEventArgs e)
        {
            if(!Bootstrap.Ready||DateTime.UtcNow<sNext)return;sNext=DateTime.UtcNow.AddMilliseconds(100);
            try{
                EditTownInfoPanel panel=fInstance==null?null:fInstance.GetValue(null)as EditTownInfoPanel;
                Window main=panel==null||panel.Disposed?null:fMain.GetValue(panel)as Window;
                BusinessData business=null;ulong lot=0;
                if(main!=null&&Shown(main)&&GameStates.IsEditTownState){
                    UIBinInfo info=fInfo.GetValue(panel)as UIBinInfo;InfoSource source=fSource==null?InfoSource.World:(InfoSource)fSource.GetValue(panel);
                    if(info!=null&&(source==InfoSource.World||source==InfoSource.InWorldInfo)){lot=info.LotId;business=Find(lot);}
                }
                if(business==null){Hide(true);return;}
                Show(panel,main,business,lot);
            }catch(Exception ex){sError=ex.GetType().Name+": "+ex.Message;Bootstrap.Error("TownBusinessBar",ex);Hide(false);sNext=DateTime.UtcNow.AddSeconds(10);}
        }
        // The business registered on this lot of the current world (the same lookup as every lot menu).
        internal static BusinessData Find(ulong lotId)
        {
            if(lotId==0)return null;Lot lot=LotManager.GetLot(lotId);if(lot==null)return null;
            // 0.38.36: a business whose household was evicted or deleted is gone at once (the registry entry goes at the
            // next live tick, BusinessSuccession.End).
            BusinessData b=Registry.At(lot);return b!=null&&Registry.Data.Businesses.Contains(b)&&Market.OwnsBusinessProperty(b)?b:null;
        }
        private static void Show(EditTownInfoPanel panel,Window main,BusinessData business,ulong lot)
        {
            if(sBar==null||sBar.Disposed||sHost!=main){
                Hide(false);
                Sims3.UI.Layout layout=UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey(Layout,0),main);
                sBar=layout==null?null:layout.GetWindowByExportID(1);if(sBar==null){sError="layout not loaded";return;}
                sHost=main;sGrown=false;
                Hook(1,delegate(BusinessData b){BusinessScheduleDialog.ShowTown(b);});
                Hook(2,delegate(BusinessData b){BusinessInfoDialog.Show(b);});
                Tip(1,BusinessScheduleText.Text(BusinessScheduleText.MenuName));Tip(2,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Información del negocio"));
                UiFontGuard.Prepare(sBar);
            }
            sBusiness=business;
            if(lot!=sLot){sLot=lot;Bootstrap.Trace("TOWN_BAR_LOT; lot="+lot+"; business="+business.Name);}
            Rect area=main.Area;
            if(!sGrown||!Same(area,sApplied)||!Near(sButtonPanel.Position,sButtonMoved)){
                // Native layout (first time, another lot or another section): remember it, then place the strip under
                // the native row and lengthen the panel by what the strip needs.
                sLotPanel=fLotPanel.GetValue(panel)as WindowBase;sButtonPanel=fButtonPanel.GetValue(panel)as WindowBase;if(sLotPanel==null||sButtonPanel==null)return;
                sNative=area;sLotPos=sLotPanel.Position;sButtonPos=sButtonPanel.Position;
                // The lot and button panels are anchored to the panel bottom (negative positions): the panel grows by
                // the strip height (upwards when the native code keeps its bottom fixed), the two panels move up by
                // the same amount and the strip takes the freed place under the native button row.
                Rect row=Row(sButtonPanel);float need=sBar.Area.Height+Gap;bool bottom=sButtonPos.y<0;
                bool adjust=fAdjust!=null&&(bool)fAdjust.GetValue(panel);
                Rect grown=area;if(adjust)grown.TopLeft=new Vector2(area.TopLeft.x,area.TopLeft.y-need);else grown.BottomRight=new Vector2(area.BottomRight.x,area.BottomRight.y+need);
                main.Area=grown;
                if(bottom){sLotPanel.Position=new Vector2(sLotPos.x,sLotPos.y-need);sButtonPanel.Position=new Vector2(sButtonPos.x,sButtonPos.y-need);}
                float top=(bottom?area.Height:0f)+sButtonPos.y+row.BottomRight.y+Gap;
                sButtonMoved=sButtonPanel.Position;sBar.Position=new Vector2(sButtonPos.x+row.TopLeft.x,top);sBar.Visible=true;sApplied=main.Area;sGrown=true;
                Bootstrap.Trace("TOWN_BAR_LAYOUT; lot="+lot+"; native="+sNative+"; applied="+sApplied+"; adjust="+adjust+"; lotPanel="+sLotPanel.Area+"; buttons="+sButtonPanel.Area+"; row="+row+"; bar="+sBar.Area);
            }
            else if(!sBar.Visible)sBar.Visible=true;
        }
        // The visible native button row: union of the visible group strips of the button panel (Evict / Save / Edit ...).
        private static Rect Row(WindowBase buttons)
        {
            float x0=float.MaxValue,y0=float.MaxValue,x1=float.MinValue,y1=float.MinValue;
            for(uint i=0;i<64;i++){WindowBase c=buttons.GetChildByIndex(i);if(c==null)break;if(c.Disposed||!c.Visible)continue;if(c is Button&&((Button)c).ID==0x36fc970b||c.ID==0x36fc9701)continue;Rect r=c.Area;if(r.Height>60)continue;
                x0=Math.Min(x0,r.TopLeft.x);y0=Math.Min(y0,r.TopLeft.y);x1=Math.Max(x1,r.BottomRight.x);y1=Math.Max(y1,r.BottomRight.y);}
            if(x0==float.MaxValue)return new Rect(7,-2,182,49);
            return new Rect(x0,y0,x1,y1);
        }
        private static bool Near(Vector2 a,Vector2 b){return Math.Abs(a.x-b.x)<.5f&&Math.Abs(a.y-b.y)<.5f;}
        private static bool Same(Rect a,Rect b){return Math.Abs(a.TopLeft.x-b.TopLeft.x)<.5f&&Math.Abs(a.TopLeft.y-b.TopLeft.y)<.5f&&Math.Abs(a.BottomRight.x-b.BottomRight.x)<.5f&&Math.Abs(a.BottomRight.y-b.BottomRight.y)<.5f;}
        // Hide the strip; give the panel its native size back unless the native code already laid it out again.
        private static void Hide(bool keep)
        {
            if(sBar!=null&&!sBar.Disposed&&sBar.Visible)sBar.Visible=false;
            if(sGrown&&sHost!=null&&!sHost.Disposed&&Same(sHost.Area,sApplied)){sHost.Area=sNative;if(sLotPanel!=null&&!sLotPanel.Disposed)sLotPanel.Position=sLotPos;if(sButtonPanel!=null&&!sButtonPanel.Disposed)sButtonPanel.Position=sButtonPos;}
            sGrown=false;sBusiness=null;sLot=0;
            if(!keep&&sBar!=null&&!sBar.Disposed&&sBar.Parent!=null){try{sBar.Parent.DestroyChild(sBar);}catch(Exception){}sBar=null;sHost=null;}
        }
        private delegate void Open(BusinessData business);
        // As the native Edit Town buttons do (EditTownInfoPanel.OnSwitchToClick): a modal window cannot block inside a UI
        // click, so the window opens from a one-shot simulator task.
        private static void Hook(uint id,Open open)
        {
            Button button=sBar.GetChildByID(Base+id,true)as Button;if(button==null)return;
            button.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){
                e.Handled=true;BusinessData business=sBusiness;if(business==null||!Registry.Data.Businesses.Contains(business))return;
                if(Responder.Instance!=null&&Responder.Instance.OptionsModel!=null&&Responder.Instance.OptionsModel.SaveGameInProgress)return;
                Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(new Sims3.UI.Function(delegate{
                    try{if(Registry.Data.Businesses.Contains(business)&&GameStates.IsEditTownState)open(business);}
                    catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("TownBusinessBar click",ex);}
                })));
            };
        }
        private static void Tip(uint id,string text){WindowBase w=sBar.GetChildByID(Base+id,true);if(w!=null)w.TooltipText=text??string.Empty;}
    }
}
