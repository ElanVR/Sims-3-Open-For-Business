using System;using System.Collections.Generic;
using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.SimIFace.CAS;using Sims3.UI;
namespace Elanvr.OpenForBusiness{
 public enum ClothingDialogKind{Try,Buy,Style}
 public sealed class ClothingCollectionDialog:ModalDialog{
  private const uint Base=0xd0fb9000;
  private readonly SimDescription mRecipient;private readonly ClothingCategory mCategory;private readonly ClothingDialogKind mKind;private readonly bool mCatalog;
  private readonly List<ClothingGarment>[] mLists=new List<ClothingGarment>[4];private readonly List<ClothingGarment> mLook=new List<ClothingGarment>();
  private readonly List<UIImage> mImages=new List<UIImage>();private readonly List<Window> mImageWindows=new List<Window>();
  private readonly ClothingCart mCart;private CASAgeGenderFlags mFlags;private int mBody,mPage,mHighlighted=-1,mCartSelected=-1;
  private bool mAccepted,mCartTab,mDrawing;private SimOutfit mPreview;private ClothingSimPreview mViewer;
  private static readonly BodyTypes[] Bodies={BodyTypes.UpperBody,BodyTypes.LowerBody,BodyTypes.FullBody,BodyTypes.Shoes};
  private ClothingCollectionDialog(SimDescription recipient,ClothingCategory category,ClothingDialogKind kind,bool catalog,ClothingCart cart):base("Elanvr.OpenForBusiness.Clothing"+kind,1,true,PauseMode.PauseSimulator,"OKCancelDialog"){
   mRecipient=recipient;mCategory=category;mKind=kind;mCatalog=catalog;mCart=cart;mFlags=recipient.AgeGenderSpecies;mBody=kind==ClothingDialogKind.Try?0:2;
   try{
    OFBLayoutLocalization.Prepare(mModalDialogWindow,"Elanvr.OpenForBusiness.Clothing"+kind);
    if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar el diálogo original de ropa.");
    OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;float w=kind==ClothingDialogKind.Try?408:kind==ClothingDialogKind.Buy?603:554,h=kind==ClothingDialogKind.Try?414:kind==ClothingDialogKind.Buy?495:570;
    mModalDialogWindow.Area=OFBUIScale.Center(w,h,0);
    if(kind!=ClothingDialogKind.Try)mViewer=new ClothingSimPreview(Child(0x50),Child(0x58));
    // Explicit z-order: original frame and panels, then original controls.
    foreach(uint id in new uint[]{0x700,0x702,0x703,0x701,0x50,8,0x30,0x31,6,7,0x40,0x41,0x42,0x43,0x44,0x45,0x46,0x20,0x21,0x22,0x32,0x33,3,4,0x60,1,2,0x80,0x81,0x82,0x83,0x84}){WindowBase child=Child(id);if(child!=null)child.MoveToFront();}
    Hook(1,delegate{EndDialog(Base+1);});Hook(2,delegate{EndDialog(Base+2);});Hook(3,delegate{if(mPage>0){mPage--;Draw();}});Hook(4,delegate{if((mPage+1)*Capacity<Rows.Count){mPage++;Draw();}});
    for(uint n=0;n<3;n++){int tab=(int)n;Hook(0x20+n,delegate{mBody=tab==1&&mBody==1?3:tab;mPage=0;mHighlighted=-1;Draw();});}
    for(uint n=0;n<8;n++){int tile=(int)n;Hook(0x100+n,delegate{Select(mPage*Capacity+tile);});Hook(0x200+n,delegate{Select(mPage*Capacity+tile);});}
    Slider slider=Child(0x60)as Slider;if(slider!=null)slider.SliderValueChange+=delegate(WindowBase sender,UIValueChangedEventArgs e){if(!mDrawing){mPage=slider.Value;Draw();}};
    if(kind==ClothingDialogKind.Buy){Hook(0x30,delegate{mCartTab=false;mPage=0;Draw();});Hook(0x31,delegate{mCartTab=true;mPage=0;Draw();});Hook(0x32,AddToCart);Hook(0x33,delegate{mCart.Remove(mCartSelected);mCartSelected=-1;Draw();});
     Hook(0x40,delegate{Filter(CASAgeGenderFlags.GenderMask,CASAgeGenderFlags.Female);});Hook(0x41,delegate{Filter(CASAgeGenderFlags.GenderMask,CASAgeGenderFlags.Male);});
     CASAgeGenderFlags[] ages={CASAgeGenderFlags.Toddler,CASAgeGenderFlags.Child,CASAgeGenderFlags.Teen,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Elder};for(uint n=0;n<5;n++){CASAgeGenderFlags age=ages[n];Hook(0x42+n,delegate{Filter(CASAgeGenderFlags.AgeMask,age);});}
    }
    if(!catalog)foreach(ClothingGarment g in ClothingCollection.Extract(recipient,ClothingCollection.DefaultOutfit(recipient,category),category))foreach(ClothingGarment owned in ClothingCollection.For(recipient).Garments)if(owned.SameDesign(g)){mLook.Add(owned);break;}
    Set(8,kind==ClothingDialogKind.Try?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Probarse ropa"):kind==ClothingDialogKind.Buy?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comprar ropa"):catalog?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sugerir un atuendo"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiar estilo de vestir"));Tip(0x20,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Parte superior"));Tip(0x21,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Parte inferior; pulsa de nuevo para ver el calzado de TS3"));Tip(0x22,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Conjuntos"));Tip(3,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Página anterior"));Tip(4,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Página siguiente"));Tip(1,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Aceptar"));Tip(2,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar"));Tip(0x32,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Añadir la prenda seleccionada a la cesta"));Tip(0x33,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar la prenda de la cesta"));UiFontGuard.Prepare(mModalDialogWindow);Draw();
   }catch{Dispose();throw;}
  }
  private WindowBase Child(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}
  private void Tip(uint id,string text){WindowBase c=Child(id);if(c!=null)c.TooltipText=text;}
  private void Visible(uint id,bool value){WindowBase c=Child(id);if(c!=null)c.Visible=value;}
  private void Set(uint id,string value){WindowBase c=Child(id);if(c!=null){c.Caption=value;c.IgnoreMouse=true;}}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Button(id);if(b==null)return;b.Click+=delegate(WindowBase sender,UIButtonClickEventArgs e){e.Handled=true;if(mModalDialogWindow==null)return;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Clothing dialog event",ex);EndDialog(Base+2);}};}
  private List<ClothingGarment> Rows{get{if(mCartTab)return mCart.Items;if(mLists[mBody]==null)mLists[mBody]=mCatalog?ClothingCollection.Catalog(mFlags,mCategory,Bodies[mBody]):ClothingCollection.Available(mRecipient,mCategory,false,Bodies[mBody]);return mLists[mBody];}}
  private int Columns{get{return mKind==ClothingDialogKind.Style?2:mCartTab||mBody==0?3:4;}}
  private int Capacity{get{return Columns*(mKind==ClothingDialogKind.Style?3:2);}}
  private void Filter(CASAgeGenderFlags mask,CASAgeGenderFlags flag){mFlags=(mFlags&~mask)|flag;for(int n=0;n<mLists.Length;n++)mLists[n]=null;mLook.Clear();mHighlighted=-1;mPage=0;ReleasePreview();Draw();}
  private void Picture(uint id,ThumbnailKey key){Window w=Child(id)as Window;ImageDrawable draw=w==null?null:w.Drawable as ImageDrawable;if(draw==null)return;UIImage image=UIUtils.GetUIImageFromThumbnailKey(key);if(image==null)return;draw.Image=image;mImages.Add(image);mImageWindows.Add(w);w.IgnoreMouse=true;w.Invalidate();}
  private void ClearImages(){foreach(Window w in mImageWindows)if(w!=null&&!w.Disposed){ImageDrawable draw=w.Drawable as ImageDrawable;if(draw!=null)draw.Image=null;}mImageWindows.Clear();foreach(UIImage image in mImages)image.Dispose();mImages.Clear();}
  private void ReleasePreview(){ClearImages();if(mPreview!=null){if(mViewer!=null)mViewer.Retire(mPreview);else mPreview.Uncache();mPreview=null;}}
  private CASAgeGenderFlags PreviewFlags(ClothingGarment g){CASAgeGenderFlags flags=(CASAgeGenderFlags)g.AgeGenderSpecies;CASAgeGenderFlags age=(flags&mRecipient.Age)!=0?mRecipient.Age:CASAgeGenderFlags.None;foreach(CASAgeGenderFlags candidate in new[]{CASAgeGenderFlags.Adult,CASAgeGenderFlags.YoungAdult,CASAgeGenderFlags.Teen,CASAgeGenderFlags.Child,CASAgeGenderFlags.Toddler,CASAgeGenderFlags.Elder})if(age==CASAgeGenderFlags.None&&(flags&candidate)!=0)age=candidate;CASAgeGenderFlags gender=(flags&mRecipient.Gender)!=0?mRecipient.Gender:(flags&CASAgeGenderFlags.Female)!=0?CASAgeGenderFlags.Female:CASAgeGenderFlags.Male;return age|gender;}
  private SimDescription RecipientFor(CASAgeGenderFlags flags){if(mRecipient.Household!=null)foreach(SimDescription member in mRecipient.Household.SimDescriptions)if(member.IsHuman&&(member.Age&flags)!=0&&(member.Gender&flags)!=0)return member;if((mRecipient.Age&flags)!=0&&(mRecipient.Gender&flags)!=0)return mRecipient;return null;}
  private void Select(int index){if(index<0||index>=Rows.Count)return;if(mCartTab){mCartSelected=index;Draw();return;}ClothingGarment g=Rows[index];ClothingCollection.LoadDesign(g);mHighlighted=index;
   for(int n=mLook.Count-1;n>=0;n--)if(mLook[n].Body==g.Body||g.Body==(int)BodyTypes.FullBody&&(mLook[n].Body==(int)BodyTypes.UpperBody||mLook[n].Body==(int)BodyTypes.LowerBody)||(g.Body==(int)BodyTypes.UpperBody||g.Body==(int)BodyTypes.LowerBody)&&mLook[n].Body==(int)BodyTypes.FullBody)mLook.RemoveAt(n);
   mLook.Add(g);ReleasePreview();if(mKind==ClothingDialogKind.Style)mPreview=ClothingCollection.Compose(mRecipient,mCategory,PreviewLook());Draw();if(mKind==ClothingDialogKind.Buy)RecordCart("select",g,false);
  }
  private bool AlreadyOwned(ClothingGarment g){if(g==null||g.Preset==null)return false;foreach(ClothingGarment owned in ClothingCollection.For(mRecipient).Garments)if(owned.SameDesign(g))return true;return false;}
  private string CartReason(ClothingGarment g){return AlreadyOwned(g)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Esta prenda ya pertenece al armario de tu unidad doméstica."):mCart.CannotAdd(g);}
  private void RecordCart(string stage,ClothingGarment g,bool added){ClothingDiagnostics.Record("cart",stage+"; part="+(g==null?"none":g.Part.InstanceId.ToString("X16"))+"; flags="+(g==null?"none":g.AgeGenderSpecies.ToString("X8"))+"; added="+added+"; count="+mCart.Items.Count+"; total="+mCart.Total+"; reason="+(added?"none":CartReason(g)??"none"),Sim.ActiveActor,null);}
  private void AddToCart(){if(mKind!=ClothingDialogKind.Buy||mCartTab)return;ClothingGarment g=mHighlighted>=0&&mHighlighted<Rows.Count?Rows[mHighlighted]:null;bool added=CartReason(g)==null&&mCart.Add(g);RecordCart("add",g,added);Draw();}
  private void Draw(){
   if(mModalDialogWindow==null)return;mDrawing=true;
   try{
    ClearImages();List<ClothingGarment> rows=Rows;int capacity=Capacity,pages=Math.Max(1,(rows.Count+capacity-1)/capacity);mPage=Math.Max(0,Math.Min(mPage,pages-1));
    Rect area=mKind==ClothingDialogKind.Try?new Rect(52,105,356,329):mKind==ClothingDialogKind.Style?new Rect(256,136,486,480):mCartTab?new Rect(240,151,544,375):new Rect(240,187,544,411);
    int columns=Columns,nrows=mKind==ClothingDialogKind.Style?3:2;bool tops=mCartTab||mBody==0;float tw=tops?101:71,th=tops?101:106;
    for(uint n=0;n<8;n++){int index=mPage*capacity+(int)n;bool present=n<capacity&&index<rows.Count;Visible(0x100+n,present&&tops);Visible(0x200+n,present&&!tops);Visible(0x120+n,present);Visible(0x140+n,present);if(!present)continue;
     float x=area.TopLeft.x+(n%columns)*area.Width/columns+(area.Width/columns-tw)/2,y=area.TopLeft.y+(n/columns)*area.Height/nrows+(area.Height/nrows-th)/2;Rect tile=OFBUIScale.Design(x,y,x+tw,y+th);Child(0x100+n).Area=tile;Child(0x200+n).Area=tile;Child(0x140+n).Area=tile;Child(0x120+n).Area=OFBUIScale.Design(x+3,y+3,x+tw-3,y+th-3);
     ClothingGarment g=rows[index];bool selected=mCartTab?index==mCartSelected:index==mHighlighted;if(!mCatalog)foreach(ClothingGarment worn in mLook)if(worn.SameDesign(g))selected=true;Button((tops?0x100u:0x200u)+n).Selected=selected;Child(0x140+n).MoveToFront();Child((tops?0x100u:0x200u)+n).MoveToFront();Child(0x120+n).MoveToFront();Picture(0x120+n,new ThumbnailKey(g.Part,(int)g.PresetIndex,(uint)g.Body,(uint)(mCartTab?PreviewFlags(g):mFlags),ThumbnailSize.Large));Tip((tops?0x100u:0x200u)+n,AlreadyOwned(g)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Prenda adquirida"):mKind==ClothingDialogKind.Buy?"§"+mCart.Price(g):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Seleccionar prenda"));
    }
    for(uint n=0;n<3;n++){Button b=Button(0x20+n);b.Visible=!mCartTab;b.Selected=mBody==n||n==1&&mBody==3;}if(mKind==ClothingDialogKind.Buy){Child(3).Area=mCartTab?OFBUIScale.Design(222,210,242,267):OFBUIScale.Design(220,267,240,324);Child(4).Area=mCartTab?OFBUIScale.Design(541,210,561,267):OFBUIScale.Design(544,267,564,324);Child(0x60).Area=mCartTab?OFBUIScale.Design(240,372,540,384):OFBUIScale.Design(241,410,541,422);}
    Button(3).Enabled=mPage>0;Button(4).Enabled=mPage+1<pages;Slider slider=Child(0x60)as Slider;if(slider!=null){slider.MaxValue=Math.Max(1,pages-1);slider.Value=mPage;slider.Enabled=pages>1;}
    if(mKind==ClothingDialogKind.Buy){Set(6,global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} prendas en la cesta",mCart.Items.Count));Set(7,global::Elanvr.OpenForBusiness.OFBLocalization.Text("§{0} en total",mCart.Total));Button(0x30).Selected=!mCartTab;Button(0x31).Selected=mCartTab;Visible(0x32,!mCartTab);Visible(0x33,mCartTab);Button(0x33).Enabled=mCartSelected>=0&&mCartSelected<mCart.Items.Count;
     ClothingGarment highlighted=!mCartTab&&mHighlighted>=0&&mHighlighted<rows.Count?rows[mHighlighted]:null;string reason=CartReason(highlighted);Button(0x32).Enabled=reason==null;Tip(0x32,reason??global::Elanvr.OpenForBusiness.OFBLocalization.Text("Añadir la prenda seleccionada a la cesta"));Button(1).Enabled=mCart.Items.Count>0;for(uint n=0;n<7;n++)Visible(0x40+n,!mCartTab);Button(0x40).Selected=(mFlags&CASAgeGenderFlags.Female)!=0;Button(0x41).Selected=(mFlags&CASAgeGenderFlags.Male)!=0;
     CASAgeGenderFlags[] ages={CASAgeGenderFlags.Toddler,CASAgeGenderFlags.Child,CASAgeGenderFlags.Teen,CASAgeGenderFlags.Adult|CASAgeGenderFlags.YoungAdult,CASAgeGenderFlags.Elder};for(uint n=0;n<5;n++)Button(0x42+n).Selected=(mFlags&ages[n])!=0;for(uint n=0;n<5;n++)Visible(0x80+n,!mCart.PublicPrices);int remaining=Math.Max(0,mCart.Stock-mCart.Items.Count);Set(0x82,remaining.ToString());Visible(0x83,!mCart.PublicPrices&&remaining>0);if(!mCart.PublicPrices&&remaining>0)Child(0x83).Area=OFBUIScale.Design(138,450-79f*remaining/Math.Max(1,mCart.Stock),158,450);
    }else{Button(1).Enabled=mLook.Count>0;Tip(1,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Aceptar las prendas seleccionadas"));}
    if(mViewer!=null){if(mKind==ClothingDialogKind.Buy){List<ClothingGarment> look=new List<ClothingGarment>(mLook);CASAgeGenderFlags flags=mFlags;if(mCartTab&&mCartSelected>=0&&mCartSelected<rows.Count){ClothingGarment selected=rows[mCartSelected];look=new List<ClothingGarment>{selected};flags=PreviewFlags(selected);}SimDescription source=RecipientFor(flags)??mRecipient;mViewer.ShowCatalog(source,flags,mCategory,look);}else mViewer.Show(mRecipient,mPreview??ClothingCollection.DefaultOutfit(mRecipient,mCategory));}
   }finally{mDrawing=false;}
  }
  protected override bool OnEnd(uint id){if(id==Base+1){if(mKind==ClothingDialogKind.Buy?mCart.Items.Count<1:mLook.Count<1)return false;mAccepted=true;}else mAccepted=false;ClearImages();return base.OnEnd(id);}
  public override void Dispose(){try{if(mViewer!=null)mViewer.Dispose();ClearImages();}finally{base.Dispose();}}
  private static bool Allowed(Sim actor,SimDescription recipient){return Bootstrap.Ready&&actor!=null&&actor.IsSelectable&&ClothingOutfits.EligibleRecipient(recipient)&&ModalDialog.EnableModalDialogs;}
  // A catalog preview may borrow a complement to display a complete body.
  // The cart still contains only the explicitly added garments.
  private List<ClothingGarment> PreviewLook(){List<ClothingGarment> chosen=new List<ClothingGarment>(mLook);if(mCatalog){bool top=false,bottom=false;foreach(ClothingGarment g in chosen){top|=g.Body==(int)BodyTypes.UpperBody;bottom|=g.Body==(int)BodyTypes.LowerBody;}if(top!=bottom){List<ClothingGarment> complement=ClothingCollection.Catalog(mFlags,mCategory,top?BodyTypes.LowerBody:BodyTypes.UpperBody);if(complement.Count>0)chosen.Add(complement[0]);}}return chosen;}
  private ClothingOutfitLine MakeLine(){List<ClothingGarment> chosen=mKind==ClothingDialogKind.Try?PreviewLook():new List<ClothingGarment>(mLook);
   SimOutfit outfit=mPreview;mPreview=null;if(outfit==null)outfit=ClothingCollection.Compose(mRecipient,mCategory,chosen);ClothingDiagnostics.Record("outfit","UI accepted; kind="+mKind+"; category="+mCategory+"; selected="+ClothingCollection.SelectionSignature(chosen)+"; built="+(outfit==null?"null":outfit.Key.InstanceId.ToString("X16")),mRecipient.CreatedSim,null);return new ClothingOutfitLine{RecipientId=mRecipient.SimDescriptionId,CollectionCategory=(int)mCategory,Category=ClothingOutfits.NativeCategory(mCategory),Garments=chosen,Outfit=outfit,CollectionOnly=outfit==null,Units=mCatalog?chosen.Count:1};}
  public static ClothingOutfitLine Choose(Sim actor,SimDescription recipient,ClothingCategory category,bool catalog){return ChooseSingle(actor,recipient,category,catalog,catalog?ClothingDialogKind.Try:ClothingDialogKind.Style);}
  public static ClothingOutfitLine ChooseSuggested(Sim actor,SimDescription recipient,ClothingCategory category){return ChooseSingle(actor,recipient,category,true,ClothingDialogKind.Style);}
  private static ClothingOutfitLine ChooseSingle(Sim actor,SimDescription recipient,ClothingCategory category,bool catalog,ClothingDialogKind kind){
   if(!Allowed(actor,recipient))return null;int generation=Bootstrap.Generation;ClothingCollection.SeedHousehold(recipient);
   using(ClothingCollectionDialog dialog=new ClothingCollectionDialog(recipient,category,kind,catalog,null))try{dialog.StartModal();return dialog.mAccepted&&Bootstrap.Ready&&generation==Bootstrap.Generation?dialog.MakeLine():null;}finally{dialog.ReleasePreview();}
  }
  public static bool ChoosePurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int stock,int budget,int price,bool publicPrices){return ChoosePurchase(actor,recipient,parcel,stock,budget,price,publicPrices,ClothingCategory.Everyday);}
  public static bool ChoosePurchase(Sim actor,SimDescription recipient,ClothingParcel parcel,int stock,int budget,int price,bool publicPrices,ClothingCategory category){
   if(!Allowed(actor,recipient))return false;int generation=Bootstrap.Generation;ClothingCollection.SeedHousehold(recipient);
   using(ClothingCollectionDialog dialog=new ClothingCollectionDialog(recipient,category,ClothingDialogKind.Buy,true,new ClothingCart(stock,budget,price,publicPrices)))try{
    dialog.StartModal();if(!dialog.mAccepted||!Bootstrap.Ready||generation!=Bootstrap.Generation)return false;
    foreach(ClothingGarment g in dialog.mCart.Items)parcel.Outfits.Add(new ClothingOutfitLine{RecipientId=recipient.SimDescriptionId,CollectionCategory=g.Category,Category=ClothingOutfits.NativeCategory((ClothingCategory)g.Category),Garments=new List<ClothingGarment>{g.Copy()},CollectionOnly=true,Units=1});parcel.Quantity=dialog.mCart.Items.Count;return parcel.Quantity>0;
   }finally{dialog.ReleasePreview();}
  }
 }
}
