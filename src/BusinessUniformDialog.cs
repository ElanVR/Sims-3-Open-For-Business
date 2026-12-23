using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public sealed class BusinessUniformDialog:ModalDialog
 {
  // 0.38.11: the planner opens the window rebuilt with native TS3 art (Uniform.NativeSelect,
  // tools/build_uniform_native_ui_03811.py), replacing the TS2-converted Uniform window at the user's request
  // (8/12/2026). Same relative IDs; the native window adds 0x23 (shoes), 0x34 (create / saved tab container:
  // 0x30 / 0x31 are TabControls), 0x58 (3D loading text), twelve tiles (4 x 3) and rotate petals 0x72 / 0x73;
  // the TS2 slider 0x60 is gone. Drawing order is authored in the layout (category tabs under the card).
  private const uint Base=0xd0fd9000;private const int PerPage=12;private const string Layout="Elanvr.OpenForBusiness.Uniform.NativeSelect";
  private readonly Sim mTarget;private readonly BusinessData mBusiness;private readonly StaffData mEmployee;
  private readonly List<BusinessUniformData> mLibrary;private readonly Dictionary<int,List<ClothingGarment>> mCatalog=new Dictionary<int,List<ClothingGarment>>();
  private readonly List<UIImage> mImages=new List<UIImage>();private readonly List<Window> mWindows=new List<Window>();
  private readonly Dictionary<ulong,SimOutfit> mLibraryPreviews=new Dictionary<ulong,SimOutfit>();
  private List<ClothingGarment> mLook;private SimOutfit mPreview;private BusinessUniformData mChosen;private ClothingSimPreview mViewer;
  private int mCategory=1,mBody=2,mPage,mHighlight=-1,mCamera;private bool mSaved,mAccepted,mDrawing;private ulong mSerial;
  private static readonly BodyTypes[] Bodies={BodyTypes.UpperBody,BodyTypes.LowerBody,BodyTypes.FullBody,BodyTypes.Shoes};
  private static readonly ClothingCategory[] Categories={ClothingCategory.Everyday,ClothingCategory.Everyday,ClothingCategory.Formal,ClothingCategory.Underwear,ClothingCategory.Sleep,ClothingCategory.Swim,ClothingCategory.Athletic};
  private BusinessUniformDialog(Sim target,BusinessData b,StaffData e):base(Layout,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   mTarget=target;mBusiness=b;mEmployee=e;mLibrary=new List<BusinessUniformData>(EmployeeUniforms.Library(b));mSerial=b.UniformSerial;foreach(BusinessUniformData u in mLibrary)mSerial=Math.Max(mSerial,u.Id);
   SimOutfit initial=EmployeeUniforms.Basis(target.SimDescription,e);if(e.HasUniform&&e.BusinessUniformId==0)initial=target.SimDescription.GetOutfit((OutfitCategories)e.UniformCategory,e.UniformIndex)??initial;mLook=EmployeeUniforms.Extract(target.SimDescription,initial);
   foreach(BusinessUniformData u in mLibrary)if(u.Id==e.BusinessUniformId&&EmployeeUniforms.Compatible(target.SimDescription,u)){mLook=EmployeeUniforms.Copy(u.Parts);mChosen=u;break;}
   try{
    if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar la ventana de uniformes.");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
    mModalDialogWindow.Area=OFBUIScale.Center(712,536,0);
    mViewer=new ClothingSimPreview(Child(0x50),Child(0x58));
    Child(8).Caption=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Planificar uniforme de trabajo");Child(8).IgnoreMouse=true;
    Hook(1,delegate{EndDialog(Base+1);});Hook(2,delegate{EndDialog(Base+2);});Hook(3,delegate{if(mPage>0){mPage--;Draw();}});Hook(4,delegate{if(mPage+1<PageCount){mPage++;Draw();}});
    HookTabs(Child(0x34));Hook(0x32,Add);Hook(0x33,Delete);if(Child(0x25)!=null){Hook(0x25,OpenDesign);string cas;Child(0x25).TooltipText=Sims3.SimIFace.StringTable.GetLocalizedString("Ui/Tooltip/CreateAStyle:CreateAStyle",out cas)&&!string.IsNullOrEmpty(cas)?cas:"Crear un estilo";}
    for(uint n=0;n<7;n++){int tab=(int)n;Hook(0x40+n,delegate{mCategory=tab;mHighlight=-1;Focus();Draw();});}
    for(uint n=0;n<4;n++){int body=(int)n;Hook(0x20+n,delegate{mBody=body;mHighlight=-1;Focus();Draw();});}
    for(uint n=0;n<PerPage;n++){int tile=(int)n;Hook(0x100+n,delegate{Select(mSaved?mPage*PerPage+tile:Slot(tile));});}
    Hook(0x70,delegate{mCamera=1;mViewer.Camera(mCamera);});Hook(0x71,delegate{mCamera=0;mViewer.Camera(mCamera);});Hook(0x72,delegate{mViewer.AdjustView(-.25f,0);});Hook(0x73,delegate{mViewer.AdjustView(.25f,0);});
    Tip(0x30,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Crear un uniforme"));Tip(0x31,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Uniformes guardados del negocio"));Tip(0x32,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Guardar este conjunto en la biblioteca del negocio"));Tip(0x33,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Eliminar el uniforme seleccionado; los uniformes asignados se conservan"));
    string[] tabs={global::Elanvr.OpenForBusiness.OFBLocalization.Text("Peinados y sombreros"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Diario"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Formal"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa interior"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pijama"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bañador"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Deportivo")};for(uint n=0;n<7;n++)Tip(0x40+n,tabs[n]);Tip(0x20,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Parte superior"));Tip(0x21,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Parte inferior"));Tip(0x23,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Calzado"));Tip(0x22,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Conjunto completo"));Tip(1,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar uniforme"));Tip(2,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar"));Tip(3,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Página anterior"));Tip(4,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Página siguiente"));Tip(0x70,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vista de detalle"));Tip(0x71,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vista de cuerpo entero"));
    UiFontGuard.Prepare(mModalDialogWindow);Rebuild();Focus();Draw();
   }catch{Dispose();throw;}
  }
  private WindowBase Child(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}
  // Saved hides the category column (user 8/12: "estira la card ... para que no se vea esa columna vacía"):
  // the card 0x800 stretches 40 layout px left over it; inside it (relative areas) the grid and the pager move
  // +20 so they stay centred, and Delete +40 so it stays at the right end. Home areas are read once.
  private readonly Dictionary<uint,Rect> mHome=new Dictionary<uint,Rect>();
  private void Stretch(bool wide){Shift(0x800,wide?-40:0,true);for(uint n=0;n<PerPage;n++){Shift(0x100+n,wide?20:0,false);Shift(0x120+n,wide?20:0,false);}foreach(uint id in new uint[]{3,4,6})Shift(id,wide?20:0,false);Shift(0x33,wide?40:0,false);}
  private void Shift(uint id,float dx,bool leftOnly){WindowBase w=Child(id);if(w==null)return;Rect home;if(!mHome.TryGetValue(id,out home)){home=w.Area;mHome[id]=home;}float d=OFBUIScale.Pixels(dx);Rect r=new Rect(home.TopLeft.x+d,home.TopLeft.y,home.BottomRight.x+(leftOnly?0:d),home.BottomRight.y);if(w.Area.TopLeft.x!=r.TopLeft.x||w.Area.BottomRight.x!=r.BottomRight.x)w.Area=r;}
  private void Mark(uint id,bool value){Button b=Button(id);if(b==null)return;if(b.Selected==value)b.Selected=!value;b.Selected=value;}
  // TabContainer is internal to the game UI assembly: its TabSelect event and SelectTab are reached by reflection (as Buy).
  private const System.Reflection.BindingFlags AnyMember=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
  private void HookTabs(WindowBase box){if(box==null)throw new InvalidOperationException("Uniform tabs missing");System.Reflection.EventInfo e=box.GetType().GetEvent("TabSelect",AnyMember);if(e==null)throw new InvalidOperationException("Uniform tabs without TabSelect");e.GetAddMethod(true).Invoke(box,new object[]{Delegate.CreateDelegate(e.EventHandlerType,this,typeof(BusinessUniformDialog).GetMethod("OnTab",AnyMember))});}
  private void OnTab(TabControl old,TabControl now){if(mDrawing||now==null||mModalDialogWindow==null||mModalDialogWindow.Disposed)return;try{bool saved=now==Child(0x31);if(!saved&&now!=Child(0x30))return;if(saved!=mSaved){mSaved=saved;mPage=0;mHighlight=-1;Draw();}}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Business uniform tabs",ex);EndDialog(Base+2);}}
  private void SelectTab(){WindowBase box=Child(0x34);TabControl tab=Child(mSaved?0x31u:0x30u)as TabControl;if(box==null||tab==null)return;System.Reflection.MethodInfo select=box.GetType().GetMethod("SelectTab",AnyMember,null,new Type[]{typeof(TabControl)},null);if(select!=null)select.Invoke(box,new object[]{tab});}
  private void Tip(uint id,string text){WindowBase w=Child(id);if(w!=null)w.TooltipText=text;}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Button(id);if(b!=null)b.Click+=delegate(WindowBase sender,UIButtonClickEventArgs e){e.Handled=true;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Business uniform UI",ex);EndDialog(Base+2);}};}
  private List<ClothingGarment> Rows{get{int key=mCategory*4+mBody;List<ClothingGarment> result;if(!mCatalog.TryGetValue(key,out result)){result=EmployeeUniforms.Catalog(mTarget.SimDescription,Categories[mCategory],mCategory==0?BodyTypes.Hair:Bodies[mBody]);mCatalog.Add(key,result);}return result;}}
  private List<BusinessUniformData> Saved{get{List<BusinessUniformData> result=new List<BusinessUniformData>();foreach(BusinessUniformData u in mLibrary)if(EmployeeUniforms.Compatible(mTarget.SimDescription,u))result.Add(u);return result;}}
  private int Count{get{return mSaved?Saved.Count:Rows.Count;}}
  // 0.39.6 (user 19/12/2026: native CAS parity): catalog tiles a row per garment with its colours (CASClothingRow;
  // hairstyles one tile each, GarmentGrid); the tile of the uniform's garment is selected and its page opened.
  private readonly Dictionary<int,List<int[]>> mPages=new Dictionary<int,List<int[]>>();
  private BodyTypes CatalogBody{get{return mCategory==0?BodyTypes.Hair:Bodies[mBody];}}
  private List<int[]> Pages{get{int key=mCategory*4+mBody;List<int[]> pages;if(!mPages.TryGetValue(key,out pages)){pages=GarmentGrid.Pages(Rows,4,PerPage/4,!EmployeeUniforms.HairColoured(CatalogBody));mPages.Add(key,pages);}return pages;}}
  private int PageCount{get{return mSaved?Math.Max(1,(Saved.Count+PerPage-1)/PerPage):Pages.Count;}}
  private int Slot(int tile){List<int[]> pages=Pages;return mPage<pages.Count&&tile<pages[mPage].Length?pages[mPage][tile]:-1;}
  private int WornIndex(){if(mSaved)return mHighlight;ClothingGarment worn=null;foreach(ClothingGarment g in mLook)if(g.Body==(int)CatalogBody)worn=g;try{return GarmentGrid.Worn(Rows,worn);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Uniform worn tile",ex);return -1;}}
  private void Focus(){mPage=mSaved?Math.Max(0,mHighlight)/PerPage:GarmentGrid.PageOf(Pages,WornIndex());}
  // 0.39.6 Create a Style (0x25) on the uniform garment of the shown body (a hat in the hair category): its design
  // changes in the look, live in the preview.
  private bool mDesignQueued;
  private int DesignSlot(){if(mSaved)return -1;for(int n=mLook.Count-1;n>=0;n--){ClothingGarment g=mLook[n];if(g.Body!=(int)CatalogBody)continue;if(CatalogBody==BodyTypes.Hair&&!ClothingCollection.IsHat(new CASPart(g.Part)))return -1;if(g.NativePreset==null&&g.Preset==null)ClothingCollection.LoadDesign(g);return GarmentDesign.Editable(g.NativePreset??g.Preset)?n:-1;}return -1;}
  private ClothingGarment DesignTarget(){int n=DesignSlot();return n<0?null:mLook[n];}
  private void QueueRebuild(){if(mDesignQueued)return;mDesignQueued=true;Bootstrap.Defer(delegate{mDesignQueued=false;if(mModalDialogWindow==null||mModalDialogWindow.Disposed||mAccepted)return;try{Rebuild();Draw();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Business uniform design",ex);}});}
  private void OpenDesign()
  {
   int slot=DesignSlot();if(slot<0)return;ClothingGarment current=mLook[slot],design=current.Copy();string start=current.NativePreset??current.Preset;List<ClothingGarment> look=mLook;
   Rect area=mModalDialogWindow.Area;
   GarmentDesign.Open(start,area.TopLeft.x+area.Width*.66f,area.TopLeft.y+area.Height*.5f,delegate(string live){if(mModalDialogWindow==null||mModalDialogWindow.Disposed||mAccepted||!object.ReferenceEquals(look,mLook))return;design.NativePreset=live;design.Preset=ClothingCollection.CanonicalPreset(live);mLook[slot]=design;QueueRebuild();},
    delegate(string picked){if(mModalDialogWindow==null||mModalDialogWindow.Disposed||mAccepted||!object.ReferenceEquals(look,mLook))return;if(picked!=null){design.NativePreset=picked;design.Preset=ClothingCollection.CanonicalPreset(picked);mLook[slot]=design;mChosen=null;}else mLook[slot]=current;QueueRebuild();});
  }
  private void Rebuild(){if(mPreview!=null){if(mViewer!=null)mViewer.Retire(mPreview);else mPreview.Uncache();mPreview=null;}mPreview=EmployeeUniforms.Compose(mTarget.SimDescription,mEmployee,mLook);}
  private void Select(int index)
  {if(index<0||index>=Count)return;mHighlight=index;if(mSaved){mChosen=Saved[index];mLook=EmployeeUniforms.Copy(mChosen.Parts);}else{ClothingGarment g=Rows[index];ClothingCollection.LoadDesign(g);mChosen=null;for(int n=mLook.Count-1;n>=0;n--)if(mLook[n].Body==g.Body||g.Body==(int)BodyTypes.FullBody&&(mLook[n].Body==(int)BodyTypes.UpperBody||mLook[n].Body==(int)BodyTypes.LowerBody)||(g.Body==(int)BodyTypes.UpperBody||g.Body==(int)BodyTypes.LowerBody)&&mLook[n].Body==(int)BodyTypes.FullBody)mLook.RemoveAt(n);mLook.Add(g.Copy());
    // Selecting one half of a two-piece outfit must still give a complete preview.
    bool top=false,bottom=false;foreach(ClothingGarment part in mLook){top|=part.Body==(int)BodyTypes.UpperBody;bottom|=part.Body==(int)BodyTypes.LowerBody;}if(top!=bottom){List<ClothingGarment> complement=EmployeeUniforms.Catalog(mTarget.SimDescription,Categories[mCategory],top?BodyTypes.LowerBody:BodyTypes.UpperBody);if(complement.Count>0){ClothingCollection.LoadDesign(complement[0]);mLook.Add(complement[0].Copy());}}
   }Rebuild();Draw();}
  private BusinessUniformData SaveLook()
  {foreach(BusinessUniformData u in mLibrary)if(EmployeeUniforms.Same(u.Parts,mLook))return u;BusinessUniformData added=new BusinessUniformData{Id=++mSerial,Name="Uniforme "+mSerial,AgeGenderSpecies=(uint)mTarget.SimDescription.AgeGenderSpecies,Parts=EmployeeUniforms.Copy(mLook)};mLibrary.Add(added);return added;}
  private void Add(){if(mPreview==null)return;mChosen=SaveLook();mSaved=true;mPage=Saved.IndexOf(mChosen)/PerPage;mHighlight=Saved.IndexOf(mChosen);Draw();}
  private void Delete(){if(mChosen==null||EmployeeUniforms.InUse(mBusiness,mChosen.Id))return;mLibrary.Remove(mChosen);mChosen=null;mHighlight=-1;Draw();}
  private void ClearImages(){for(int n=0;n<mWindows.Count;n++){ImageDrawable draw=mWindows[n].Drawable as ImageDrawable;if(draw!=null)draw.Image=null;}mWindows.Clear();foreach(UIImage image in mImages)image.Dispose();mImages.Clear();}
  // 0.38.10: a CAS ThumbnailKey takes the preset ID (CASUtils.PartDataGetPresetId), not the preset index
  // (catalog rows keep the index); with the index the tile showed another colour than the one applied.
  private static int ThumbPreset(ClothingGarment g){try{if(g.PresetIndex<CASUtils.PartDataNumPresets(g.Part)){uint id=CASUtils.PartDataGetPresetId(g.Part,g.PresetIndex);return id==uint.MaxValue?-1:(int)id;}}catch(Exception ex){Bootstrap.Error("Garment thumbnail preset",ex);}return -1;}
  private void Picture(uint id,ThumbnailKey key){Window w=Child(id)as Window;ImageDrawable draw=w==null?null:w.Drawable as ImageDrawable;if(draw==null)return;UIImage image=UIUtils.GetUIImageFromThumbnailKey(key);if(image==null)return;draw.Image=image;mImages.Add(image);mWindows.Add(w);w.IgnoreMouse=true;w.Invalidate();}
  private void Draw(){if(mDrawing)return;mDrawing=true;try{DrawBody();}finally{mDrawing=false;}}
  private void DrawBody()
  {
   ClearImages();List<ulong> keep=new List<ulong>();if(mSaved){List<BusinessUniformData> saved=Saved;for(int i=mPage*PerPage;i<Math.Min(saved.Count,(mPage+1)*PerPage);i++)keep.Add(saved[i].Id);}foreach(ulong id in new List<ulong>(mLibraryPreviews.Keys))if(!keep.Contains(id)){mLibraryPreviews[id].Uncache();mLibraryPreviews.Remove(id);}int count=Count,pages=PageCount;mPage=Math.Max(0,Math.Min(mPage,pages-1));int worn=mSaved?-1:WornIndex();
   SelectTab();Stretch(mSaved);Button(0x32).Visible=!mSaved;Button(0x32).Enabled=mPreview!=null;Button(0x33).Visible=mSaved;Button(0x33).Enabled=mChosen!=null&&!EmployeeUniforms.InUse(mBusiness,mChosen.Id);
   for(uint n=0;n<7;n++){Button(0x40+n).Visible=!mSaved;Mark(0x40+n,mCategory==n);}if(Child(0x25)!=null)Child(0x25).Visible=!mSaved&&DesignTarget()!=null;if(!mSaved)Child(0x40+(uint)mCategory).MoveToFront();for(uint n=0;n<4;n++){Button(0x20+n).Visible=!mSaved&&mCategory!=0;Mark(0x20+n,mBody==n);}
   for(uint n=0;n<PerPage;n++){int index=mSaved?mPage*PerPage+(int)n:Slot((int)n);bool present=index>=0&&index<count;Button(0x100+n).Visible=present;Child(0x120+n).Visible=present;if(!present)continue;Button(0x100+n).Selected=index==mHighlight;
    if(mSaved){BusinessUniformData u=Saved[index];SimOutfit thumbnail;if(!mLibraryPreviews.TryGetValue(u.Id,out thumbnail)){thumbnail=EmployeeUniforms.Compose(mTarget.SimDescription,mEmployee,u.Parts);if(thumbnail!=null)mLibraryPreviews.Add(u.Id,thumbnail);}if(thumbnail!=null)Picture(0x120+n,new ThumbnailKey(thumbnail,-4,ThumbnailSize.Large,ThumbnailCamera.Body,(uint)mTarget.SimDescription.AgeGenderSpecies));Tip(0x100+n,u.Name);}
    else{ClothingGarment g=Rows[index];Button(0x100+n).Selected=index==worn;Picture(0x120+n,new ThumbnailKey(g.Part,ThumbPreset(g),(uint)g.Body,(uint)mTarget.SimDescription.AgeGenderSpecies,ThumbnailSize.Large));}
   }
   Button(3).Enabled=mPage>0;Button(4).Enabled=mPage+1<pages;Button(1).Enabled=mPreview!=null&&(!mSaved||mChosen!=null);Child(6).Caption=(mPage+1)+" / "+pages;Child(7).Caption=mChosen==null?mTarget.FullName:mChosen.Name;Child(6).IgnoreMouse=true;Child(7).IgnoreMouse=true;
   if(mViewer!=null)mViewer.Show(mTarget.SimDescription,mPreview);
  }
  protected override bool OnEnd(uint id){if(id==Base+1){if(mPreview==null||mSaved&&mChosen==null)return false;if(!mSaved)mChosen=SaveLook();mAccepted=true;}else mAccepted=false;return base.OnEnd(id);}
  public override void Dispose(){try{if(mViewer!=null)mViewer.Dispose();ClearImages();foreach(SimOutfit outfit in mLibraryPreviews.Values)outfit.Uncache();mLibraryPreviews.Clear();if(mPreview!=null){mPreview.Uncache();mPreview=null;}}finally{base.Dispose();}}
  public static BusinessUniformData Show(Sim actor,Sim target,BusinessData b,StaffData employee)
  {if(!ModalDialog.EnableModalDialogs||!target.SimDescription.IsHuman||target.SimDescription.IsEP11Bot||target.SimDescription.IsUsingMaternityOutfits)return null;int generation=Bootstrap.Generation;
   using(BusinessUniformDialog dialog=new BusinessUniformDialog(target,b,employee)){dialog.StartModal();BusinessData current;StaffData staff;if(!dialog.mAccepted||!Bootstrap.Ready||generation!=Bootstrap.Generation||!EmployeeManagement.Context(actor,target,out current,out staff)||current!=b||staff!=employee)return null;BusinessSession session=Market.Session(b,false);if(session!=null&&(session.CheckoutReserved(employee.SimId)||RestaurantFlow.ReservedWorker(employee.SimId)))return null;b.Uniforms=dialog.mLibrary;b.UniformSerial=dialog.mSerial;return dialog.mChosen;}
  }
 }
}
