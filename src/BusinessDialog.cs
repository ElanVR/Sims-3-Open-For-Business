using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Skills;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    public sealed class BusinessDialog:ModalDialog
    {
        private const uint Base=0xD0FB1500;
        private static bool sBusy;
        public static readonly SkillNames[] Skills=Market.StaffSkills;
        public static string[] SkillLabels { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cocina"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Carisma"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Destreza manual"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Atletismo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Lógica"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pintura"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Guitarra")}; } }
        public static string[] Badges { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ventas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Caja"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reposición"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cosmetología"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Flores"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Juguetes"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Robótica")}; } }
        public static uint BadgeColor(int level){return level==0?0xff9aafc7:level==1?0xffd6a571:level==2?0xffdde4eb:0xffffd26c;}
        private readonly List<SimDescription> mCandidates=new List<SimDescription>();
        private readonly List<ulong> mPending=new List<ulong>();
        private readonly Dictionary<uint,UIImage> mPhotos=new Dictionary<uint,UIImage>();
        private readonly Sim mActor;private readonly BusinessData mBusiness;private readonly bool mHire;private readonly bool mRestaurantPrices;
        private bool mAccepted;private int mPage,mSelected,mBand,mBadgePage;
        private BusinessDialog(Sim actor,BusinessData business,bool hire,bool all,bool restaurant,IList<SimDescription> candidates):base(hire?"Elanvr.OpenForBusiness.Hire":"Elanvr.OpenForBusiness.Price",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
        {
            mActor=actor;mBusiness=business;mHire=hire;mRestaurantPrices=restaurant;
            if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar la ventana del negocio.");
            Ts2Skin.PrepareLayout(mModalDialogWindow,hire?"Elanvr.OpenForBusiness.Hire":"Elanvr.OpenForBusiness.Price");
            OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
            mModalDialogWindow.Area=OFBUIScale.Center(hire?595:373,hire?479:282,4);
            Hook(1,delegate{Accept();});Hook(2,delegate{OnTriggerCancel();});
            if(hire){if(candidates!=null)foreach(SimDescription d in candidates)if(EmployeeRecruitment.Eligible(business,d)&&mCandidates.Count<RecruitmentRules.CandidateLimit)mCandidates.Add(d);
                Hook(3,delegate{mPage=Math.Max(0,mPage-1);mSelected=mPage*5;DrawHire();});Hook(4,delegate{mPage=Math.Min(BusinessPresentation.PageCount(mCandidates.Count,5)-1,mPage+1);mSelected=mPage*5;DrawHire();});
                Sims3.Gameplay.Function select=delegate{if(mSelected<mCandidates.Count){ulong id=mCandidates[mSelected].SimDescriptionId;if(mPending.Contains(id))mPending.Remove(id);else if(BusinessPresentation.CanHire(Market.EmployeeCount(mBusiness),mPending.Count))mPending.Add(id);DrawHire();}};Hook(5,select);Hook(6,select);Hook(7,delegate{mBadgePage=Math.Max(0,mBadgePage-1);DrawHire();});Hook(0x0C,delegate{mBadgePage++;DrawHire();});
                for(int n=0;n<5;n++){int row=n;Hook((uint)(0x10+n),delegate{int selected=mPage*5+row;if(selected<mCandidates.Count){mSelected=selected;mBadgePage=0;DrawHire();}});}DrawHire();
            }else{
                mBand=BusinessPresentation.NearestBand(mRestaurantPrices?business.RestaurantPricePercent:business.PricePercent,mRestaurantPrices?0:BusinessRules.WholesaleDiscount[Market.WholesaleLevel(business)]);
                Set(0x08,mRestaurantPrices?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Precios de la carta"):all?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ajustar el precio a todo"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Precio de nuevos productos"));
                for(int n=0;n<7;n++){int band=n;Hook((uint)(0x10+n),delegate{mBand=band;DrawPrice();});}DrawPrice();
            }
        }
        private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}
        private Button Button(uint id){return Child(id)as Button;}
        private void Set(uint id,string caption){Text text=Child(id)as Text;if(text!=null){text.Caption=caption;text.IgnoreMouse=true;}}
        private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Button(id);if(b==null)return;uint image=id==1?0xac76e005u:id==2?0xac76e000u:id==3?0xac76d990u:id==4?0xac76d995u:id==5?0xabba7400u:id==6?0xabba7401u:id==7?0xac76d990u:id==0x0C?0xac76d995u:!mHire&&id>=0x10&&id<=0x16?new uint[]{0xabba2505,0xabba2510,0xabba2515,0xabba2520,0xabba2525,0xabba2530,0xabba2535}[id-0x10]:0;if(image!=0)Ts2Skin.BindMask(b,image);b.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;action();};}
        private void Accept(){mAccepted=BusinessUI.Valid(mActor,mBusiness);EndDialog(OkayID);}
        public override void OnTriggerOk(){Accept();}
        public override void OnTriggerCancel(){mAccepted=false;EndDialog(CancelID);}
        private void DrawHire()
        {
            int pages=BusinessPresentation.PageCount(mCandidates.Count,5);Button(3).Enabled=mPage>0;Button(4).Enabled=mPage<pages-1;
            Set(0x09,TownBusinessText.Text(TownBusinessText.Staff,Market.EmployeeCount(mBusiness)+mPending.Count)); // 0.38.40: no cap; staff after this hireSet(0x0A,(mPage+1)+" / "+pages);
            for(uint n=0;n<5;n++){int index=mPage*5+(int)n;bool visible=index<mCandidates.Count;foreach(uint slot in new uint[]{0x10+n,0x30+n,0xB0+n})Child(slot).Visible=visible;if(!visible)continue;SimDescription d=mCandidates[index];Button(0x10+n).Selected=index==mSelected;Set(0x30+n,d.FullName);Text label=Child(0x30+n)as Text;if(label!=null)label.TextColor=new Color(index==mSelected?0xff00ff00:0xff050671);WindowBase check=Child(0xB0+n);check.Visible=mPending.Contains(d.SimDescriptionId);check.IgnoreMouse=true;}
            if(mCandidates.Count==0){Set(0x50,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay candidatos disponibles"));Set(0x51,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vuelve a consultar para buscar candidatos."));Set(0x54,"");DrawSkills(null);for(uint n=0;n<21;n++)Child(0x180+n).Visible=false;Child(0x0B).Visible=true;Set(0x0B,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay candidatos disponibles."));Button(7).Enabled=false;Button(0x0C).Enabled=false;Button(5).Enabled=false;Button(6).Visible=false;Button(1).Enabled=false;return;}
            SimDescription selected=mCandidates[mSelected];Photo(0x52,selected);Set(0x50,selected.FullName);Set(0x51,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Salario solicitado: §{0}/h",Market.FairWage(selected)));Set(0x54,selected.Occupation==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin empleo"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleo actual: {0}",selected.Occupation.CareerName));Text occupation=Child(0x54)as Text;if(occupation!=null){occupation.WordWrap=Text.TextWrapModes.kTWNone;occupation.TooltipText=selected.Occupation==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin empleo"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleo actual: {0}. Renuncia al confirmar la contratación.",selected.Occupation.CareerName);}
            DrawSkills(selected);TalentData talents=Registry.Talents(selected.SimDescriptionId);
            List<int> badges=new List<int>();for(int n=0;n<7;n++)if(talents.Badge((BadgeKind)n)>0)badges.Add(n);mBadgePage=Math.Min(mBadgePage,BusinessPresentation.PageCount(badges.Count,4)-1);
            for(uint n=0;n<7;n++)for(uint grade=0;grade<3;grade++)Child(0x180+n*3+grade).Visible=false;
            for(int slot=0;slot<4&&mBadgePage*4+slot<badges.Count;slot++){int n=badges[mBadgePage*4+slot],level=talents.Badge((BadgeKind)n);WindowBase icon=Child((uint)(0x180+n*3+level-1));icon.Visible=true;icon.IgnoreMouse=true;float x=276+slot*65;icon.Area=OFBUIScale.Design(x,179,x+60,239);icon.TooltipText=Badges[n]+" · "+(level==1?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bronce"):level==2?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Plata"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Oro"));}
            Child(0x0B).Visible=badges.Count==0;Set(0x0B,global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} no tiene insignias de talento.",selected.FullName));Button(7).Enabled=mBadgePage>0;Button(0x0C).Enabled=(mBadgePage+1)*4<badges.Count;
            bool chosen=mPending.Contains(selected.SimDescriptionId);Button(5).Visible=!chosen;Button(6).Visible=chosen;Button(5).TooltipText=selected.Occupation==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Contratar Sim"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Contratar Sim (dejará su empleo o profesión actual)");Button(6).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar de las nuevas contrataciones");Button(5).Enabled=BusinessPresentation.CanHire(Market.EmployeeCount(mBusiness),mPending.Count);
            Button(1).Caption="";Button(1).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Confirmar {0} contrataciones",mPending.Count);Button(1).Enabled=mPending.Count>0;
        }
        private void DrawSkills(SimDescription d){for(uint n=0;n<7;n++){int level=Market.DescriptionSkill(d,Skills[n]);Set(0x60+n,SkillLabels[n]);Text label=Child(0x60+n)as Text;if(label!=null){label.WordWrap=Text.TextWrapModes.kTWNone;label.TooltipText=SkillLabels[n];}Child(0x70+n).IgnoreMouse=true;for(uint cell=0;cell<10;cell++){WindowBase pill=Child(0x100+n*10+cell);pill.Visible=cell<level;pill.IgnoreMouse=true;}}}
        private void DrawPrice()
        {
            int percent=mRestaurantPrices?BusinessPresentation.PriceBands[mBand]:BusinessPresentation.BandPercent(mBand,BusinessRules.WholesaleDiscount[Market.WholesaleLevel(mBusiness)]);int cost=100-BusinessRules.WholesaleDiscount[Market.WholesaleLevel(mBusiness)];
            for(uint n=0;n<7;n++){Button(n+0x10).Selected=n<=mBand;Button(n+0x10).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} · {1}% del precio de proveedor",BusinessPresentation.PriceNames[n],BusinessPresentation.PriceBands[n]);WindowBase mood=Child(0x60+n);mood.Visible=n==mBand;mood.IgnoreMouse=true;}
            Set(0x50,BusinessPresentation.PriceNames[mBand]);Child(0x50).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ejemplo catálogo §100 · Proveedor §{0} · Venta §{1} · Margen bruto §{2}",cost,percent,(percent-cost));
        }
        private void Photo(uint id,SimDescription sim){Window window=Child(id)as Window;ImageDrawable drawable=window==null?null:window.Drawable as ImageDrawable;if(drawable==null)return;UIImage old;if(mPhotos.TryGetValue(id,out old)){drawable.Image=null;old.Dispose();mPhotos.Remove(id);}UIImage image=UIUtils.GetUIImageFromThumbnailKey(sim.GetThumbnailKey(ThumbnailSize.Large,0));if(image!=null){drawable.Image=image;mPhotos[id]=image;}window.IgnoreMouse=true;window.Invalidate();}
        public override void Dispose(){foreach(uint id in mPhotos.Keys){Window w=Child(id)as Window;if(w!=null&&w.Drawable is ImageDrawable)((ImageDrawable)w.Drawable).Image=null;}foreach(UIImage image in mPhotos.Values)image.Dispose();mPhotos.Clear();base.Dispose();}
        public static bool OfferJob(Sim actor,BusinessData business,SimDescription candidate)
        {
            if(sBusy||!ModalDialog.EnableModalDialogs||!BusinessUI.Valid(actor,business)||!BusinessPresentation.CanHire(Market.EmployeeCount(business),0)||!EmployeeRecruitment.Eligible(business,candidate))return false;
            SaleTool.Stop();EmployeeRecruitment.PrepareBadges(candidate);sBusy=true;
            try{
                List<ulong> chosen=HireDialog.Run(actor,business,new List<SimDescription>{candidate},candidate);if(chosen!=null)return chosen.Contains(candidate.SimDescriptionId);
                using(BusinessDialog dialog=new BusinessDialog(actor,business,true,false,false,new List<SimDescription>{candidate})){dialog.mPending.Add(candidate.SimDescriptionId);dialog.DrawHire();dialog.StartModal();return dialog.mAccepted&&dialog.mPending.Contains(candidate.SimDescriptionId);}}
            finally{sBusy=false;}
        }
        public static List<ulong> Hire(Sim actor,BusinessData b){List<ulong> result=new List<ulong>();if(sBusy||!ModalDialog.EnableModalDialogs||!BusinessUI.Valid(actor,b))return result;SaleTool.Stop();List<SimDescription> candidates=EmployeeRecruitment.Candidates(b);sBusy=true;try{List<ulong> chosen=HireDialog.Run(actor,b,candidates,null);if(chosen!=null)result.AddRange(chosen);else using(BusinessDialog dialog=new BusinessDialog(actor,b,true,false,false,candidates)){dialog.StartModal();if(dialog.mAccepted)result.AddRange(dialog.mPending);}}finally{sBusy=false;}
            // TS2 STR# 0xD8[43]/[44]: confirm before giving a new job to Sims who already have one.
            List<SimDescription> working=new List<SimDescription>();foreach(ulong id in result){SimDescription d=SimDescription.Find(id);if(d!=null&&d.Occupation!=null)working.Add(d);}
            if(working.Count>0&&!TwoButtonDialog.Show(working.Count==1?global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} ya tiene un trabajo. ¿Seguro que quieres darle uno nuevo a este Sim?",working[0].FullName):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Algunos de los Sims que quieres contratar ya tienen trabajo. ¿Seguro que quieres darles uno nuevo?"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Aceptar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar")))result.Clear();
            return result;}
        public static int? Price(Sim actor,BusinessData b,bool all){return Price(actor,b,all,false);}
        public static int? Price(Sim actor,BusinessData b,bool all,bool restaurant){if(sBusy||!ModalDialog.EnableModalDialogs||!BusinessUI.Valid(actor,b))return null;SaleTool.Stop();sBusy=true;try{using(BusinessDialog dialog=new BusinessDialog(actor,b,false,all,restaurant,null)){dialog.StartModal();return dialog.mAccepted?(int?)dialog.mBand:null;}}finally{sBusy=false;}}
        public static void Perks(Sim actor,BusinessData b){if(sBusy||!ModalDialog.EnableModalDialogs||!BusinessUI.Valid(actor,b))return;SaleTool.Stop();sBusy=true;try{using(BusinessPerksDialog dialog=new BusinessPerksDialog(actor,b)){dialog.Run();if(dialog.Accepted&&BusinessUI.Valid(actor,b))BusinessUI.ApplyPerks(actor,b,dialog.Pending);}}finally{sBusy=false;}}
    }
    // 0.38.32: the hiring window in native TS3 art (Elanvr.OpenForBusiness.Hire.Native, tools/build_hire_native_ui_03832.py).
    // User 11/12/2026: «rediseñes la interfaz de contratar empleados para que parezca nativa de los sims 3». The TS2
    // skeleton stays (header with the candidate, list + check marks + hire button + pager, badges and skills); the check
    // mark is TS3's multi-select check box and can be clicked. BusinessDialog falls back to the TS2 window if it cannot open.
    public sealed class HireDialog:ModalDialog
    {
        private const uint Base=0xD0FDC000;private const int PerPage=5,BadgesPerPage=4;private const string Layout="Elanvr.OpenForBusiness.Hire.Native";
        // Test bench: the open window.
        internal static HireDialog Current;
        private readonly List<SimDescription> mCandidates=new List<SimDescription>();
        internal readonly List<ulong> mPending=new List<ulong>();
        private readonly Dictionary<uint,UIImage> mPhotos=new Dictionary<uint,UIImage>();
        private readonly Sim mActor;private readonly BusinessData mBusiness;
        internal bool mAccepted;private int mPage,mSelected,mBadgePage;
        internal HireDialog(Sim actor,BusinessData business,IList<SimDescription> candidates,SimDescription offered):base(Layout,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
        {
            mActor=actor;mBusiness=business;
            try{
                if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar la ventana de contratación.");
                OkayID=Base+1;CancelID=Base+2;SelectedID=OkayID;mModalDialogWindow.Area=OFBUIScale.Center(712,536,0);
                if(candidates!=null)foreach(SimDescription d in candidates)if(EmployeeRecruitment.Eligible(business,d)&&mCandidates.Count<RecruitmentRules.CandidateLimit)mCandidates.Add(d);
                if(offered!=null&&mCandidates.Contains(offered))mPending.Add(offered.SimDescriptionId);
                Set(8,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sims disponibles para contratar"));Set(0x0D,business.Name);
                Set(0x5A,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Insignias de talento"));Set(0x5B,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Habilidades"));
                Hook(1,Accept);Hook(2,OnTriggerCancel);
                Hook(3,delegate{if(mPage>0){mPage--;mSelected=mPage*PerPage;mBadgePage=0;}Draw();});
                Hook(4,delegate{if((mPage+1)*PerPage<mCandidates.Count){mPage++;mSelected=mPage*PerPage;mBadgePage=0;}Draw();});
                Hook(5,delegate{Toggle(mSelected);});Hook(6,delegate{Toggle(mSelected);});
                Hook(7,delegate{if(mBadgePage>0)mBadgePage--;Draw();});Hook(0x0C,delegate{mBadgePage++;Draw();});
                for(uint n=0;n<PerPage;n++){int row=(int)n;
                    Hook(0x10+n,delegate{int i=mPage*PerPage+row;if(i<mCandidates.Count&&i!=mSelected){mSelected=i;mBadgePage=0;}Draw();});
                    Hook(0xB0+n,delegate{int i=mPage*PerPage+row;if(i<mCandidates.Count){mSelected=i;mBadgePage=0;Toggle(i);}else Draw();});}
                for(uint k=0;k<7;k++){Skill skill=SkillManager.GetStaticSkill(BusinessDialog.Skills[k]);Window icon=Child(0x68+k)as Window;ImageDrawable d=icon==null?null:icon.Drawable as ImageDrawable;if(d!=null&&skill!=null){d.Image=UIManager.LoadUIImage(skill.IconKey);icon.Invalidate();icon.IgnoreMouse=false;}}
                UiFontGuard.Prepare(mModalDialogWindow);Draw();
            }catch{Dispose();throw;}
        }
        private WindowBase Child(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(Base+id,true);}
        private Button Button(uint id){return Child(id)as Button;}
        private void Set(uint id,string caption){Text text=Child(id)as Text;if(text!=null){text.Caption=caption??string.Empty;text.IgnoreMouse=true;}}
        private void Visible(uint id,bool value){WindowBase w=Child(id);if(w!=null)w.Visible=value;}
        private void Enable(uint id,bool value){Button b=Button(id);if(b!=null)b.Enabled=value;}
        private void Tip(uint id,string tip){WindowBase w=Child(id);if(w!=null)w.TooltipText=tip??string.Empty;}
        private void Mark(uint id,bool value){Button b=Button(id);if(b==null)return;if(b.Selected==value)b.Selected=!value;b.Selected=value;}
        private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Button(id);if(b!=null)b.Click+=delegate(WindowBase sender,UIButtonClickEventArgs e){e.Handled=true;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Hire UI",ex);mAccepted=false;EndDialog(CancelID);}};}
        // TS2: a candidate enters or leaves the new hires; the cap is the business limit of eight employees.
        internal void Toggle(int index)
        {
            if(index>=0&&index<mCandidates.Count){ulong id=mCandidates[index].SimDescriptionId;if(mPending.Contains(id))mPending.Remove(id);else if(BusinessPresentation.CanHire(Market.EmployeeCount(mBusiness),mPending.Count))mPending.Add(id);}
            Draw();
        }
        private void Accept(){if(mPending.Count==0)return;mAccepted=BusinessUI.Valid(mActor,mBusiness);EndDialog(OkayID);}
        public override void OnTriggerOk(){Accept();}
        public override void OnTriggerCancel(){mAccepted=false;EndDialog(CancelID);}
        private void Photo(uint id,SimDescription sim)
        {
            Window window=Child(id)as Window;ImageDrawable drawable=window==null?null:window.Drawable as ImageDrawable;if(drawable==null)return;
            UIImage old;if(mPhotos.TryGetValue(id,out old)){drawable.Image=null;old.Dispose();mPhotos.Remove(id);}
            UIImage image=sim==null?null:UIUtils.GetUIImageFromThumbnailKey(sim.GetThumbnailKey(ThumbnailSize.Large,0));
            if(image!=null){drawable.Image=image;mPhotos[id]=image;}window.IgnoreMouse=true;window.Invalidate();
        }
        private void Draw()
        {
            int pages=BusinessPresentation.PageCount(mCandidates.Count,PerPage);mPage=Math.Max(0,Math.Min(mPage,pages-1));
            Enable(3,mPage>0);Enable(4,mPage<pages-1);Set(0x0A,(mPage+1)+" / "+pages);
            // 0.38.40 (user 13/12/2026): no staff cap; «Personal: N» counts the staff after the marked hires.
            Set(9,TownBusinessText.Text(TownBusinessText.Staff,Market.EmployeeCount(mBusiness)+mPending.Count));
            bool room=BusinessPresentation.CanHire(Market.EmployeeCount(mBusiness),mPending.Count);
            for(uint n=0;n<PerPage;n++)
            {
                int i=mPage*PerPage+(int)n;bool on=i<mCandidates.Count;foreach(uint slot in new uint[]{0x10+n,0x30+n,0xB0+n})Visible(slot,on);if(!on)continue;
                SimDescription d=mCandidates[i];bool chosen=mPending.Contains(d.SimDescriptionId);
                Mark(0x10+n,i==mSelected);Set(0x30+n,d.FullName);Tip(0x10+n,d.FullName);
                Mark(0xB0+n,chosen);Enable(0xB0+n,chosen||room);
                Tip(0xB0+n,chosen?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar de las nuevas contrataciones"):d.Occupation==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Contratar Sim"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Contratar Sim (dejará su empleo o profesión actual)"));
            }
            if(mCandidates.Count==0)
            {
                Photo(0x52,null);Set(0x50,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay candidatos disponibles"));Set(0x51,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vuelve a consultar para buscar candidatos."));Set(0x54,"");
                for(uint s=0;s<BadgesPerPage;s++)Visible(0x180+s,false);Visible(0x0B,true);Set(0x0B,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay candidatos disponibles."));
                Enable(7,false);Enable(0x0C,false);Skills(null);Visible(5,true);Enable(5,false);Visible(6,false);Enable(1,false);return;
            }
            mSelected=Math.Max(0,Math.Min(mSelected,mCandidates.Count-1));SimDescription selected=mCandidates[mSelected];
            Photo(0x52,selected);Set(0x50,selected.FullName);Set(0x51,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Salario solicitado: §{0}/h",Market.FairWage(selected)));
            Set(0x54,selected.Occupation==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin empleo"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleo actual: {0}",selected.Occupation.CareerName));
            Tip(0x54,selected.Occupation==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin empleo"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleo actual: {0}. Renuncia al confirmar la contratación.",selected.Occupation.CareerName));
            WindowBase job=Child(0x54);if(job!=null)job.IgnoreMouse=false;
            // Badges: the skills panel's badge art, earned ones in BadgeRules.DisplayOrder, four per page as in TS2.
            TalentData talents=Registry.Talents(selected.SimDescriptionId);List<int> badges=new List<int>();
            foreach(int n in BadgeRules.DisplayOrder)if(talents!=null&&talents.Badge((BadgeKind)n)>0)badges.Add(n);
            mBadgePage=Math.Max(0,Math.Min(mBadgePage,BusinessPresentation.PageCount(badges.Count,BadgesPerPage)-1));
            for(int s=0;s<BadgesPerPage;s++)
            {
                int at=mBadgePage*BadgesPerPage+s;WindowBase w=Child(0x180+(uint)s);if(w==null)continue;
                if(at>=badges.Count){w.Visible=false;continue;}
                int n=badges[at],level=talents.Badge((BadgeKind)n);BadgeArt.Set(w,BadgeArt.Key((BadgeKind)n,level,false,false));w.Visible=true;w.IgnoreMouse=false;
                w.TooltipText=BusinessDialog.Badges[n]+" · "+(level==1?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bronce"):level==2?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Plata"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Oro"));
            }
            Visible(0x0B,badges.Count==0);Set(0x0B,global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} no tiene insignias de talento.",selected.FullName));
            bool paged=badges.Count>BadgesPerPage;Visible(7,paged);Visible(0x0C,paged);Enable(7,mBadgePage>0);Enable(0x0C,(mBadgePage+1)*BadgesPerPage<badges.Count);
            Skills(selected);
            bool pending=mPending.Contains(selected.SimDescriptionId);Visible(5,!pending);Visible(6,pending);Enable(5,room);Enable(6,true);
            Tip(5,selected.Occupation==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Contratar Sim"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Contratar Sim (dejará su empleo o profesión actual)"));
            Tip(6,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar de las nuevas contrataciones"));
            Tip(1,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Confirmar {0} contrataciones",mPending.Count));Enable(1,mPending.Count>0);
        }
        private void Skills(SimDescription d)
        {
            string[] labels=BusinessDialog.SkillLabels;
            for(uint k=0;k<7;k++)
            {
                int level=d==null?0:Market.DescriptionSkill(d,BusinessDialog.Skills[k]);Skill skill=SkillManager.GetStaticSkill(BusinessDialog.Skills[k]);int max=skill==null||skill.MaxSkillLevel<=0?10:skill.MaxSkillLevel;
                Set(0x60+k,labels[k]);BubbleMeter meter=Child(0x70+k)as BubbleMeter;if(meter!=null){meter.Initialize(0,max,Math.Min(level,max));meter.IgnoreMouse=false;}
                string tip=global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} · nivel {1}",labels[k],level);Tip(0x68+k,tip);Tip(0x70+k,tip);
            }
        }
        public override void Dispose(){foreach(uint id in mPhotos.Keys){Window w=Child(id)as Window;if(w!=null&&w.Drawable is ImageDrawable)((ImageDrawable)w.Drawable).Image=null;}foreach(UIImage image in mPhotos.Values)image.Dispose();mPhotos.Clear();if(Current==this)Current=null;base.Dispose();}
        // Returns null when the native window cannot open (the caller shows the TS2 window).
        internal static List<ulong> Run(Sim actor,BusinessData b,IList<SimDescription> candidates,SimDescription offered)
        {
            HireDialog dialog;
            try{dialog=new HireDialog(actor,b,candidates,offered);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Hire UI (native window unavailable)",ex);return null;}
            using(dialog){Current=dialog;try{dialog.StartModal();}finally{Current=null;}return dialog.mAccepted?new List<ulong>(dialog.mPending):new List<ulong>();}
        }
        // Test bench helpers.
        internal int CandidateCount{get{return mCandidates.Count;}}
        internal SimDescription Candidate(int i){return i>=0&&i<mCandidates.Count?mCandidates[i]:null;}
        internal void Redraw(){Draw();}
        internal int Selected{get{return mSelected;}}
        internal string Describe(){SimDescription s=mCandidates.Count==0?null:mCandidates[mSelected];return "candidates="+mCandidates.Count+"; page="+(mPage+1)+"; selected="+(s==null?"-":s.FullName)+"; pending="+mPending.Count+"; badgePage="+mBadgePage;}
    }
}
