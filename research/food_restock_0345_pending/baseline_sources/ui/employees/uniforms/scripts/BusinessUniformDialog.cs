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
  private const uint Base=0xd0fba000;
  private readonly Sim mTarget;private readonly BusinessData mBusiness;private readonly StaffData mEmployee;
  private readonly List<BusinessUniformData> mLibrary;private readonly Dictionary<int,List<ClothingGarment>> mCatalog=new Dictionary<int,List<ClothingGarment>>();
  private readonly List<UIImage> mImages=new List<UIImage>();private readonly List<Window> mWindows=new List<Window>();
  private readonly Dictionary<ulong,SimOutfit> mLibraryPreviews=new Dictionary<ulong,SimOutfit>();
  private List<ClothingGarment> mLook;private SimOutfit mPreview;private BusinessUniformData mChosen;private ClothingSimPreview mViewer;
  private int mCategory=1,mBody=2,mPage,mHighlight=-1,mCamera;private bool mSaved,mAccepted,mDrawing;private ulong mSerial;
  private static readonly BodyTypes[] Bodies={BodyTypes.UpperBody,BodyTypes.LowerBody,BodyTypes.FullBody,BodyTypes.Shoes};
  private static readonly ClothingCategory[] Categories={ClothingCategory.Everyday,ClothingCategory.Everyday,ClothingCategory.Formal,ClothingCategory.Underwear,ClothingCategory.Sleep,ClothingCategory.Swim,ClothingCategory.Athletic};
  private BusinessUniformDialog(Sim target,BusinessData b,StaffData e):base("Elanvr.OpenForBusiness.Uniform",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   mTarget=target;mBusiness=b;mEmployee=e;mLibrary=new List<BusinessUniformData>(EmployeeUniforms.Library(b));mSerial=b.UniformSerial;foreach(BusinessUniformData u in mLibrary)mSerial=Math.Max(mSerial,u.Id);
   SimOutfit initial=EmployeeUniforms.Basis(target.SimDescription,e);if(e.HasUniform&&e.BusinessUniformId==0)initial=target.SimDescription.GetOutfit((OutfitCategories)e.UniformCategory,e.UniformIndex)??initial;mLook=EmployeeUniforms.Extract(target.SimDescription,initial);
   foreach(BusinessUniformData u in mLibrary)if(u.Id==e.BusinessUniformId&&EmployeeUniforms.Compatible(target.SimDescription,u)){mLook=EmployeeUniforms.Copy(u.Parts);mChosen=u;break;}
   try{
    OFBLayoutLocalization.Prepare(mModalDialogWindow,"Elanvr.OpenForBusiness.Uniform");
    if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar la ventana de uniformes.");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
    mModalDialogWindow.Area=OFBUIScale.Center(765,615,0);
    mViewer=new ClothingSimPreview(Child(0x50),Child(0x58));
    // Native LAYO child order differs from construction order. Establish every
    // layer explicitly, as in the existing clothing dialogs.
    foreach(uint id in new uint[]{0x700,0x702,0x701,0x50,8,6,7,0x30,0x31,0x32,0x33,0x40,0x41,0x42,0x43,0x44,0x45,0x46,0x20,0x21,0x22,3,4,0x70,0x71,0x72,0x73,0x60,1,2}){WindowBase child=Child(id);if(child!=null)child.MoveToFront();}
    for(uint n=0;n<9;n++){Child(0x100+n).MoveToFront();Child(0x120+n).MoveToFront();}
    Hook(1,delegate{EndDialog(Base+1);});Hook(2,delegate{EndDialog(Base+2);});Hook(3,delegate{if(mPage>0){mPage--;Draw();}});Hook(4,delegate{if((mPage+1)*9<Count){mPage++;Draw();}});
    Hook(0x30,delegate{mSaved=false;mPage=0;mHighlight=-1;Draw();});Hook(0x31,delegate{mSaved=true;mPage=0;mHighlight=-1;Draw();});Hook(0x32,Add);Hook(0x33,Delete);
    for(uint n=0;n<7;n++){int tab=(int)n;Hook(0x40+n,delegate{mCategory=tab;mPage=0;mHighlight=-1;Draw();});}
    for(uint n=0;n<3;n++){int body=(int)n;Hook(0x20+n,delegate{mBody=body==1&&mBody==1?3:body;mPage=0;mHighlight=-1;Draw();});}
    for(uint n=0;n<9;n++){int tile=(int)n;Hook(0x100+n,delegate{Select(mPage*9+tile);});}
    Hook(0x70,delegate{mCamera=1;mViewer.Camera(mCamera);});Hook(0x71,delegate{mCamera=0;mViewer.Camera(mCamera);});Hook(0x72,delegate{mCamera=mCamera==2?0:2;mViewer.Camera(mCamera);});Hook(0x73,delegate{mCamera=mCamera==2?0:2;mViewer.Camera(mCamera);});
    Slider slider=Child(0x60)as Slider;if(slider!=null)slider.SliderValueChange+=delegate(WindowBase sender,UIValueChangedEventArgs args){if(!mDrawing){mPage=slider.Value;Draw();}};
    Tip(0x30,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Crear un uniforme"));Tip(0x31,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Uniformes guardados del negocio"));Tip(0x32,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Guardar este conjunto en la biblioteca del negocio"));Tip(0x33,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Eliminar el uniforme seleccionado; los uniformes asignados se conservan"));
    string[] tabs={global::Elanvr.OpenForBusiness.OFBLocalization.Text("Peinados y sombreros"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Diario"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Formal"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ropa interior"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pijama"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bañador"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Deportivo")};for(uint n=0;n<7;n++)Tip(0x40+n,tabs[n]);Tip(0x20,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Parte superior"));Tip(0x21,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Parte inferior; pulsa otra vez para ver calzado"));Tip(0x22,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Conjunto completo"));Tip(1,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar uniforme"));Tip(2,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar"));Tip(3,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Página anterior"));Tip(4,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Página siguiente"));Tip(0x70,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vista de detalle"));Tip(0x71,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vista de cuerpo entero"));Tip(0x72,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vista lateral / frontal"));Tip(0x73,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vista lateral / frontal"));
    UiFontGuard.Prepare(mModalDialogWindow);Rebuild();Draw();
   }catch{Dispose();throw;}
  }
  private WindowBase Child(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}
  private void Tip(uint id,string text){WindowBase w=Child(id);if(w!=null)w.TooltipText=text;}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Button(id);if(b!=null)b.Click+=delegate(WindowBase sender,UIButtonClickEventArgs e){e.Handled=true;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Business uniform UI",ex);EndDialog(Base+2);}};}
  private List<ClothingGarment> Rows{get{int key=mCategory*4+mBody;List<ClothingGarment> result;if(!mCatalog.TryGetValue(key,out result)){result=EmployeeUniforms.Catalog(mTarget.SimDescription,Categories[mCategory],mCategory==0?BodyTypes.Hair:Bodies[mBody]);mCatalog.Add(key,result);}return result;}}
  private List<BusinessUniformData> Saved{get{List<BusinessUniformData> result=new List<BusinessUniformData>();foreach(BusinessUniformData u in mLibrary)if(EmployeeUniforms.Compatible(mTarget.SimDescription,u))result.Add(u);return result;}}
  private int Count{get{return mSaved?Saved.Count:Rows.Count;}}
  private void Rebuild(){if(mPreview!=null){if(mViewer!=null)mViewer.Retire(mPreview);else mPreview.Uncache();mPreview=null;}mPreview=EmployeeUniforms.Compose(mTarget.SimDescription,mEmployee,mLook);}
  private void Select(int index)
  {if(index<0||index>=Count)return;mHighlight=index;if(mSaved){mChosen=Saved[index];mLook=EmployeeUniforms.Copy(mChosen.Parts);}else{ClothingGarment g=Rows[index];ClothingCollection.LoadDesign(g);mChosen=null;for(int n=mLook.Count-1;n>=0;n--)if(mLook[n].Body==g.Body||g.Body==(int)BodyTypes.FullBody&&(mLook[n].Body==(int)BodyTypes.UpperBody||mLook[n].Body==(int)BodyTypes.LowerBody)||(g.Body==(int)BodyTypes.UpperBody||g.Body==(int)BodyTypes.LowerBody)&&mLook[n].Body==(int)BodyTypes.FullBody)mLook.RemoveAt(n);mLook.Add(g.Copy());
    // Selecting one half of a two-piece outfit must still give a complete preview.
    bool top=false,bottom=false;foreach(ClothingGarment part in mLook){top|=part.Body==(int)BodyTypes.UpperBody;bottom|=part.Body==(int)BodyTypes.LowerBody;}if(top!=bottom){List<ClothingGarment> complement=EmployeeUniforms.Catalog(mTarget.SimDescription,Categories[mCategory],top?BodyTypes.LowerBody:BodyTypes.UpperBody);if(complement.Count>0){ClothingCollection.LoadDesign(complement[0]);mLook.Add(complement[0].Copy());}}
   }Rebuild();Draw();}
  private BusinessUniformData SaveLook()
  {foreach(BusinessUniformData u in mLibrary)if(EmployeeUniforms.Same(u.Parts,mLook))return u;BusinessUniformData added=new BusinessUniformData{Id=++mSerial,Name="Uniforme "+mSerial,AgeGenderSpecies=(uint)mTarget.SimDescription.AgeGenderSpecies,Parts=EmployeeUniforms.Copy(mLook)};mLibrary.Add(added);return added;}
  private void Add(){if(mPreview==null)return;mChosen=SaveLook();mSaved=true;mPage=Saved.IndexOf(mChosen)/9;mHighlight=Saved.IndexOf(mChosen);Draw();}
  private void Delete(){if(mChosen==null||EmployeeUniforms.InUse(mBusiness,mChosen.Id))return;mLibrary.Remove(mChosen);mChosen=null;mHighlight=-1;Draw();}
  private void ClearImages(){for(int n=0;n<mWindows.Count;n++){ImageDrawable draw=mWindows[n].Drawable as ImageDrawable;if(draw!=null)draw.Image=null;}mWindows.Clear();foreach(UIImage image in mImages)image.Dispose();mImages.Clear();}
  private void Picture(uint id,ThumbnailKey key){Window w=Child(id)as Window;ImageDrawable draw=w==null?null:w.Drawable as ImageDrawable;if(draw==null)return;UIImage image=UIUtils.GetUIImageFromThumbnailKey(key);if(image==null)return;draw.Image=image;mImages.Add(image);mWindows.Add(w);w.IgnoreMouse=true;w.Invalidate();}
  private void Draw(){if(mDrawing)return;mDrawing=true;try{DrawBody();}finally{mDrawing=false;}}
  private void DrawBody()
  {
   ClearImages();List<ulong> keep=new List<ulong>();if(mSaved){List<BusinessUniformData> saved=Saved;for(int i=mPage*9;i<Math.Min(saved.Count,(mPage+1)*9);i++)keep.Add(saved[i].Id);}foreach(ulong id in new List<ulong>(mLibraryPreviews.Keys))if(!keep.Contains(id)){mLibraryPreviews[id].Uncache();mLibraryPreviews.Remove(id);}int count=Count,pages=Math.Max(1,(count+8)/9);mPage=Math.Max(0,Math.Min(mPage,pages-1));
   Button(0x30).Selected=!mSaved;Button(0x31).Selected=mSaved;Button(0x32).Visible=!mSaved;Button(0x32).Enabled=mPreview!=null;Button(0x33).Visible=mSaved;Button(0x33).Enabled=mChosen!=null&&!EmployeeUniforms.InUse(mBusiness,mChosen.Id);
   for(uint n=0;n<7;n++){Button(0x40+n).Visible=!mSaved;Button(0x40+n).Selected=mCategory==n;}for(uint n=0;n<3;n++){Button(0x20+n).Visible=!mSaved&&mCategory!=0;Button(0x20+n).Selected=mBody==n||n==1&&mBody==3;}
   for(uint n=0;n<9;n++){int index=mPage*9+(int)n;Button(0x100+n).Visible=index<count;Child(0x120+n).Visible=index<count;if(index>=count)continue;Button(0x100+n).Selected=index==mHighlight;
    if(mSaved){BusinessUniformData u=Saved[index];SimOutfit thumbnail;if(!mLibraryPreviews.TryGetValue(u.Id,out thumbnail)){thumbnail=EmployeeUniforms.Compose(mTarget.SimDescription,mEmployee,u.Parts);if(thumbnail!=null)mLibraryPreviews.Add(u.Id,thumbnail);}if(thumbnail!=null)Picture(0x120+n,new ThumbnailKey(thumbnail,-4,ThumbnailSize.Large,ThumbnailCamera.Body,(uint)mTarget.SimDescription.AgeGenderSpecies));Tip(0x100+n,u.Name);}
    else{ClothingGarment g=Rows[index];bool selected=false;foreach(ClothingGarment part in mLook)if(part.Part==g.Part&&part.PresetIndex==g.PresetIndex)selected=true;Button(0x100+n).Selected=selected;Picture(0x120+n,new ThumbnailKey(g.Part,(int)g.PresetIndex,(uint)g.Body,(uint)mTarget.SimDescription.AgeGenderSpecies,ThumbnailSize.Large));}
   }
   Button(3).Enabled=mPage>0;Button(4).Enabled=mPage+1<pages;Slider slider=Child(0x60)as Slider;if(slider!=null){slider.MaxValue=Math.Max(1,pages-1);slider.Value=mPage;slider.Enabled=pages>1;}Button(1).Enabled=mPreview!=null&&(!mSaved||mChosen!=null);Child(6).Caption=(mPage+1)+" / "+pages;Child(7).Caption=mChosen==null?mTarget.FullName:mChosen.Name;Child(6).IgnoreMouse=true;Child(7).IgnoreMouse=true;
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
