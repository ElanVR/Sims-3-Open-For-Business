using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Original TS2 mirror artwork, with installed TS3 parts and the accepted local viewer.
 internal sealed class SalonAppearanceDialog:ModalDialog
 {
  private const uint Base=0xd0fbc000;
  private readonly Sim Customer;private readonly int Generation=Bootstrap.Generation;
  private readonly SimDescription ColorsSource;private readonly SalonAppearance.Colors OriginalColors;
  private readonly List<ClothingGarment> Look=new List<ClothingGarment>();
  private readonly Dictionary<BodyTypes,List<ClothingGarment>> Catalogs=new Dictionary<BodyTypes,List<ClothingGarment>>();
  private readonly List<UIImage> Images=new List<UIImage>();private readonly List<Window> Pictures=new List<Window>();
  private SalonAppearance.Selection Result;private ClothingSimPreview Viewer;private SimOutfit Preview;private int Tab,Sub,Page,Dye=-1;private bool Accepted,Cancelled,Failed,Drawing,Disposed;
  private static readonly BodyTypes[][] Bodies={new[]{BodyTypes.Hair},new[]{BodyTypes.Blush,BodyTypes.EyeLiner,BodyTypes.EyeShadow,BodyTypes.Lipstick,BodyTypes.Mascara},new[]{BodyTypes.Glasses},new[]{BodyTypes.CostumeMakeup},new[]{BodyTypes.Eyebrows},new[]{BodyTypes.BodyHairUpperChest,BodyTypes.BodyHairStomach,BodyTypes.BodyHairLowerBack,BodyTypes.BodyHairUpperBack,BodyTypes.BodyHairFullBack,BodyTypes.BodyHairForearms,BodyTypes.BodyHairCalves,BodyTypes.BodyHairFeet},new[]{BodyTypes.Beard}};
  private static string[] Names { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Peinado y color"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Maquillaje"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gafas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Maquillaje de fantasía"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cejas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vello corporal"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Barba y bigote")}; } }
  private static string[] Detail { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Colorete"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Delineador"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sombra de ojos"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Labios"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Máscara de pestañas")}; } }
  private static readonly uint[] Dyes={0xff191616,0xff563223,0xffd5b367,0xff8d3b25,0xffb3b3b3};
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&SalonAppearance.Eligible(Customer);}}
  private BodyTypes Body{get{return Bodies[Tab][Sub];}}
  private List<ClothingGarment> Rows{get{List<ClothingGarment> rows;if(!Catalogs.TryGetValue(Body,out rows)){rows=EmployeeUniforms.Catalog(Customer.SimDescription,ClothingCategory.Everyday,Body);Catalogs.Add(Body,rows);}return rows;}}
  private SalonAppearanceDialog(Sim customer):base("Elanvr.OpenForBusiness.SalonAppearance",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Customer=customer;OriginalColors=new SalonAppearance.Colors(customer.SimDescription);ColorsSource=new SimDescription(customer.CurrentOutfit);OriginalColors.Apply(ColorsSource);
   foreach(CASPart part in customer.CurrentOutfit.Parts)if(SalonAppearance.IsAppearancePart(part.BodyType))Look.Add(new ClothingGarment{Part=part.Key,Body=(int)part.BodyType,NativePreset=customer.CurrentOutfit.GetPartPreset(part.Key),AgeGenderSpecies=(uint)part.AgeGenderSpecies,Category=(int)ClothingCategory.Everyday});
   try{
    OFBLayoutLocalization.Prepare(mModalDialogWindow,"Elanvr.OpenForBusiness.SalonAppearance");
    if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar Cambiar apariencia.");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
    mModalDialogWindow.Area=OFBUIScale.Center(658,523,0);
    Viewer=new ClothingSimPreview(Child(0x50),Child(0x58));Viewer.Camera(1);
    foreach(uint id in new uint[]{0x700,0x702,0x701,0x50,0x58,8,6,7,0x30,0x31,3,4,1,2})if(Child(id)!=null)Child(id).MoveToFront();
    Hook(1,delegate{EndDialog(Base+1);});Hook(2,delegate{EndDialog(Base+2);});
    Hook(3,delegate{if(Page>0){Page--;Draw();}});Hook(4,delegate{if((Page+1)*12<Rows.Count){Page++;Draw();}});
    Hook(0x30,delegate{if(Bodies[Tab].Length>1){Sub=(Sub+1)%Bodies[Tab].Length;Page=0;Draw();}});
    Hook(0x31,delegate{for(int n=Look.Count-1;n>=0;n--)if(Look[n].Body==(int)Body)Look.RemoveAt(n);Rebuild();Draw();});
    for(uint n=0;n<7;n++){int tab=(int)n;Hook(0x40+n,delegate{Tab=tab;Sub=Page=0;Draw();});Child(0x40+n).MoveToFront();Child(0x40+n).TooltipText=Names[n];}
    for(uint n=0;n<5;n++){int dye=(int)n;Hook(0x80+n,delegate{Dye=dye;Rebuild();Draw();});Child(0x80+n).MoveToFront();Child(0x90+n).MoveToFront();Child(0x90+n).IgnoreMouse=true;}
    for(uint n=0;n<12;n++){int tile=(int)n;Hook(0x100+n,delegate{Select(Page*12+tile);});Child(0x100+n).MoveToFront();Child(0x120+n).MoveToFront();}
    Hook(0x70,delegate{Viewer.Camera(1);});Hook(0x71,delegate{Viewer.Camera(0);});Child(0x70).MoveToFront();Child(0x71).MoveToFront();
    Child(0x30).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiar zona de maquillaje o vello corporal");Child(0x31).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar la parte de apariencia de esta categoría");Child(0x70).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ver rostro");Child(0x71).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ver cuerpo entero");
    UiFontGuard.Prepare(mModalDialogWindow);Rebuild();Draw();
   }catch{Dispose();throw;}
  }
  private WindowBase Child(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Button(id);if(b!=null)b.Click+=delegate(WindowBase sender,UIButtonClickEventArgs e){e.Handled=true;if(!Current){EndDialog(Base+2);return;}try{action();}catch(ResetException){throw;}catch(Exception ex){Failed=true;Bootstrap.Trace("SALON_EDITOR_ERROR; "+ex);Bootstrap.Error("Salon editor",ex);EndDialog(Base+2);}};}
  private void Select(int index){if(index<0||index>=Rows.Count)return;ClothingGarment chosen=Rows[index];ClothingCollection.LoadDesign(chosen);for(int n=Look.Count-1;n>=0;n--)if(Look[n].Body==chosen.Body)Look.RemoveAt(n);Look.Add(chosen.Copy());Rebuild();Draw();}
  private void Rebuild()
  {
   if(Preview!=null){Viewer.Retire(Preview);Preview=null;}OriginalColors.Apply(ColorsSource);
   if(Dye>=0){GeneticColor[] hair=ColorsSource.HairColors;for(int n=0;n<hair.Length;n++){hair[n]=new GeneticColor(hair[n]);hair[n].Dye=new Color(Dyes[Dye]);hair[n].UseDye=true;}ColorsSource.HairColors=hair;}
   using(SimBuilder builder=new SimBuilder()){
    builder.UseCompression=true;OutfitUtils.SetOutfit(builder,Customer.CurrentOutfit,Customer.SimDescription,ulong.MaxValue,false);
    List<BodyTypes> remove=new List<BodyTypes>();foreach(CASPart p in builder.Parts)if(SalonAppearance.IsAppearancePart(p.BodyType))remove.Add(p.BodyType);builder.RemoveParts(remove.ToArray());
    foreach(ClothingGarment garment in Look){CASPart part=new CASPart(garment.Part);if(!builder.AddPart(part))throw new InvalidOperationException("No se pudo previsualizar la apariencia.");ClothingCollection.ApplyDesign(builder,part,garment);OutfitUtils.AdjustPresetForHairColor(builder,part,ColorsSource);}
    builder.MorphSpecial=Customer.CurrentOutfit.MorphWeightD;Preview=new SimOutfit(builder.CacheOutfit(ClothingCollection.CacheName("SalonModal",Customer.SimDescription)));
    if(!Preview.IsValid)throw new InvalidOperationException("La vista previa de apariencia no es válida.");
   }
   Viewer.Show(Customer.SimDescription,Preview);
  }
  private void ClearImages(){foreach(Window w in Pictures){ImageDrawable d=w.Drawable as ImageDrawable;if(d!=null)d.Image=null;}Pictures.Clear();foreach(UIImage image in Images)image.Dispose();Images.Clear();}
  private void Picture(uint id,ThumbnailKey key){Window w=Child(id)as Window;ImageDrawable d=w==null?null:w.Drawable as ImageDrawable;if(d==null)return;UIImage image=UIUtils.GetUIImageFromThumbnailKey(key);if(image==null)return;d.Image=image;Images.Add(image);Pictures.Add(w);w.IgnoreMouse=true;w.Invalidate();}
  private void Draw()
  {
   if(Drawing)return;Drawing=true;try{ClearImages();int count=Rows.Count,pages=Math.Max(1,(count+11)/12);Page=Math.Max(0,Math.Min(Page,pages-1));
    for(uint n=0;n<7;n++)Button(0x40+n).Selected=Tab==n;
    for(uint n=0;n<5;n++){Button(0x80+n).Visible=Tab==0;Child(0x90+n).Visible=Tab==0;Button(0x80+n).Selected=Dye==n;}
    Button(0x30).Visible=Bodies[Tab].Length>1;Button(0x30).Caption=Tab==1?Detail[Sub]:global::Elanvr.OpenForBusiness.OFBLocalization.Text("Zona {0}",(Sub+1));Button(0x31).Caption=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar");
    for(uint n=0;n<12;n++){int index=Page*12+(int)n;Button(0x100+n).Visible=index<count;Child(0x120+n).Visible=index<count;if(index>=count)continue;ClothingGarment g=Rows[index];bool chosen=false;foreach(ClothingGarment p in Look)if(p.Part==g.Part&&p.PresetIndex==g.PresetIndex)chosen=true;Button(0x100+n).Selected=chosen;Picture(0x120+n,new ThumbnailKey(g.Part,(int)g.PresetIndex,(uint)g.Body,(uint)Customer.SimDescription.AgeGenderSpecies,ThumbnailSize.Large));}
    Button(3).Enabled=Page>0;Button(4).Enabled=Page+1<pages;Button(1).Enabled=Preview!=null&&Preview.IsValid;Child(6).Caption=(Page+1)+" / "+pages;Child(7).Caption=Names[Tab]+(count==0?global::Elanvr.OpenForBusiness.OFBLocalization.Text(" — Sin opciones compatibles"):"");Child(6).IgnoreMouse=Child(7).IgnoreMouse=true;
   }finally{Drawing=false;}
  }
  protected override bool OnEnd(uint id){Cancelled=id==Base+2&&Current&&!Failed;Accepted=id==Base+1&&Current&&!Failed&&Preview!=null&&Preview.IsValid;if(Accepted){SimOutfit copy=SalonAppearance.Copy(Preview,Customer.SimDescription,"ModalSelected");if(copy==null)return false;Result=new SalonAppearance.Selection(copy,new SalonAppearance.Colors(ColorsSource));}return base.OnEnd(id);}
  public override void Dispose(){if(Disposed)return;Disposed=true;try{ClearImages();if(Preview!=null){if(Viewer!=null)Viewer.Retire(Preview);else Preview.Uncache();Preview=null;}if(Viewer!=null){Viewer.Dispose();Viewer=null;}if(ColorsSource!=null){ColorsSource.ClearOutfits(false);ColorsSource.Dispose(false);}}finally{base.Dispose();}}
  internal static SalonAppearance.Selection Show(Sim customer)
  {bool cancelled;return Show(customer,out cancelled);}
  internal static SalonAppearance.Selection Show(Sim customer,out bool cancelled)
  {
   cancelled=false;
   if(!EnableModalDialogs||!SalonAppearance.Eligible(customer))return null;
   using(SalonAppearanceDialog dialog=new SalonAppearanceDialog(customer)){dialog.StartModal();SalonAppearance.Selection result=dialog.Result;dialog.Result=null;cancelled=dialog.Cancelled&&dialog.Current&&!dialog.Failed;if(!dialog.Accepted||!dialog.Current){if(result!=null)result.Dispose();return null;}return result;}
  }
 }
}
