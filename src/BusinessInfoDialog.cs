using System;
using System.Collections.Generic;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
    // 0.38.33 (user 12/12/2026): «un UI en donde se muestre toda la información importante del negocio que se encuentra
    // activo en ese solar», opened from the Edit Town lot panel (TownBusinessBar). Read-only window in the family of the
    // hiring / pet / salon windows (Elanvr.OpenForBusiness.BusinessInfo, tools/build_town_business_ui_03833.py): header
    // with owner, today's hours, open/closed and level; summary card (rank, loyalty, customers, value, sales, money,
    // prices); staff card (each employee with post and wage). Same figures as the business tracker.
    public sealed class BusinessInfoDialog:ModalDialog
    {
        private const uint Base=0xD0FDE000;private const int Rows=8;private const string Layout="Elanvr.OpenForBusiness.BusinessInfo";
        internal static BusinessInfoDialog Current;
        private static bool Busy;
        private readonly BusinessData mBusiness;private UIImage mPhoto;private int mStaffPage;
        private BusinessInfoDialog(BusinessData business):base(Layout,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
        {
            mBusiness=business;
            try{
                if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar la ventana de información del negocio.");
                OkayID=Base+1;CancelID=Base+1;SelectedID=OkayID;mModalDialogWindow.Area=OFBUIScale.Center(712,536,0);
                Button ok=Child(1)as Button;if(ok!=null)ok.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;EndDialog(OkayID);};
                // 0.38.40: staff pager (scroll left 0x03 / right 0x04).
                Button prev=Child(3)as Button;if(prev!=null)prev.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;StaffPage(-1);};
                Button next=Child(4)as Button;if(next!=null)next.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;StaffPage(1);};
                UiFontGuard.Prepare(mModalDialogWindow);Draw();
            }catch{Dispose();throw;}
        }
        private WindowBase Child(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(Base+id,true);}
        private void Set(uint id,string caption){Text text=Child(id)as Text;if(text!=null){text.Caption=caption??string.Empty;text.IgnoreMouse=true;}}
        private void Visible(uint id,bool value){WindowBase w=Child(id);if(w!=null)w.Visible=value;}
        private void Enable(uint id,bool value){Button b=Child(id)as Button;if(b!=null)b.Enabled=value;}
        private static string L(string text){return global::Elanvr.OpenForBusiness.OFBLocalization.Text(text);}
        private static string L(string text,params object[] args){return global::Elanvr.OpenForBusiness.OFBLocalization.Text(text,args);}
        private static string T(ulong key,params object[] args){return TownBusinessText.Text(key,args);}
        private static string Clock(int minutes){minutes=((minutes%1440)+1440)%1440;return SimClockUtils.GetText(minutes/60,minutes%60);}
        // Today's opening hours (the week schedule used by automatic opening; Open==Close is 24 hours).
        internal static string TodayHours(BusinessData b)
        {
            List<BusinessDayHours> week=BusinessScheduleRules.Week(b);long day=(long)Math.Floor(Math.Max(0,Bootstrap.Now))/1440;BusinessDayHours h=week[(int)(day%7)];
            if(h==null||h.Closed)return BusinessScheduleText.Text(BusinessScheduleText.DayOff);
            if(h.Open==h.Close)return BusinessScheduleText.Text(BusinessScheduleText.AllDay);
            return Clock(h.Open)+" – "+Clock(h.Close);
        }
        // 0.38.36: a community shop on an unnamed lot has no name of its own (ClothingCommunity names it after the lot).
        internal static string DisplayName(BusinessData b)
        {
            if(b==null)return string.Empty;if(!string.IsNullOrEmpty(b.Name))return b.Name;
            Lot lot=Registry.Lot(b);if(lot!=null&&!string.IsNullOrEmpty(lot.Name))return lot.Name;
            return b.PublicCommunity?T(TownBusinessText.CommunityOwner):string.Empty;
        }
        private static string Owner(BusinessData b)
        {
            // 0.38.36: community businesses have no owner.
            if(b.PublicCommunity)return T(TownBusinessText.CommunityOwner);
            SimDescription owner=SimDescription.Find(b.OwnerSimId);if(owner!=null)return owner.FullName;
            Household home=Household.Find(b.OwnerHouseholdId);return home!=null?home.Name:string.Empty;
        }
        internal void Draw()
        {
            BusinessData b=mBusiness;Lot lot=Registry.Lot(b);
            Set(8,L("Información del negocio"));Set(0x0D,lot==null?string.Empty:(string.IsNullOrEmpty(lot.Name)?lot.Address:lot.Name));
            Set(0x50,DisplayName(b));Set(0x51,T(TownBusinessText.Owner,Owner(b)));
            // Community businesses always follow their hours (CommunityHours): no automatic-opening switch.
            Set(0x54,T(TownBusinessText.Today,TodayHours(b))+(b.PublicCommunity?string.Empty:" · "+T(b.AutomaticHours?TownBusinessText.AutoOn:TownBusinessText.AutoOff)));
            Set(0x55,L(b.Open?"Abierto":"Cerrado"));Set(0x56,L("Nivel del negocio: {0}",b.Rank));
            Photo(b.PublicCommunity?null:SimDescription.Find(b.OwnerSimId));
            // Summary: the tracker's figures.
            int stars=b.TotalStars,next=BusinessPresentation.StarsToNextRank(stars);
            int discount=BusinessRules.WholesaleDiscount[Market.WholesaleLevel(b)];bool restaurant=b.Kind==BusinessKind.Restaurant;
            int band=BusinessPresentation.NearestBand(restaurant?b.RestaurantPricePercent:b.PricePercent,restaurant?0:discount);
            Set(0x5A,T(TownBusinessText.Summary));
            Set(0x60,BusinessPresentation.RankName(b.Rank));
            Set(0x61,L("Estrellas de fidelidad: {0}",stars));
            Set(0x62,next==0?L("Tu negocio ha alcanzado el nivel máximo."):L("Necesitas {0} estrellas de fidelidad para alcanzar el próximo nivel.",next));
            Set(0x63,T(TownBusinessText.Customers,b.Customers.Count));
            Set(0x64,L("Valor del negocio: §{0}",BusinessPresentation.BusinessValue(lot!=null&&lot.IsResidentialLot,lot==null?0:lot.Cost,b.Rank)));
            Set(0x65,T(TownBusinessText.Sales,b.Sales));
            Set(0x66,T(TownBusinessText.Income,b.Revenue));
            Set(0x67,T(TownBusinessText.Expenses,b.StockExpenses+b.WageExpenses));
            Set(0x68,L("Beneficio acumulado: §{0}",b.Profit));
            Set(0x69,T(TownBusinessText.Prices,BusinessPresentation.PriceNames[band]));
            WindowBase hint=Child(0x62);if(hint!=null)hint.TooltipText=L("Necesitas {0} estrellas de fidelidad para alcanzar el próximo nivel.",next);
            DrawStaff();
        }
        // 0.38.40 (user 13/12/2026): there is no staff cap any more, so the staff card shows eight employees per page with
        // the hiring window's pager («Páginas»); the pager is hidden while one page is enough.
        internal int StaffPages{get{return BusinessPresentation.PageCount(Market.EmployeeCount(mBusiness),Rows);}}
        internal int CurrentStaffPage{get{return mStaffPage;}}
        internal void StaffPage(int delta){mStaffPage+=delta;DrawStaff();}
        private void DrawStaff()
        {
            BusinessData b=mBusiness;
            List<StaffData> staff=new List<StaffData>();foreach(StaffData e in b.Employees)if(!e.Quit)staff.Add(e);
            int pages=BusinessPresentation.PageCount(staff.Count,Rows);mStaffPage=Math.Max(0,Math.Min(mStaffPage,pages-1));
            Set(0x5B,T(TownBusinessText.Staff,staff.Count));
            // The native ItemGrid arrow has no disabled image (bench 20261213_225913: a disabled arrow looks active), so
            // the arrow that cannot be used is hidden instead.
            bool paged=pages>1,back=paged&&mStaffPage>0,forward=paged&&mStaffPage<pages-1;
            Visible(3,back);Visible(4,forward);Visible(0x0E,paged);Enable(3,back);Enable(4,forward);Set(0x0E,(mStaffPage+1)+" / "+pages);
            for(int i=0;i<Rows;i++){
                int k=mStaffPage*Rows+i;bool have=k<staff.Count;Visible(0x70+(uint)i,have);Visible(0x78+(uint)i,have);if(!have)continue;
                StaffData e=staff[k];SimDescription d=SimDescription.Find(e.SimId);
                Set(0x70+(uint)i,d==null?L("Sim no disponible"):d.FullName);Set(0x78+(uint)i,BusinessUI.StaffPost(b,e)+" · "+T(TownBusinessText.Wage,e.HourlyWage));
            }
            Visible(0x0B,staff.Count==0);Set(0x0B,T(TownBusinessText.NoStaff));
        }
        private void Photo(SimDescription sim)
        {
            Window window=Child(0x52)as Window;ImageDrawable drawable=window==null?null:window.Drawable as ImageDrawable;if(drawable==null)return;
            if(mPhoto!=null){drawable.Image=null;mPhoto.Dispose();mPhoto=null;}
            UIImage image=sim==null?null:UIUtils.GetUIImageFromThumbnailKey(sim.GetThumbnailKey(ThumbnailSize.Large,0));
            if(image!=null){drawable.Image=image;mPhoto=image;}window.IgnoreMouse=true;window.Invalidate();
        }
        public override void OnTriggerOk(){EndDialog(OkayID);}public override void OnTriggerCancel(){EndDialog(OkayID);}
        public override void Dispose(){Window w=Child(0x52)as Window;if(w!=null&&w.Drawable is ImageDrawable)((ImageDrawable)w.Drawable).Image=null;if(mPhoto!=null){mPhoto.Dispose();mPhoto=null;}base.Dispose();}
        public static bool Show(BusinessData business)
        {
            if(Busy||!ModalDialog.EnableModalDialogs||!Bootstrap.Ready||business==null||!Registry.Data.Businesses.Contains(business))return false;
            Busy=true;
            try{
                using(BusinessInfoDialog dialog=new BusinessInfoDialog(business)){Current=dialog;Bootstrap.Trace("BUSINESS_INFO_OPEN; business="+business.LotId+"; name="+business.Name);dialog.StartModal();}
                return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BusinessInfoDialog",ex);return false;}
            finally{Current=null;Busy=false;}
        }
        // Test bench.
        internal string Describe()
        {
            string s="";uint[] ids={8,0x0D,0x50,0x51,0x54,0x55,0x56,0x5A,0x60,0x61,0x62,0x63,0x64,0x65,0x66,0x67,0x68,0x69,0x5B,0x70,0x78,0x0B};
            foreach(uint id in ids){Text t=Child(id)as Text;s+="0x"+id.ToString("x")+"="+(t==null?"<none>":(t.Visible?t.Caption:"<hidden>"))+"; ";}
            return s;
        }
        internal void Close(){EndDialog(OkayID);}
    }
}
