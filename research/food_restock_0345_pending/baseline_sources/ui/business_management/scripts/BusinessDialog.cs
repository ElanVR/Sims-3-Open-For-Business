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
            Set(0x09,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sims restantes que puedes contratar: {0}",Math.Max(0,8-Market.EmployeeCount(mBusiness)-mPending.Count)));Set(0x0A,(mPage+1)+" / "+pages);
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
            try{using(BusinessDialog dialog=new BusinessDialog(actor,business,true,false,false,new List<SimDescription>{candidate})){dialog.mPending.Add(candidate.SimDescriptionId);dialog.DrawHire();dialog.StartModal();return dialog.mAccepted&&dialog.mPending.Contains(candidate.SimDescriptionId);}}
            finally{sBusy=false;}
        }
        public static List<ulong> Hire(Sim actor,BusinessData b){List<ulong> result=new List<ulong>();if(sBusy||!ModalDialog.EnableModalDialogs||!BusinessUI.Valid(actor,b))return result;SaleTool.Stop();List<SimDescription> candidates=EmployeeRecruitment.Candidates(b);sBusy=true;try{using(BusinessDialog dialog=new BusinessDialog(actor,b,true,false,false,candidates)){dialog.StartModal();if(dialog.mAccepted)result.AddRange(dialog.mPending);}}finally{sBusy=false;}return result;}
        public static int? Price(Sim actor,BusinessData b,bool all){return Price(actor,b,all,false);}
        public static int? Price(Sim actor,BusinessData b,bool all,bool restaurant){if(sBusy||!ModalDialog.EnableModalDialogs||!BusinessUI.Valid(actor,b))return null;SaleTool.Stop();sBusy=true;try{using(BusinessDialog dialog=new BusinessDialog(actor,b,false,all,restaurant,null)){dialog.StartModal();return dialog.mAccepted?(int?)dialog.mBand:null;}}finally{sBusy=false;}}
        public static void Perks(Sim actor,BusinessData b){if(sBusy||!ModalDialog.EnableModalDialogs||!BusinessUI.Valid(actor,b))return;SaleTool.Stop();sBusy=true;try{using(BusinessPerksDialog dialog=new BusinessPerksDialog(actor,b)){dialog.Run();if(dialog.Accepted&&BusinessUI.Valid(actor,b))BusinessUI.ApplyPerks(actor,b,dialog.Pending);}}finally{sBusy=false;}}
    }
}
