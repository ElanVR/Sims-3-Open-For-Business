using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Metadata;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;
using Sims3.UI.CAS;
namespace Elanvr.OpenForBusiness
{
 // 0.40.0 (user 20/12/2026: "adapta la ui que ya tenemos para que sea capaz de hacer todo lo que se puede hacer en el CAS de
 // mascotas y quita las funcionalidades que no tengan equivalente directo en ts3"): the purchase window drives PetDesigner,
 // which edits the animal on one SimBuilder the way CASLogic does. Layout: tools/build_pet_cas_ui_0400.py (same name and
 // frame as 0.38.5, native CAS pet controls without CAS frames). Pages: breed, coat (coats / colours, fur shape, advanced:
 // layers, blends, coats), shape (presets, eyes, nose, advanced sliders), accessories (collars + Create a Style),
 // personality (traits, voice, biography). Removed: zodiac, TS2 personality axes, fixed palette, TS2 fur glyphs, tails,
 // "Create a dog / cat" tile. Design: docs/MASCOTAS_CAS_COMPLETO_0_40_0.md.
 public sealed class PetSelectionDialog:ModalDialog
 {
  private const uint Base=0xd0fce000,Twin=0x1000;
  private static readonly uint[] Twins={0x32,0x33,0x39,0x90,0x300,0x301,0x302,0x303,0x304,0x305};
  private static readonly string[] Headings={"Ui/Caption/CAS/CAP:Breed","Ui/Tooltip/CAS/CAP:Coat","Ui/Tooltip/CAS/CAP:Shape","Ui/Caption/CAS/CAP:Accessories","Ui/Caption/CAS:Character"};
  private static readonly string[] SectionKeys={"Ui/Tooltip/CAS/CAP/FBDBasic:FaceBody","Ui/Tooltip/CAS/CAP/FBDBasic:Body","Ui/Tooltip/CAS/CAP/FBDBasic:Face","Ui/Tooltip/CAS/CAP/FBDBasic:Eyes","Ui/Tooltip/CAS/CAP/FBDBasic:Snout","Ui/Tooltip/CAS/CAP/FBDBasic:Ears"};
  private static readonly string[] SectionTitles={"Ui/Caption/CAS/CAP/FaceBody:Title","Ui/Caption/CAS/CAP/Body:Title","Ui/Caption/CAS/CAP/Face:Title","Ui/Caption/CAS/Physical:Eyes","Ui/Caption/CAS/CAP/Nose:Title","Ui/Caption/CAS/CAP/Ears:Title"};
  private static readonly FacialBlend.PresetFacialRegions[] SectionRegions={FacialBlend.PresetFacialRegions.PetFullBody,FacialBlend.PresetFacialRegions.PetBody,FacialBlend.PresetFacialRegions.PetHead,FacialBlend.PresetFacialRegions.PetEyes,FacialBlend.PresetFacialRegions.PetSnout,FacialBlend.PresetFacialRegions.PetEars};
  // CAPFBDAdvanced region buttons (their control ids are the FacialBlendRegions values) and the region opened from each section.
  private static readonly uint[] SliderRegions={0x20,0x80,0x1,0x4,0x8,0x10,0x2,0x400,0x200};
  private static readonly string[] SliderRegionKeys={"Ears","Eyes","Cheek","Jaw","Muzzle","Nose","Head","Legs","Body"};
  private static readonly int[] SectionSliderRegion={8,8,6,1,4,0};
  private static readonly eCASPeltLayerRegionFlags[] PeltRegions={eCASPeltLayerRegionFlags.PeltRegionHead,eCASPeltLayerRegionFlags.PeltRegionChest,eCASPeltLayerRegionFlags.PeltRegionBelly,eCASPeltLayerRegionFlags.PeltRegionBack,eCASPeltLayerRegionFlags.PeltRegionTail,eCASPeltLayerRegionFlags.PeltRegionLeftFrontLeg,eCASPeltLayerRegionFlags.PeltRegionRightFrontLeg,eCASPeltLayerRegionFlags.PeltRegionLeftBackLeg,eCASPeltLayerRegionFlags.PeltRegionRightBackLeg,eCASPeltLayerRegionFlags.PeltRegionFullBody};
  private static readonly string[] PeltRegionKeys={"Head","Chest","Belly","Back","Tail","LFLeg","RFLeg","LBLeg","RBLeg","FullBody"};
  private const BodyTypes Collar=(BodyTypes)51;
  // Marking map: the pelt limits inside the plate 0x266 (CAPCCMAdvanced PeltLimits, square).
  private const float MapX=6f,MapY=4f,MapSize=110f;
  private sealed class EyePreset{internal CASPart Part;internal uint Id;internal string Preset;}
  private readonly Dictionary<uint,WindowBase> Controls=new Dictionary<uint,WindowBase>();
  private readonly List<UIImage> TraitImages=new List<UIImage>();
  private PetDesigner D=new PetDesigner();private ClothingSimPreview Viewer;
  private int Step,CoatView,AdvMode,RegionIndex,Section,SliderRegion;private bool ShapeAdvanced,BrowseRegions,NewLayer,FilterCoats,FilterColors,FilterMarks,FilterAdvCoats;
  private CASPart Layer;private bool HasLayer;
  private bool Closed,Accepted,Busy,Drawing,Framed,PreviewClosed;private PetOwnershipData Selected;
  private readonly int Price;private readonly string HouseholdName;private readonly CASAgeGenderFlags DisplaySpecies;
  private string BreedPaint,CoatPaint,ColorPaint,FurPaint,LayerPaint,LayerColorPaint,MarkPaint,BlendPaint,AdvCoatPaint,PresetPaint,EyePaint,SliderPaint,CollarPaint,TraitPaint;
  public static string LastBreedOutfit,LastBreedName;
  private PetSelectionDialog(Sim buyer,PetShopDisplay display,int price):base("Elanvr.OpenForBusiness.PetShop.NativeSelect",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Price=price;DisplaySpecies=display.Species;HouseholdName=buyer!=null&&buyer.SimDescription!=null?buyer.SimDescription.LastName:"";
   try{
    if(mModalDialogWindow==null)throw new InvalidOperationException("Pet purchase layout unavailable.");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
    mModalDialogWindow.Area=OFBUIScale.Center(900,640,0);
    Viewer=new ClothingSimPreview(Child(0x50),Child(0x58));D.Retire=Viewer.Retire;
    foreach(uint box in new uint[]{0x90,Twin+0x90})HookTabs(Child(box));
    Hook(1,Accept);Hook(2,OnTriggerCancel);
    Grid(0x100,delegate(object tag){PetBreed b=tag as PetBreed;if(b!=null&&!Busy&&(D.Breed==null||D.Breed.OutfitName!=b.OutfitName))Reload(D.Species,D.Age,D.Gender,b,false);Draw();});
    Hook(0x20,delegate{SetSpecies(CASAgeGenderFlags.Dog);});Hook(0x21,delegate{SetSpecies(CASAgeGenderFlags.LittleDog);});Hook(0x22,delegate{SetSpecies(CASAgeGenderFlags.Cat);});
    Hook(0x30,delegate{Reload(D.Species,D.Age,CASAgeGenderFlags.Male,D.Breed,true);});Hook(0x31,delegate{Reload(D.Species,D.Age,CASAgeGenderFlags.Female,D.Breed,true);});
    // 0.40.1 puppy / kitten: a new young animal of the breed (an adult outfit does not fit the young body); adult <-> elder keep the design.
    Hook(0x39,delegate{if(D.Age==CASAgeGenderFlags.Child)return;Reload(D.Species,CASAgeGenderFlags.Child,D.Gender,D.Breed,false);});
    Hook(0x32,delegate{Reload(D.Species,CASAgeGenderFlags.Adult,D.Gender,D.Breed,D.Age!=CASAgeGenderFlags.Child);});Hook(0x33,delegate{Reload(D.Species,CASAgeGenderFlags.Elder,D.Gender,D.Breed,D.Age!=CASAgeGenderFlags.Child);});
    Hook(0x70,delegate{Viewer.AdjustPetView(-.25f,0);});Hook(0x71,delegate{Viewer.AdjustPetView(.25f,0);});Hook(0x72,delegate{Viewer.AdjustPetView(0,-.1f);});Hook(0x73,delegate{Viewer.AdjustPetView(0,.1f);});
    Hook(0x34,delegate{Edit(delegate{D.Undo();SyncIdentity();});});Hook(0x35,delegate{Edit(delegate{D.Redo();SyncIdentity();});});
    Hook(0x36,delegate{Edit(delegate{string key=D.RandomizeAll();PetBreed b=null;foreach(PetBreed x in PetOwnership.Breeds(D.Species))if(x.OutfitName==key)b=x;D.Breed=b;});});
    Hook(0x37,delegate{Edit(D.RandomizeShape);});Hook(0x38,delegate{Edit(D.RandomizeCoat);});
    Hook(0x47,delegate{string keep=D.Last;D.RandomName();D.Last=keep;SetText(0x40,D.First);D.Record();});
    TextEdit first=Child(0x40)as TextEdit,last=Child(0x41)as TextEdit;
    foreach(TextEdit t in new TextEdit[]{first,last}){t.MaxTextLength=32;t.AcceptsReturn=false;}
    first.TextChange+=delegate(WindowBase w,UITextChangeEventArgs e){if(Closed||Drawing)return;D.First=first.Caption==null?"":first.Caption.Trim();Placeholders();Enabled(1,CanAccept);};
    last.TextChange+=delegate(WindowBase w,UITextChangeEventArgs e){if(Closed||Drawing)return;D.Last=last.Caption==null?"":last.Caption.Trim();Placeholders();};
    // coat page
    Hook(0x200,delegate{CoatView=0;Draw();});Hook(0x201,delegate{CoatView=1;Draw();});Hook(0x218,delegate{CoatView=2;Draw();});Hook(0x221,delegate{CoatView=2;AdvMode=1;Draw();});Hook(0x233,delegate{CoatView=0;Draw();});
    Hook(0x211,delegate{FilterCoats=!FilterCoats;CoatPaint=null;Draw();});Hook(0x214,delegate{if(D.SaveCoat()){CoatPaint=AdvCoatPaint=null;Draw();}});Hook(0x213,ShareCoat);Hook(0x212,delegate{DeleteCoat(0x210);});
    Hook(0x216,delegate{PickCoatColor();});Hook(0x217,delegate{DeleteColor(0x215);});
    Grid(0x210,delegate(object tag){SimOutfit o=tag as SimOutfit;if(o!=null)Edit(delegate{D.SetCoat(o,false);});});
    Grid(0x215,delegate(object tag){if(tag is ResourceKey){ResourceKey k=(ResourceKey)tag;Edit(delegate{D.BeginShift(D.CoatLayers());D.Shift(PetDesigner.ColorOf(k),true);});}});
    Grid(0x220,delegate(object tag){if(tag is ResourceKey){ResourceKey k=(ResourceKey)tag;Edit(delegate{D.SetFurShape(k);});}});
    for(uint n=0;n<3;n++){int mode=(int)n;Hook(0x230+n,delegate{AdvMode=mode;Draw();});}
    Grid(0x240,delegate(object tag){if(tag is CASPart){Layer=(CASPart)tag;HasLayer=true;NewLayer=false;Draw();}});
    Hook(0x241,delegate{NewLayer=true;BrowseRegions=false;MarkPaint=null;Draw();});
    Hook(0x242,delegate{if(LayerEditable)Edit(delegate{Layer=D.CopyLayer(Layer);});});
    Hook(0x243,delegate{if(LayerEditable)Edit(delegate{D.RemoveLayer(Layer);HasLayer=false;});});
    Hook(0x244,delegate{if(LayerEditable)Edit(delegate{Layer=D.MoveLayer(Layer,1);});});Hook(0x245,delegate{if(LayerEditable)Edit(delegate{Layer=D.MoveLayer(Layer,-1);});});
    Grid(0x246,delegate(object tag){if(tag is ResourceKey&&HasLayer){ResourceKey k=(ResourceKey)tag;CASPart part=Layer;Edit(delegate{D.SetLayerColor(part,0,PetDesigner.ColorOf(k),true);});}});
    Hook(0x247,delegate{PickLayerColors();});Hook(0x248,delegate{DeleteColor(0x246);});
    Hook(0x249,delegate{BrowseRegions=false;MarkPaint=null;Draw();});Hook(0x24a,delegate{BrowseRegions=true;MarkPaint=null;Draw();});Hook(0x24b,delegate{FilterMarks=!FilterMarks;MarkPaint=null;Draw();});
    for(uint n=0;n<10;n++){int region=(int)n;Hook(0x250+n,delegate{RegionIndex=region;MarkPaint=null;Draw();});}
    Grid(0x24c,delegate(object tag){if(tag is CASPart)AddMarking((CASPart)tag);});
    SliderHook(0x264,delegate(int v,bool final){if(LayerEditable||HasLayer){CASPart p=Layer;Change(delegate(bool f){D.SetOpacity(p,v/100f,f);},final);}});
    SliderHook(0x265,delegate(int v,bool final){if(HasLayer){CASPart p=Layer;Change(delegate(bool f){D.SetRotation(p,v,f);},final);}});
    SliderHook(0x271,delegate(int v,bool final){Change(delegate(bool f){D.SetFurTotal(v/100f*PetDesigner.MaxFurLength,f);},final);});
    SliderHook(0x273,delegate(int v,bool final){Change(delegate(bool f){D.SetFurMap(v,f);},final);});
    SliderHook(0x275,delegate(int v,bool final){Change(delegate(bool f){D.SetCurlSize(PetDesigner.MinCurlSize+v/100f*(PetDesigner.MaxCurlSize-PetDesigner.MinCurlSize),f);},final);});
    SliderHook(0x277,delegate(int v,bool final){Change(delegate(bool f){D.SetNumCurls(PetDesigner.MinCurls+v/100f*(PetDesigner.MaxCurls-PetDesigner.MinCurls),f);},final);});
    Grid(0x280,delegate(object tag){SimOutfit o=tag as SimOutfit;if(o!=null)Edit(delegate{D.SetCoat(o,false);});});
    Hook(0x281,delegate{FilterAdvCoats=!FilterAdvCoats;AdvCoatPaint=null;Draw();});Hook(0x282,delegate{DeleteCoat(0x280);});Hook(0x283,ShareCoat);Hook(0x284,delegate{if(D.SaveCoat()){CoatPaint=AdvCoatPaint=null;Draw();}});
    HookMap();
    // shape page
    for(uint n=0;n<6;n++){int section=(int)n;Hook(0x300+n,delegate{Section=section;ShapeAdvanced=false;PresetPaint=null;Draw();});}
    Grid(0x310,delegate(object tag){CompoundBlend c=tag as CompoundBlend;if(c!=null)Edit(delegate{D.ApplyPreset(c,1f);});});
    Hook(0x311,delegate{ShapeAdvanced=true;SliderRegion=SectionSliderRegion[Section];SliderPaint=null;Draw();});Hook(0x32b,delegate{ShapeAdvanced=false;Draw();});
    for(uint n=0;n<9;n++){int region=(int)n;Hook(0x320+n,delegate{SliderRegion=region;SliderPaint=null;Draw();});}
    Grid(0x312,delegate(object tag){EyePreset p=tag as EyePreset;if(p!=null)Edit(delegate{if(D.Worn(BodyTypes.EyeColor).Key!=p.Part.Key)D.SetPart(p.Part,p.Preset);else D.SetPreset(p.Part,p.Preset,true);});});
    Hook(0x313,PickEyeColors);Hook(0x314,DeleteEyePreset);
    SliderHook(0x315,delegate(int v,bool final){Change(delegate(bool f){D.SetNoseColor(v/100f,f);},final);});
    // accessories
    Grid(0x400,delegate(object tag){if(tag is CASPart){CASPart p=(CASPart)tag;Edit(delegate{D.SetPart(p,null);});}else Edit(delegate{D.RemoveParts(Collar);});});
    Hook(0x402,DesignCollar);
    // personality
    for(uint n=0;n<4;n++)Hook(n<3?0x500+n:0x503,PickTraits);
    Hook(0x505,delegate{D.SetTraits(D.RandomTraits());TraitPaint=null;Draw();});
    Hook(0x506,delegate{D.PlayVoice();});
    SliderHook(0x507,delegate(int v,bool final){if(final){D.SetPitch(v/100f);D.PlayVoice();}});
    TextEdit bio=Child(0x509)as TextEdit;if(bio!=null){bio.MaxTextLength=500;bio.TextChange+=delegate(WindowBase w,UITextChangeEventArgs e){if(!Closed&&!Drawing)D.Bio=bio.Caption??"";};}
    Texts();UiFontGuard.Prepare(mModalDialogWindow);
    CASAgeGenderFlags species=PetOwnership.SpeciesAllowed(display.PreferredSpecies)?display.PreferredSpecies:display.Species;PetBreed wanted=null;
    foreach(PetBreed b in PetOwnership.Breeds(species))if(b.OutfitName==display.BreedOutfitName)wanted=b;
    Gender0=display.DisplayGender==CASAgeGenderFlags.None?CASAgeGenderFlags.Male:display.DisplayGender;
    Reload(species,CASAgeGenderFlags.Adult,Gender0,wanted,false);
   }catch{Dispose();throw;}
  }
  private CASAgeGenderFlags Gender0;
  // ---------- controls
  private WindowBase Child(uint id){WindowBase w;if(Controls.TryGetValue(id,out w)&&w!=null&&!w.Disposed)return w;w=mModalDialogWindow==null?null:mModalDialogWindow.GetChildByID(Base+id,true);if(w==null)throw new InvalidOperationException("Missing pet purchase control 0x"+id.ToString("x"));Controls[id]=w;return w;}
  private WindowBase Maybe(uint id){try{return Child(id);}catch(InvalidOperationException){return null;}}
  private Button Btn(uint id){return Maybe(id)as Button;}
  private static string G(string key){string text;return StringTable.GetLocalizedString(key,out text)&&text!=null?text:string.Empty;}
  private void Set(uint id,string text){WindowBase w=Maybe(id);if(w!=null)w.Caption=text;}
  private void SetText(uint id,string text){bool d=Drawing;Drawing=true;try{Set(id,text??"");}finally{Drawing=d;}Placeholders();}
  private void Tip(uint id,string text){WindowBase w=Maybe(id);if(w!=null)w.TooltipText=text;w=Maybe(Twin+id);if(w!=null)w.TooltipText=text;}
  private bool IsTwin(uint id){foreach(uint t in Twins)if(t==id)return true;return false;}
  private void Visible(uint id,bool value)
  {
   WindowBase w=Maybe(id);if(!IsTwin(id)){if(w!=null)w.Visible=value;return;}
   bool cat=D.Species==CASAgeGenderFlags.Cat;WindowBase k=Maybe(Twin+id);if(w!=null)w.Visible=value&&!cat;if(k!=null)k.Visible=value&&cat;
  }
  private void Enabled(uint id,bool value){WindowBase w=Maybe(id);if(w!=null)w.Enabled=value;w=Maybe(Twin+id);if(w!=null)w.Enabled=value;}
  // Native radio icon buttons: an unchanged value is cycled so the button really redraws its selected art.
  private void Select(uint id,bool value){foreach(uint x in new uint[]{id,Twin+id}){Button b=Maybe(x)as Button;if(b==null)continue;if(b.Selected==value)b.Selected=!value;b.Selected=value;b.Invalidate();}}
  private void Hook(uint id,Sims3.Gameplay.Function action){HookOne(Btn(id),action);HookOne(Btn(Twin+id),action);}
  private void HookOne(Button button,Sims3.Gameplay.Function action){if(button!=null)button.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;if(Closed)return;try{action();Bootstrap.Defer(delegate{if(!Closed)Draw();});}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection",ex);OnTriggerCancel();}};}
  private delegate void SliderAction(int value,bool final);
  private void SliderHook(uint id,SliderAction action)
  {
   Slider slider=Maybe(id)as Slider;if(slider==null)return;
   slider.SliderValueChange+=delegate(WindowBase w,UIValueChangedEventArgs e){if(!Closed&&!Drawing&&!Busy)action(slider.Value,false);};
   slider.MouseUp+=delegate(WindowBase w,UIMouseEventArgs e){if(!Closed&&!Drawing)action(slider.Value,true);};
  }
  private void SliderValue(uint id,int min,int max,int value){Slider s=Maybe(id)as Slider;if(s==null)return;s.MinValue=min;s.MaxValue=max;s.Value=Math.Max(min,Math.Min(max,value));}
  private ItemGrid GridOf(uint id){return Maybe(id)as ItemGrid;}
  private void Grid(uint id,Action<object> clicked)
  {
   ItemGrid g=GridOf(id);if(g==null)return;
   g.ItemClicked+=delegate(ItemGrid sender,ItemGridCellClickEvent e){if(Closed||Drawing||e.mWin==null)return;try{clicked(e.mTag);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection",ex);}};
  }
  private static WindowBase Cell(ItemGrid g,string layout)
  {
   if(string.IsNullOrEmpty(layout))layout=string.IsNullOrEmpty(g.DefaultLayout)?"GenericCasItemGrow_115x115":g.DefaultLayout;
   Layout l=UIManager.LoadLayout(ResourceKey.CreateUILayoutKey(layout,0u));return l==null?null:l.GetWindowByExportID(1);
  }
  private static void Thumb(WindowBase cell,uint id,UIImage image){Window w=cell.GetChildByID(id,true)as Window;ImageDrawable d=w==null?null:w.Drawable as ImageDrawable;if(d!=null){d.Image=image;cell.Invalidate();}}
  private static void Content(WindowBase cell,uint id,ResourceKeyContentCategory type){CustomContentIcon c=cell.GetChildByID(id,true)as CustomContentIcon;if(c!=null){c.Ep5AsBase=true;c.ContentType=type;}}
  private static void Swatch(WindowBase cell,Color[] colors)
  {
   WindowBase holder=cell.GetChildByID(32u,true);if(holder==null)return;
   for(int i=0;i<4;i++){WindowBase s=holder.GetChildByID((uint)(48+i),false);if(s==null)continue;s.Visible=i<colors.Length;if(i<colors.Length)s.ShadeColor=colors[i];}
  }
  // ---------- edits: every change runs deferred (one at a time); a dragged slider coalesces and finalises on release
  private bool CanAccept{get{return !Busy&&D.Outfit!=null&&!string.IsNullOrEmpty(D.First);}}
  private void Edit(Sims3.Gameplay.Function change)
  {
   if(Closed||Busy)return;Busy=true;int generation=Bootstrap.Generation;Enabled(1,false);
   Bootstrap.Defer(delegate{
    try{if(Closed||!Bootstrap.Ready||generation!=Bootstrap.Generation)return;change();Show();}
    catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection.Edit",ex);}
    finally{Busy=false;if(!Closed)Draw();Cleanup();}
   });
  }
  private Action<bool> mPending;private int mPendingSerial;
  private void Change(Action<bool> apply,bool final)
  {
   if(Closed)return;int serial=++mPendingSerial;
   if(final){mPending=null;Edit(delegate{apply(true);});return;}
   mPending=apply;
   Bootstrap.Defer(delegate{
    DateTime until=DateTime.UtcNow.AddMilliseconds(120);while(!Closed&&serial==mPendingSerial&&DateTime.UtcNow<until)Simulator.Sleep(0);
    if(Closed||serial!=mPendingSerial||Busy||mPending==null)return;Action<bool> a=mPending;mPending=null;
    try{a(false);Show();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection.Slide",ex);}
   });
  }
  private void Show(){if(Closed||Viewer==null||D.Outfit==null||D.Base==null)return;Viewer.Show(D.Base.Pet,D.Outfit);if(!Framed){Viewer.AdjustPetView(0,-.4f);Framed=true;}bool young=D.Age==CASAgeGenderFlags.Child;if(young!=YoungFramed){Viewer.AdjustPetView(0,young?-.15f:.15f);YoungFramed=young;}}
  private bool YoungFramed;  // 0.40.1: a puppy / kitten is framed closer
  private void SetSpecies(CASAgeGenderFlags species)
  {
   if(species==D.Species)return;if((DisplaySpecies==CASAgeGenderFlags.Cat)!=(species==CASAgeGenderFlags.Cat)&&!PetOwnership.SpeciesAllowed(species))return;
   Reload(species,D.Age,D.Gender,null,false);
  }
  private void Reload(CASAgeGenderFlags species,CASAgeGenderFlags age,CASAgeGenderFlags gender,PetBreed breed,bool keep)
  {
   if(keep&&species==D.Species&&age==D.Age&&gender==D.Gender)return;SimOutfit outfit=keep?D.Outfit:null;
   Edit(delegate{if(!D.Load(species,age,gender,breed,outfit))throw new InvalidOperationException("No se pudo crear la mascota.");if(string.IsNullOrEmpty(D.First)){D.RandomName();D.Last=HouseholdName;}HasLayer=false;ResetPaints();SyncIdentity();});
  }
  private void ResetPaints(){BreedPaint=CoatPaint=ColorPaint=FurPaint=LayerPaint=LayerColorPaint=MarkPaint=BlendPaint=AdvCoatPaint=PresetPaint=EyePaint=SliderPaint=CollarPaint=TraitPaint=null;}
  private void SyncIdentity(){SetText(0x40,D.First);SetText(0x41,D.Last);TraitPaint=null;}
  private void Placeholders(){WindowBase a=Maybe(0x40),b=Maybe(0x41);Visible(0x45,a==null||string.IsNullOrEmpty(a.Caption));Visible(0x46,b==null||string.IsNullOrEmpty(b.Caption));}
  private void Texts()
  {
   Set(8,OFBLocalization.Text("Comprar una mascota"));Set(0x44,OFBLocalization.Text("Precio: §{0}",Price));Set(0x45,OFBLocalization.Text("Nombre"));Set(0x46,HouseholdName);
   Tip(1,OFBLocalization.Text("Aceptar")+" · "+OFBLocalization.Text("Precio: §{0}",Price));Tip(2,OFBLocalization.Text("Cancelar"));
   Tip(0x20,G("Ui/Tooltip/CAS/CAP/Breeds:LargeDogs"));Tip(0x21,G("Ui/Tooltip/CAS/CAP/Breeds:LittleDog"));Tip(0x22,OFBLocalization.Text("Gato"));
   Tip(0x30,G("Ui/Tooltip/CAS/Basics:MalePet"));Tip(0x31,G("Ui/Tooltip/CAS/Basics:FemalePet"));Tip(0x32,G("Ui/Tooltip/CAS/Basics:AdultPet"));Tip(0x33,G("Ui/Tooltip/CAS/Basics:ElderPet"));
   Tip(0x47,G("Ui/Caption/CAS/Basics:RandomizeName"));Tip(0x34,G("Ui/Tooltip/Build/Catalog:Undo"));Tip(0x35,G("Ui/Tooltip/Build/Catalog:Redo"));
   Tip(0x36,G("Ui/Tooltip/CAS/Global:Randomize"));Tip(0x37,G("Ui/Tooltip/CAS/CAP/Global:RandomizeShape"));Tip(0x38,G("Ui/Tooltip/CAS/CAP/Global:RandomizeCoat"));
   for(uint n=0;n<5;n++)Tip(0x80+n,G(Headings[n]));
   Tip(0x200,G("Ui/Tooltip/CAS/CAP/CCMBasic:Coat"));Tip(0x201,G("Ui/Tooltip/CAS/CAP/CCMBasic:FurShape"));Set(0x219,G("Ui/Tooltip/CAS/CAP/Coat:Title"));Set(0x21a,G("Ui/Caption/CAS/CAP/CCM:CoatShift"));
   foreach(uint id in new uint[]{0x211,0x24b,0x281})Tip(id,G("Ui/Tooltip/GameEntry/EditTown:ShowCustomContent"));
   Tip(0x214,G("Ui/Tooltip/CreateAStyle:SavePreset"));Tip(0x213,G("Ui/Tooltip/CAS/Global:Share"));foreach(uint id in new uint[]{0x212,0x217,0x248,0x314})Tip(id,G("Ui/Tooltip/CAS/Global:Delete"));
   foreach(uint id in new uint[]{0x216,0x247,0x313})Tip(id,G("Ui/Caption/CAS/ClickOnSim:ChangeColor"));foreach(uint id in new uint[]{0x218,0x221,0x311})Tip(id,G("Ui/Caption/CAS/CAP/Global:Advanced"));
   Tip(0x233,G("Ui/Tooltip/CAS/Puck:ReturnBasic"));Tip(0x32b,G("Ui/Tooltip/CAS/Puck:ReturnBasic"));
   Tip(0x230,G("Ui/Tooltip/CAS/CAP/CCMAdvanced:Layers"));Tip(0x231,G("Ui/Tooltip/CAS/CAP/CCMAdvanced:Blends"));Tip(0x232,G("Ui/Tooltip/CAS/CAP/CCMAdvanced:Coats"));
   Tip(0x241,G("Ui/Tooltip/CAS/CAP/CAPCCMAdvanced:NewLayer"));Tip(0x242,G("Ui/Tooltip/CAS/CAP/CAPCCMAdvanced:CopyLayer"));Tip(0x243,G("Ui/Tooltip/CAS/CAP/CAPCCMAdvanced:RemoveLayer"));
   Tip(0x244,OFBLocalization.Text("Mover capa arriba"));Tip(0x245,OFBLocalization.Text("Mover capa abajo"));
   Tip(0x249,G("Ui/Tooltip/CAS/CAP/CCMAdvanced:Markings"));Tip(0x24a,G("Ui/Tooltip/CAS/CAP/CCMAdvanced:Regions"));
   Set(0x25e,G("Ui/Caption/CAS/Physical/Tattoo:Opacity"));Set(0x25f,G("Ui/Caption/CAS/CAP/CAPCCMAdvanced:Rotation"));
   for(uint n=0;n<10;n++){string t=G("Ui/Tooltip/CAS/CAP/CCMAdvanced/Region:"+PeltRegionKeys[n]);Set(0x2c0+n,t);Tip(0x250+n,t);}
   Set(0x272,G("Ui/Caption/CAS/CAP/CAPCCMAdvanced:TotalFurBlend"));Set(0x274,G("Ui/Caption/CAS/CAP/CAPCCMAdvanced:FurDensity"));Set(0x276,G("Ui/Caption/CAS/CAP/CAPCCMAdvanced:Curliness"));Set(0x278,G("Ui/Caption/CAS/CAP/CAPCCMAdvanced:Coiliness"));
   Tip(0x282,G("Ui/Tooltip/CreateAStyle:Delete"));Tip(0x283,G("Ui/Tooltip/CreateAStyle:Share"));Tip(0x284,G("Ui/Tooltip/CreateAStyle:Save"));
   for(uint n=0;n<6;n++)Tip(0x300+n,G(SectionKeys[n]));Set(0x316,G("Ui/Caption/CAS/ClickOnSim:ChangeColor"));Set(0x319,G("Ui/Caption/CAP/FBD:NoseColor"));Tip(0x315,G("Ui/Caption/CAP/FBD:NoseColor"));
   for(uint n=0;n<9;n++){string t=G("Ui/Tooltip/CAS/CAP/FBDAdvanced:"+SliderRegionKeys[n]);Set(0x330+n,t);Tip(0x320+n,t);}
   Set(0x401,"");Tip(0x402,G("Ui/Tooltip/CreateAStyle:CreateAStyle"));
   Set(0x50b,G("Ui/Caption/CAS/Character:Traits"));Set(0x504,G("Ui/Caption/CAS/Traits:AddTraits"));Tip(0x503,G("Ui/Caption/CAS/Traits:AddTraits"));Tip(0x505,G("Ui/Caption/CAS/Character:RandomizeTraits"));
   Set(0x508,G("Ui/Caption/CAS/Character:Voice"));Tip(0x506,G("Ui/Tooltip/CAS/CAP/Voice:TestVoice"));Tip(0x507,G("Ui/Tooltip/CAS/Voice:AdjustPitch"));Set(0x50a,G("Ui/Caption/CAS/Character:About"));
   foreach(uint id in new uint[]{8,0x42,0x44,0x45,0x46,0x219,0x21a,0x23f,0x25e,0x25f,0x272,0x274,0x276,0x278,0x30f,0x316,0x319,0x32c,0x401,0x504,0x508,0x50a,0x50b,0x267,0x268,0x318})Ignore(id);
   for(uint n=0;n<10;n++){Ignore(0x2c0+n);Ignore(0x330+n);}
   Visible(0x318,false);
  }
  private void Ignore(uint id){WindowBase w=Maybe(id);if(w!=null)w.IgnoreMouse=true;}
  // ---------- drawing
  private void Draw()
  {
   if(Closed||Drawing||mModalDialogWindow==null||D.B==null)return;Drawing=true;
   try{
    for(uint n=0;n<5;n++){Visible(0x800+n,Step==(int)n);}SelectTabs();Visible(0x805,Step==0);Set(0x42,G(Headings[Step]));
    Select(0x20,D.Species==CASAgeGenderFlags.Dog);Select(0x21,D.Species==CASAgeGenderFlags.LittleDog);Select(0x22,D.Species==CASAgeGenderFlags.Cat);
    Select(0x30,D.Gender==CASAgeGenderFlags.Male);Select(0x31,D.Gender==CASAgeGenderFlags.Female);Visible(0x39,true);Visible(0x32,true);Visible(0x33,true);Select(0x39,D.Age==CASAgeGenderFlags.Child);Select(0x32,D.Age==CASAgeGenderFlags.Adult);Select(0x33,D.Age==CASAgeGenderFlags.Elder);
    Tip(0x39,OFBLocalization.Text(D.Species==CASAgeGenderFlags.Cat?"Gatito":"Cachorro"));
    Enabled(0x34,!Busy&&D.CanUndo);Enabled(0x35,!Busy&&D.CanRedo);Enabled(1,CanAccept);
    WindowBase box=Maybe(0x90),cat=Maybe(Twin+0x90);bool isCat=D.Species==CASAgeGenderFlags.Cat;if(box!=null)box.Visible=!isCat;if(cat!=null)cat.Visible=isCat;
    if(Step==0)DrawBreeds();else if(Step==1)DrawCoat();else if(Step==2)DrawShape();else if(Step==3)DrawAccessories();else DrawCharacter();
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection.Draw",ex);}
   finally{Drawing=false;if(mModalDialogWindow!=null&&!mModalDialogWindow.Disposed)mModalDialogWindow.Invalidate();}
   Placeholders();
   // Region check boxes (SetHoursDialog toggles) drop a state set in the frame their view appears: mark them again a tick later.
   Bootstrap.Defer(delegate{if(Closed||Drawing)return;try{for(uint n=0;n<9;n++)Select(0x320+n,SliderRegion==(int)n);for(uint n=0;n<10;n++)Select(0x250+n,RegionIndex==(int)n);}catch(ResetException){throw;}catch(Exception){}});
  }
  private void DrawBreeds()
  {
   ItemGrid g=GridOf(0x100);string paint=D.Species.ToString();
   if(BreedPaint!=paint){BreedPaint=paint;g.Clear();CASAgeGenderFlags flags=D.Species|CASAgeGenderFlags.Adult;
    foreach(PetBreed b in PetOwnership.Breeds(D.Species)){WindowBase cell=Cell(g,null);if(cell==null)continue;SimOutfit o=new SimOutfit(ResourceKey.CreateOutfitKeyFromProductVersion(b.OutfitName,ProductVersion.EP5));
     Thumb(cell,32u,UIManager.GetThumbnailImage(new ThumbnailKey(o,-4,ThumbnailSize.ExtraLarge,ThumbnailCamera.Body,(uint)flags)));cell.TooltipText=b.Name;g.AddItem(new ItemGridCellItem(cell,b));}}
   int index=-1;List<PetBreed> list=PetOwnership.Breeds(D.Species);for(int i=0;i<list.Count;i++)if(D.Breed!=null&&list[i].OutfitName==D.Breed.OutfitName)index=i;g.SelectedItem=index;
  }
  private void FillCoats(uint id,bool filter,ref string paintField)
  {
   ItemGrid g=GridOf(id);string paint=D.Flags+"|"+filter+"|"+PetDesigner.UserCoatsVersion;if(paintField==paint)return;paintField=paint;g.Clear();
   foreach(SimOutfit o in D.Coats(filter)){WindowBase cell=Cell(g,null);if(cell==null)continue;Thumb(cell,32u,UIManager.GetThumbnailImage(new ThumbnailKey(o,(int)(D.Species|(D.Age==CASAgeGenderFlags.Child?CASAgeGenderFlags.Adult:D.Age)),ThumbnailSize.ExtraLarge,ThumbnailCamera.Body,(uint)(D.Species|CASAgeGenderFlags.Adult))));Content(cell,35u,UIUtils.GetCustomContentType(o.Key));g.AddItem(new ItemGridCellItem(cell,o));}
  }
  private void FillColors(uint id,bool filter,ref string paintField)
  {
   ItemGrid g=GridOf(id);string paint=filter+"|"+PetDesigner.UserCoatsVersion;if(paintField==paint)return;paintField=paint;g.Clear();
   foreach(ResourceKey k in PetDesigner.CoatColors(filter)){WindowBase cell=Cell(g,"HairColorShiftPresetGridItem");if(cell==null)continue;Swatch(cell,new Color[]{PetDesigner.ColorOf(k)});Content(cell,35u,UIUtils.GetCustomContentType(k));g.AddItem(new ItemGridCellItem(cell,k));}
  }
  private void DrawCoat()
  {
   Visible(0x2e0,CoatView==0);Visible(0x2e1,CoatView==1);Visible(0x2e2,CoatView==2);Visible(0x200,CoatView!=2);Visible(0x201,CoatView!=2);Select(0x200,CoatView==0);Select(0x201,CoatView==1);
   if(CoatView==0){
    FillCoats(0x210,FilterCoats,ref CoatPaint);Select(0x211,FilterCoats);FillColors(0x215,FilterColors,ref ColorPaint);
    ItemGrid coats=GridOf(0x210);SimOutfit picked=coats.SelectedTag as SimOutfit;Enabled(0x212,picked!=null&&PetDesigner.UserCreated(picked.Key));
    ItemGrid colors=GridOf(0x215);Enabled(0x217,colors.SelectedTag is ResourceKey&&PetDesigner.CustomColor((ResourceKey)colors.SelectedTag));
   }else if(CoatView==1){
    ItemGrid g=GridOf(0x220);string paint=D.Flags.ToString();
    if(FurPaint!=paint){FurPaint=paint;g.Clear();foreach(FacialBlend f in D.FurShapes()){ResourceKey k=f.GetKey();WindowBase cell=Cell(g,null);if(cell==null)continue;
      Thumb(cell,32u,UIManager.GetThumbnailImage(new ThumbnailKey(k,(int)(D.Species|D.Age),0u,(uint)(D.Species|D.Age),ThumbnailSize.Large)));Content(cell,35u,UIUtils.GetCustomContentType(k));g.AddItem(new ItemGridCellItem(cell,k));}}
    float best=0f;int index=-1;for(int i=0;i<g.Count;i++){}
    int n=0;foreach(FacialBlend f in D.FurShapes()){float v=D.Blend(f.GetKey());if(v>best){best=v;index=n;}n++;}g.SelectedItem=index;
   }else DrawAdvanced();
  }
  private bool LayerEditable{get{return HasLayer&&Layer.BodyType==BodyTypes.PeltLayer;}}
  private void DrawAdvanced()
  {
   for(uint n=0;n<3;n++)Select(0x230+n,AdvMode==(int)n);Visible(0x2e3,AdvMode==0);Visible(0x2e4,AdvMode==1);Visible(0x2e5,AdvMode==2);
   Set(0x23f,G(AdvMode==0?"Ui/Tooltip/CAS/CAP/CCMAdvanced:Layers":AdvMode==1?"Ui/Tooltip/CAS/CAP/CCMAdvanced:Blends":"Ui/Tooltip/CAS/CAP/CCMAdvanced:Coats"));
   if(AdvMode==0)DrawLayers();
   else if(AdvMode==1){
    ItemGrid g=GridOf(0x270);string paint=D.Flags+"|"+(D.Outfit==null?"":D.Outfit.Key.ToString());
    if(BlendPaint!=paint){BlendPaint=paint;g.Clear();foreach(FacialBlend f in D.FurShapes()){ResourceKey k=f.GetKey();WindowBase cell=Cell(g,"CAPFurBlendItem");if(cell==null)continue;
      Thumb(cell,0x200u,UIManager.GetThumbnailImage(new ThumbnailKey(k,(int)(D.Species|D.Age),0u,(uint)(D.Species|D.Age),ThumbnailSize.Large)));
      Slider s=cell.GetChildByID(0x201u,true)as Slider;if(s!=null){s.MinValue=0;s.MaxValue=100;s.Value=(int)Math.Round(D.FurShare(k)*100f);ResourceKey key=k;Slider slider=s;
       s.SliderValueChange+=delegate(WindowBase w,UIValueChangedEventArgs e){if(!Closed&&!Drawing&&!Busy)Change(delegate(bool fin){D.SetFurShare(key,slider.Value/100f,fin);},false);};
       s.MouseUp+=delegate(WindowBase w,UIMouseEventArgs e){if(!Closed&&!Drawing)Change(delegate(bool fin){D.SetFurShare(key,slider.Value/100f,fin);},true);};}
      g.AddItem(new ItemGridCellItem(cell,k));}}
    SliderValue(0x271,0,100,(int)Math.Round(D.FurTotal()/PetDesigner.MaxFurLength*100f));SliderValue(0x273,0,PetDesigner.FurMapNames.Length-1,D.FurMapIndex());
    SliderValue(0x275,0,100,(int)Math.Round((D.CurlSize-PetDesigner.MinCurlSize)/(PetDesigner.MaxCurlSize-PetDesigner.MinCurlSize)*100f));
    SliderValue(0x277,0,100,(int)Math.Round((D.NumCurls-PetDesigner.MinCurls)/(PetDesigner.MaxCurls-PetDesigner.MinCurls)*100f));
   }else{
    FillCoats(0x280,FilterAdvCoats,ref AdvCoatPaint);Select(0x281,FilterAdvCoats);ItemGrid coats=GridOf(0x280);SimOutfit picked=coats.SelectedTag as SimOutfit;Enabled(0x282,picked!=null&&PetDesigner.UserCreated(picked.Key));
   }
  }
  private static UIImage PartImage(CASPart part)
  {
   uint flags=(uint)(part.AgeGenderSpecies&~CASAgeGenderFlags.Female);if(part.BodyType==BodyTypes.PeltLayer&&part.PeltRegion==eCASPeltLayerRegionFlags.PeltRegionNone)flags|=0x2000;
   return UIManager.GetCASThumbnailImage(new ThumbnailKey(OutfitUtils.BaseKeyFromResourceKey(part.Key),-1,(uint)part.BodyType,flags,ThumbnailSize.Large));
  }
  private void DrawLayers()
  {
   List<CASPart> layers=D.Layers();if(HasLayer){bool found=false;foreach(CASPart p in layers)if(p.Key==Layer.Key){Layer=p;found=true;}if(!found)HasLayer=false;}
   if(!HasLayer&&layers.Count>0){Layer=layers[layers.Count-1];HasLayer=true;}
   ItemGrid g=GridOf(0x240);string paint=D.Outfit==null?"":D.Outfit.Key.ToString();
   if(LayerPaint!=paint){LayerPaint=paint;g.Clear();
    for(int i=layers.Count-1;i>=0;i--){CASPart p=layers[i];bool isBase=p.BodyType==BodyTypes.BasePeltLayer;WindowBase cell=Cell(g,isBase?"CAPBasePeltLayerItem":"CAPPeltLayerItem");if(cell==null)continue;
     Thumb(cell,0x100u,PartImage(p));Swatch(cell.GetChildByID(0x101u,true)??cell,D.Colors(p));WindowBase name=cell.GetChildByID(0x102u,true);if(name!=null)name.Visible=false;WindowBase link=cell.GetChildByID(0x103u,true);if(link!=null)link.Visible=false;
     CASPart part=p;Button pick=cell.GetChildByID(0x104u,true)as Button,color=cell.GetChildByID(0x101u,true)as Button;
     if(pick!=null)pick.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;if(Closed)return;Layer=part;HasLayer=true;NewLayer=false;Bootstrap.Defer(delegate{if(!Closed)Draw();});};
     if(color!=null)color.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;if(Closed)return;Layer=part;HasLayer=true;PickLayerColors();};
     if(isBase)cell.TooltipText=G("Ui/Caption/CAS/CAP/CAPCCMAdvanced:BaseLayer");g.AddItem(new ItemGridCellItem(cell,p));}}
   int index=-1;for(int i=0;i<g.Count;i++){}int row=0;for(int i=layers.Count-1;i>=0;i--){if(HasLayer&&layers[i].Key==Layer.Key)index=row;row++;}g.SelectedItem=index;
   Enabled(0x242,LayerEditable);Enabled(0x243,LayerEditable);Enabled(0x244,LayerEditable);Enabled(0x245,LayerEditable);Enabled(0x247,HasLayer);Enabled(0x246,HasLayer);Select(0x241,NewLayer);
   FillColors(0x246,false,ref LayerColorPaint);ItemGrid lc=GridOf(0x246);Enabled(0x248,lc.SelectedTag is ResourceKey&&PetDesigner.CustomColor((ResourceKey)lc.SelectedTag));
   Visible(0x264,HasLayer);Visible(0x265,LayerEditable);Visible(0x25e,HasLayer);Visible(0x25f,LayerEditable);
   if(HasLayer){SliderValue(0x264,0,100,(int)Math.Round(D.Opacity(Layer)*100f));SliderValue(0x265,0,359,(int)Math.Round(D.Rotation(Layer)));}
   Select(0x249,!BrowseRegions);Select(0x24a,BrowseRegions);Select(0x24b,FilterMarks);for(uint n=0;n<10;n++)Select(0x250+n,RegionIndex==(int)n);
   eCASPeltLayerRegionFlags region=BrowseRegions?PeltRegions[RegionIndex]:eCASPeltLayerRegionFlags.PeltRegionNone;
   ItemGrid m=GridOf(0x24c);string mp=D.Flags+"|"+region+"|"+FilterMarks;
   if(MarkPaint!=mp){MarkPaint=mp;m.Clear();foreach(CASPart p in D.Markings(region,FilterMarks)){WindowBase cell=Cell(m,null);if(cell==null)continue;Thumb(cell,32u,PartImage(p));Content(cell,35u,UIUtils.GetCustomContentType(p.Key));m.AddItem(new ItemGridCellItem(cell,p));}}
   Visible(0x2e7,BrowseRegions);bool free=LayerEditable&&Layer.PeltRegion==eCASPeltLayerRegionFlags.PeltRegionNone&&D.Movable(Layer);Visible(0x2e6,!BrowseRegions);Visible(0x269,free);
   Visible(0x267,D.Dogs);Visible(0x268,!D.Dogs);if(free&&!Dragging)PlaceSquare();
  }
  private void AddMarking(CASPart marking)
  {
   bool add=NewLayer||!LayerEditable||marking.PeltRegion!=eCASPeltLayerRegionFlags.PeltRegionNone&&Layer.PeltRegion==eCASPeltLayerRegionFlags.PeltRegionNone&&false;
   CASPart above=Layer;bool has=HasLayer;
   Edit(delegate{Layer=add?D.AddLayer(marking,null,has?above:new CASPart()):D.ChangeLayer(above,marking);HasLayer=true;NewLayer=false;});
  }
  // ---------- marking map (CAPCCMAdvanced: drag the square to move the marking; here the mouse wheel scales it)
  private bool Dragging;private Vector2 DragStart;private Rect DragArea;
  private void PlaceSquare()
  {
   WindowBase sq=Maybe(0x269);if(sq==null||!HasLayer)return;Vector2 t=D.Translation(Layer),s=D.Scale(Layer);float w=MapSize*s.x,h=MapSize*s.y,cx=MapX+(t.x+.5f)*MapSize,cy=MapY+(t.y+.5f)*MapSize;
   sq.Area=new Rect(cx-w/2,cy-h/2,cx+w/2,cy+h/2);
  }
  private void HookMap()
  {
   WindowBase sq=Maybe(0x269);if(sq==null)return;sq.IgnoreMouse=false;
   sq.MouseDown+=delegate(WindowBase w,UIMouseEventArgs e){if(Closed||Busy||!LayerEditable||e.MouseKey!=MouseKeys.kMouseLeft)return;Dragging=true;DragStart=w.WindowToScreen(e.MousePosition);DragArea=w.Area;UIManager.SetCaptureTarget(InputContext.kICMouse,w);e.Handled=true;};
   sq.MouseMove+=delegate(WindowBase w,UIMouseEventArgs e){if(!Dragging)return;Vector2 d=w.WindowToScreen(e.MousePosition)-DragStart;float x=DragArea.TopLeft.x+d.x,y=DragArea.TopLeft.y+d.y;
    x=Math.Max(MapX-DragArea.Width/2,Math.Min(MapX+MapSize-DragArea.Width/2,x));y=Math.Max(MapY-DragArea.Height/2,Math.Min(MapY+MapSize-DragArea.Height/2,y));w.Area=new Rect(x,y,x+DragArea.Width,y+DragArea.Height);e.Handled=true;};
   sq.MouseUp+=delegate(WindowBase w,UIMouseEventArgs e){if(!Dragging)return;Dragging=false;UIManager.ReleaseCapture(InputContext.kICMouse,w);e.Handled=true;CommitSquare(w.Area,1f);};
   sq.MouseWheel+=delegate(WindowBase w,UIMouseEventArgs e){if(Closed||Busy||!LayerEditable||Dragging)return;e.Handled=true;CommitSquare(w.Area,e.MouseWheelDelta>0?1.1f:1f/1.1f);};
  }
  private void CommitSquare(Rect area,float scale)
  {
   if(!LayerEditable)return;CASPart part=Layer;Vector2 old=D.Scale(part);
   Vector2 t=new Vector2((area.TopLeft.x+area.Width/2-MapX)/MapSize-.5f,(area.TopLeft.y+area.Height/2-MapY)/MapSize-.5f);Vector2 s=new Vector2(Math.Min(2f,old.x*scale),Math.Min(2f,old.y*scale));
   Edit(delegate{D.SetPlacement(part,t,s,true);});
  }
  private void DrawShape()
  {
   Visible(0x3e0,!ShapeAdvanced);Visible(0x3e1,ShapeAdvanced);Visible(0x3e4,!ShapeAdvanced);for(uint n=0;n<6;n++){Select(0x300+n,Section==(int)n);Visible(0x300+n,true);}
   if(!ShapeAdvanced){
    Set(0x30f,G(SectionTitles[Section]));Visible(0x3e2,Section==3);Visible(0x3e3,Section==4);
    ItemGrid g=GridOf(0x310);string paint=D.Flags+"|"+Section;
    // 0.40.1: presets fill the page; eyes / snout keep the lower part for their colour row.
    {Rect a=g.Area;float bottom=a.TopLeft.y+(Section==3||Section==4?240f:336f);if(Math.Abs(a.BottomRight.y-bottom)>.5f)g.Area=new Rect(a.TopLeft.x,a.TopLeft.y,a.BottomRight.x,bottom);}FacialBlend.PresetFacialRegions region=SectionRegions[Section];
    // young face presets have no CAS thumbnail: shown on the adult head (the preset is the same blend)
    if(PresetPaint!=paint){PresetPaint=paint;g.Clear();uint flags=(uint)(D.Age==CASAgeGenderFlags.Child&&Section>=2?D.Species|CASAgeGenderFlags.Adult|D.Gender:D.Flags);
     foreach(object item in D.Presets(region)){CompoundBlend c=item as CompoundBlend;if(c==null)continue;WindowBase cell=Cell(g,null);if(cell==null)continue;
      Thumb(cell,32u,UIManager.GetCASThumbnailImage(new ThumbnailKey(c.GetKey(),(int)flags,(uint)region,flags,ThumbnailSize.Medium)));cell.TooltipText=c.Name;g.AddItem(new ItemGridCellItem(cell,c));}
     g.SelectedItem=-1;}
    if(Section==3)DrawEyes();if(Section==4)SliderValue(0x315,0,100,(int)Math.Round(D.NoseColor*100f));
   }else{
    for(uint n=0;n<9;n++)Select(0x320+n,SliderRegion==(int)n);Set(0x32c,G("Ui/Tooltip/CAS/CAP/FBDAdvanced:"+SliderRegionKeys[SliderRegion]));
    ItemGrid g=GridOf(0x32a);string paint=D.Flags+"|"+SliderRegion+"|"+D.UpEars()+"|"+(D.Outfit==null?"":D.Outfit.Key.ToString());
    if(SliderPaint!=paint){SliderPaint=paint;g.Clear();
     List<PetDesigner.Slider> list=D.Sliders((FacialBlendRegions)SliderRegions[SliderRegion]);
     foreach(PetDesigner.Slider s in list){WindowBase cell=Cell(g,"CASBodySlider");if(cell==null)continue;Text text=cell.GetChildByID(2u,true)as Text;if(text!=null)text.Caption=s.Name;
      Slider slider=cell.GetChildByID(4u,true)as Slider;if(slider==null)continue;slider.MinValue=s.Bidirectional&&s.Blend2!=null||s.Bidirectional?-256:0;slider.MaxValue=256;slider.Value=(int)Math.Round(D.Value(s)*256f);
      PetDesigner.Slider data=s;Slider sl=slider;
      slider.SliderValueChange+=delegate(WindowBase w,UIValueChangedEventArgs e){if(!Closed&&!Drawing&&!Busy)Change(delegate(bool fin){D.SetValue(data,sl.Value/256f,fin);},false);};
      slider.MouseUp+=delegate(WindowBase w,UIMouseEventArgs e){if(!Closed&&!Drawing)Change(delegate(bool fin){D.SetValue(data,sl.Value/256f,fin);},true);};
      g.AddItem(new ItemGridCellItem(cell,s));}}
   }
  }
  private void DrawEyes()
  {
   ItemGrid g=GridOf(0x312);CASPart worn=D.Worn(BodyTypes.EyeColor);string paint=D.Flags+"|"+EyeVersion;
   if(EyePaint!=paint){EyePaint=paint;g.Clear();
    foreach(CASPart part in D.Parts(BodyTypes.EyeColor)){bool uniform=PetDesigner.UniformEyes(part,D.Species);uint count=CASUtils.PartDataNumPresets(part.Key);
     for(uint i=0;i<count;i++){EyePreset p=new EyePreset{Part=part,Id=CASUtils.PartDataGetPresetId(part.Key,i),Preset=CASUtils.PartDataGetPreset(part.Key,i)};ResourceKeyContentCategory type=UIUtils.GetCustomContentType(part.Key,p.Id);if(UIUtils.IsContentTypeDisabled(type))continue;
      WindowBase cell=Cell(g,"EyeColorMultiPresetGridItem");if(cell==null)continue;Color[] colors=CAPColors(p.Preset);WindowBase holder=cell.GetChildByID(uniform?34u:35u,false);
      if(holder!=null){holder.Visible=true;for(int c=0;c<4&&c<colors.Length;c++){WindowBase s=holder.GetChildByID((uint)(1+c),false);if(s!=null)s.ShadeColor=colors[c];if(uniform){s=holder.GetChildByID((uint)(5+c),false);if(s!=null)s.ShadeColor=colors[c];}}}
      Content(cell,33u,type);g.AddItem(new ItemGridCellItem(cell,p));}}}
   Color[] now=D.EyeColors();int index=-1;for(int i=0;i<g.Count;i++){}
   int k=0;foreach(CASPart part in D.Parts(BodyTypes.EyeColor)){uint count=CASUtils.PartDataNumPresets(part.Key);for(uint i=0;i<count;i++){ResourceKeyContentCategory type=UIUtils.GetCustomContentType(part.Key,CASUtils.PartDataGetPresetId(part.Key,i));if(UIUtils.IsContentTypeDisabled(type))continue;if(part.Key==worn.Key&&SameColors(now,CAPColors(CASUtils.PartDataGetPreset(part.Key,i))))index=k;k++;}}
   g.SelectedItem=index;EyePreset picked=index<0?null:g.SelectedTag as EyePreset;
   Enabled(0x314,picked!=null&&UIUtils.ExtractCustomContentType(UIUtils.GetCustomContentType(picked.Part.Key,picked.Id))!=ResourceKeyContentCategory.kInstalled);
  }
  private int EyeVersion;
  private static Color[] CAPColors(string preset){return Sims3.UI.CAS.CAP.CAPEyeUtils.ExtractColorsFromPreset(OutfitUtils.GetPresetEntryFromPresetString(preset));}
  private static bool SameColors(Color[] a,Color[] b){if(a==null||b==null||a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i].ARGB!=b[i].ARGB)return false;return true;}
  private void DrawAccessories()
  {
   ItemGrid g=GridOf(0x400);string paint=D.Flags.ToString();
   if(CollarPaint!=paint){CollarPaint=paint;g.Clear();WindowBase none=Cell(g,null);if(none!=null){none.TooltipText=G("Ui/Tooltip/CAS/Global:Delete");g.AddItem(new ItemGridCellItem(none,null));}
    foreach(CASPart p in D.Parts(Collar)){WindowBase cell=Cell(g,null);if(cell==null)continue;Thumb(cell,32u,PartImage(p));Content(cell,35u,UIUtils.GetCustomContentType(p.Key));g.AddItem(new ItemGridCellItem(cell,p));}}
   CASPart worn=D.Worn(Collar);int index=0;int i=1;foreach(CASPart p in D.Parts(Collar)){if(PetDesigner.Valid(worn)&&p.Key==worn.Key)index=i;i++;}g.SelectedItem=index;
   Enabled(0x402,PetDesigner.Valid(worn)&&SalonAppearanceDialog.DesignColorDialog.Editable(D.B.GetDesignPresetString(worn)));
  }
  private void DrawCharacter()
  {
   string paint=string.Join(",",Array.ConvertAll(D.Traits.ToArray(),delegate(ulong x){return x.ToString();}));
   if(TraitPaint!=paint){TraitPaint=paint;foreach(UIImage image in TraitImages)image.Dispose();TraitImages.Clear();
    for(int n=0;n<3;n++){Button b=Btn(0x500+(uint)n);if(b==null)continue;Trait t=n<D.Traits.Count?TraitManager.GetTraitFromDictionary((TraitNames)D.Traits[n]):null;
     MultiDrawable md=b.Drawable as MultiDrawable;IconDrawable icon=md==null?null:md[1u]as IconDrawable;UIImage image=t==null||t.IconKey==ResourceKey.kInvalidResourceKey?null:UIManager.LoadUIImage(t.IconKey);
     if(icon!=null){icon.Image=image;b.Invalidate();}if(image!=null)TraitImages.Add(image);b.TooltipText=t==null?G("Ui/Caption/CAS/Traits:AddTraits"):t.TraitName(D.Gender==CASAgeGenderFlags.Female);}}
   SliderValue(0x507,0,100,(int)Math.Round(D.Pitch*100f));WindowBase bio=Maybe(0x509);if(bio!=null&&(bio.Caption??"")!=D.Bio)bio.Caption=D.Bio;
  }
  // ---------- dialogs (each in its own task, as the native CAS pages open them)
  private Vector2 Beside(){Rect a=mModalDialogWindow.Area;return new Vector2(a.TopLeft.x+a.Width*.66f,a.TopLeft.y+a.Height*.5f);}
  private void Task(Sims3.Gameplay.Function f){Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(delegate{if(Closed)return;try{f();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection.Dialog",ex);}finally{if(!Closed)Draw();}}));}
  private void PickCoatColor()
  {
   if(Busy||D.Outfit==null)return;Color start=D.CoatColor();Vector2 at=Beside();SimOutfit before=D.Outfit;
   Task(delegate{
    D.BeginShift(D.CoatLayers());Color[] picked=PetColorDialog.Pick(new Color[]{start},G("Ui/Caption/CAS/CAP/CCM:CoatShift"),at,delegate(Color[] live){if(!Closed){D.Shift(live[0],false);Show();}},delegate(Color c){if(PetDesigner.SaveCoatColor(c)){PetDesigner.UserCoatsVersion++;ColorPaint=LayerColorPaint=null;}});
    if(Closed)return;if(picked!=null)D.Shift(picked[0],true);else{D.EndShift();if(D.Outfit!=before)D.Undo();}Show();
   });
  }
  private void PickLayerColors()
  {
   if(Busy||!HasLayer)return;CASPart part=Layer;Color[] start=D.Colors(part);if(start.Length==0)return;Vector2 at=Beside();SimOutfit before=D.Outfit;
   Task(delegate{
    Color[] picked=PetColorDialog.Pick(start,G("Ui/Caption/CAS/ClickOnSim:ChangeColor"),at,delegate(Color[] live){if(Closed)return;for(int i=0;i<live.Length;i++)if(live[i].ARGB!=D.Colors(part)[i].ARGB){D.SetLayerColor(part,i,live[i],false);}Show();},delegate(Color c){if(PetDesigner.SaveCoatColor(c)){PetDesigner.UserCoatsVersion++;ColorPaint=LayerColorPaint=null;}});
    if(Closed)return;if(picked!=null){for(int i=0;i<picked.Length;i++)D.SetVar(part,"Color"+(i+1),PetDesigner.ColorText(picked[i]));D.Commit(true);}else if(D.Outfit!=before)D.Undo();LayerPaint=null;Show();
   });
  }
  private void PickEyeColors()
  {
   if(Busy)return;Color[] start=D.EyeColors();if(start.Length==0)return;Vector2 at=Beside();SimOutfit before=D.Outfit;
   Task(delegate{
    Color[] picked=PetColorDialog.Pick(start,G("Ui/Caption/CAS/Physical:Eyes"),at,delegate(Color[] live){if(!Closed){D.SetEyeColors(live,false);Show();}},null);
    if(Closed)return;
    if(picked!=null){D.SetEyeColors(picked,true);CASPart eye=D.Worn(BodyTypes.EyeColor);
     // CAPEyeUtils.SaveEyeColorPreset: a custom colour becomes a saved preset of the eye part.
     if(PetDesigner.Valid(eye)){bool known=false;uint count=CASUtils.PartDataNumPresets(eye.Key);for(uint i=0;i<count;i++)if(SameColors(picked,CAPColors(CASUtils.PartDataGetPreset(eye.Key,i))))known=true;
      if(!known){ObjectDesigner.SetCASPart(eye.Key);ObjectDesigner.AddDesignPreset(D.B.GetDesignPresetString(eye));EyeVersion++;}}}
    else if(D.Outfit!=before)D.Undo();Show();
   });
  }
  private void DeleteEyePreset()
  {
   ItemGrid g=GridOf(0x312);EyePreset p=g==null?null:g.SelectedTag as EyePreset;if(p==null)return;if(UIUtils.ExtractCustomContentType(UIUtils.GetCustomContentType(p.Part.Key,p.Id))==ResourceKeyContentCategory.kInstalled)return;
   ObjectDesigner.SetCASPart(p.Part.Key);ObjectDesigner.RemoveDesignPresetById(p.Id);EyeVersion++;Audio.StartSound("ui_style_delete");
  }
  private void DeleteCoat(uint grid)
  {
   ItemGrid g=GridOf(grid);SimOutfit o=g==null?null:g.SelectedTag as SimOutfit;if(o==null||!PetDesigner.UserCreated(o.Key))return;PetDesigner.DeleteCoat(o.Key);PetDesigner.UserCoatsVersion++;Audio.StartSound("ui_style_delete");
  }
  private void DeleteColor(uint grid)
  {
   ItemGrid g=GridOf(grid);if(g==null||!(g.SelectedTag is ResourceKey))return;ResourceKey k=(ResourceKey)g.SelectedTag;if(!PetDesigner.CustomColor(k))return;PetDesigner.DeleteCoatColor(k);PetDesigner.UserCoatsVersion++;Audio.StartSound("ui_style_delete");
  }
  private void ShareCoat()
  {
   if(Busy||D.Outfit==null)return;
   Task(delegate{
    string title=G("Ui/Caption/Global:Share"),cancel=G("Ui/Caption/Global:Cancel");
    List<string> names=TwoStringInputDialog.Show(title,G("Ui/Caption/Global:ShareDialogPrompt"),G("Ui/Caption/Global:ShareSecondDialogPrompt"),"","",title,cancel,true);if(names==null||Closed)return;
    ProgressDialog.Show(G("Ui/Caption/Global:Sharing"));bool ok=false;try{ok=D.ShareCoat(names[0],names[1]);}finally{ProgressDialog.Close();}
    Bootstrap.Trace("PET_COAT_SHARE; ok="+ok);Audio.StartSound(ok?"ui_cas_save_success":"ui_error");
   });
  }
  private void DesignCollar()
  {
   CASPart worn=D.Worn(Collar);if(Busy||!PetDesigner.Valid(worn))return;string start=D.B.GetDesignPresetString(worn);if(!SalonAppearanceDialog.DesignColorDialog.Editable(start))return;Rect a=mModalDialogWindow.Area;
   SalonAppearanceDialog.DesignColorDialog.Open(start,a.TopLeft.x+a.Width*.66f,a.TopLeft.y+a.Height*.5f,delegate(string live){if(Closed)return;D.SetPreset(worn,live,false);Show();},
    delegate(string picked){if(Closed)return;try{D.SetPreset(worn,picked??start,true);Show();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection.Collar",ex);}Bootstrap.Defer(delegate{if(!Closed)Draw();});});
  }
  private void PickTraits()
  {
   if(Busy||D.Base==null)return;
   Task(delegate{
    Dictionary<ulong,ITraitEntryInfo> current=new Dictionary<ulong,ITraitEntryInfo>();foreach(ulong id in D.Traits){Trait t=TraitManager.GetTraitFromDictionary((TraitNames)id);if(t!=null)current[id]=t;}
    List<ulong> picked=TraitsPickerDialog.Show(D.Base.Pet,PetDesigner.MaxTraits,current,D.PossibleTraits(),null,true,false,true,false);
    if(picked!=null&&!Closed){D.SetTraits(picked);TraitPaint=null;}
   });
  }
  // ---------- tabs (TabContainer is internal to the UI assembly: reached by reflection)
  private void OnTab(TabControl old,TabControl now)
  {if(Closed||Drawing||now==null)return;if(old==null){Bootstrap.Defer(delegate{if(!Closed&&!Drawing){Drawing=true;try{SelectTabs();}finally{Drawing=false;}}});return;}try{for(uint n=0;n<5;n++)if(now==Maybe(0x80+n)||now==Maybe(Twin+0x80+n)){if(Step!=(int)n){Step=(int)n;Draw();}return;}}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection",ex);OnTriggerCancel();}}
  private const System.Reflection.BindingFlags AnyMember=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
  private void HookTabs(WindowBase box){if(box==null)return;System.Reflection.EventInfo e=box.GetType().GetEvent("TabSelect",AnyMember);if(e==null)throw new InvalidOperationException("Pet purchase tabs without TabSelect");e.GetAddMethod(true).Invoke(box,new object[]{Delegate.CreateDelegate(e.EventHandlerType,this,typeof(PetSelectionDialog).GetMethod("OnTab",AnyMember))});}
  private void SelectTabs(){foreach(uint off in new uint[]{0,Twin}){WindowBase box=Maybe(off+0x90);TabControl tab=Maybe(off+0x80+(uint)Step)as TabControl;if(box==null||tab==null)continue;System.Reflection.MethodInfo select=box.GetType().GetMethod("SelectTab",AnyMember,null,new Type[]{typeof(TabControl)},null);if(select!=null)select.Invoke(box,new object[]{tab});}}
  // ---------- close
  private void Accept()
  {
   if(Closed||Busy||!CanAccept)return;if(mPending!=null){Action<bool> a=mPending;mPending=null;Edit(delegate{a(true);});Bootstrap.Defer(delegate{if(!Closed)Accept();});return;}
   WindowBase bio=Maybe(0x509);if(bio!=null)D.Bio=bio.Caption??"";Result=D.Finish();if(Result==null){Bootstrap.Trace("PET_DESIGN_FINISH_FAILED; outfit="+(D.Outfit!=null));return;}
   Accepted=true;PetBreed breed=D.Breed;LastBreedOutfit=breed==null?null:breed.OutfitName;LastBreedName=breed==null?null:breed.Name;EndDialog(OkayID);
  }
  public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  private List<PetOwnershipData> Leftover=new List<PetOwnershipData>();private PetOwnershipData Result;
  private void Cleanup(){if(!Closed||!PreviewClosed||Busy)return;foreach(PetOwnershipData data in Leftover)PetOwnership.Discard(data);Leftover.Clear();}
  public override void Dispose()
  {
   if(!Closed){Closed=true;++mPendingSerial;foreach(UIImage image in TraitImages)image.Dispose();TraitImages.Clear();
    try{D.Dispose();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection.Dispose",ex);}Leftover.AddRange(D.TakeBases());
    ClothingSimPreview viewer=Viewer;Viewer=null;if(viewer!=null){viewer.Dispose();viewer.AfterClose(delegate{PreviewClosed=true;Cleanup();});}else{PreviewClosed=true;Cleanup();}}
   base.Dispose();
  }
  public static PetOwnershipData Choose(Sim buyer,PetShopDisplay display,int price,bool displayOnly)
  {
   int generation=Bootstrap.Generation;
   if(displayOnly){PetBreed breed=PetBreedDialog.Choose(display);if(breed==null||!Bootstrap.Ready||generation!=Bootstrap.Generation)return null;PetOwnershipData animal=PetOwnership.Create(breed.Species,CASAgeGenderFlags.Adult,display.DisplayGender,breed);if(animal==null)return null;if(!Bootstrap.Ready||generation!=Bootstrap.Generation||display.HasBeenDestroyed){PetOwnership.Discard(animal);return null;}LastBreedOutfit=breed.OutfitName;LastBreedName=breed.Name;return animal;}
   using(PetSelectionDialog dialog=new PetSelectionDialog(buyer,display,price)){
    dialog.StartModal();if(!dialog.Accepted||!Bootstrap.Ready||generation!=Bootstrap.Generation){if(dialog.Result!=null)PetOwnership.Discard(dialog.Result);dialog.Result=null;return null;}
    // The bought animal: a native pet made from the last outfit (before the dialog frees its outfits).
    PetOwnershipData result=dialog.Result;dialog.Result=null;if(result!=null)Bootstrap.Trace("PET_DESIGN_ACCEPT; species="+dialog.D.Species+"; age="+dialog.D.Age+"; petAge="+result.Pet.Age+"; traits="+dialog.D.Traits.Count+"; name="+result.Pet.FirstName);return result;
   }
  }
 }
 // 0.40.0 colour window of the pet pages (coat colour, layer colours, eye colours): CASCompositor's colour buttons, the
 // ColorPicker with the pet coat swatches (dm_swatch_pet_coat, as CAPSmall*ColorPickerDialog), swatches / wheel tabs and
 // Save (coat colours), on the modal frame of our windows. Layout: tools/build_pet_cas_ui_0400.py.
 internal sealed class PetColorDialog:ModalDialog
 {
  internal const string LayoutName="Elanvr.OpenForBusiness.PetColor";private const uint B=0xd0fd5400;
  private readonly Color[] mColors;private readonly Action<Color[]> mChanged;private readonly Action<Color> mSave;private ColorPicker mPicker;private int mSlot;private bool mOk,mPainting;
  private PetColorDialog(Color[] start,string title,Vector2 center,Action<Color[]> changed,Action<Color> save):base(LayoutName,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   mColors=(Color[])start.Clone();mChanged=changed;mSave=save;if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar el color.");
   OkayID=B+1;CancelID=B+2;SelectedID=CancelID;Rect a=mModalDialogWindow.Area;float w=a.Width,h=a.Height;Rect screen=UIManager.ScreenArea;
   float x=Math.Max(0,Math.Min(center.x-w/2,screen.Width-w)),y=Math.Max(0,Math.Min(center.y-h/2,screen.Height-h));mModalDialogWindow.Area=new Rect(x,y,x+w,y+h);
   WindowBase t=Get(8);if(t!=null){t.Caption=title;t.IgnoreMouse=true;}
   Click(1,delegate{mOk=true;EndDialog(B+1);});Click(2,delegate{EndDialog(B+2);});
   for(int n=0;n<4;n++){int k=n;Click(0x60+(uint)n,delegate{Choose(k);});WindowBase s=Get(0x68+(uint)n);if(s!=null)s.IgnoreMouse=true;}
   mPicker=Get(0x29)as ColorPicker;if(mPicker==null)throw new InvalidOperationException("Selector de color ausente.");
   mPicker.Init("dm_swatch_pet_coat",null);mPicker.SeparatePresetsAndWheel=false;mPicker.TextVisible=false;mPicker.WheelColorChanged+=OnColor;mPicker.ColorChanged+=OnColor;
   Click(0x22,delegate{mPicker.WheelVisible=false;Tabs();});Click(0x23,delegate{mPicker.WheelVisible=true;Tabs();});
   WindowBase saveButton=Get(0x30);if(saveButton!=null)saveButton.Visible=mSave!=null;Click(0x30,delegate{if(mSave!=null){mSave(mColors[mSlot]);Audio.StartSound("ui_cas_save_success");}});
   UiFontGuard.Prepare(mModalDialogWindow);Choose(0);Tabs();
  }
  private WindowBase Get(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(B+id,true);}
  private void Click(uint id,Sims3.Gameplay.Function action){Button b=Get(id)as Button;if(b!=null)b.Click+=delegate(WindowBase s,UIButtonClickEventArgs e){e.Handled=true;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Pet colour window",ex);EndDialog(B+2);}};}
  private void Tabs(){Button swatches=Get(0x22)as Button,wheel=Get(0x23)as Button;if(swatches!=null)swatches.Selected=!mPicker.WheelVisible;if(wheel!=null)wheel.Selected=mPicker.WheelVisible;}
  private void Swatches(){for(int n=0;n<4;n++){Button b=Get(0x60+(uint)n)as Button;if(b!=null){b.Visible=n<mColors.Length;b.Selected=n==mSlot;}WindowBase s=Get(0x68+(uint)n);if(s!=null&&n<mColors.Length){s.ShadeColor=mColors[n];s.Invalidate();}}}
  private void Choose(int slot){if(slot<0||slot>=mColors.Length)return;mSlot=slot;Swatches();Vector3 v=PetDesigner.ToVector(mColors[slot]);mPainting=true;try{mPicker.StartingColor=v;mPicker.Color=v;}finally{mPainting=false;}}
  private void OnColor(Vector3 color){if(mPainting)return;mColors[mSlot]=PetDesigner.ToColor(color);Swatches();if(mChanged!=null)mChanged((Color[])mColors.Clone());}
  // Call from a task. The chosen colours, or null when cancelled.
  internal static Color[] Pick(Color[] start,string title,Vector2 center,Action<Color[]> changed,Action<Color> save)
  {
   if(!EnableModalDialogs||start==null||start.Length==0)return null;using(PetColorDialog dialog=new PetColorDialog(start,title,center,changed,save)){dialog.StartModal();return dialog.mOk?(Color[])dialog.mColors.Clone():null;}
  }
 }
 public sealed class PetBreedDialog:ModalDialog
 {
  private const uint Base=0xd0fcb800;private CASAgeGenderFlags Species;private List<PetBreed> Breeds;private int Page,Index=-1;private bool Drawing,Accepted,Closed;private int PaintedPage=-1;private CASAgeGenderFlags PaintedSpecies;
  private readonly List<UIImage> Images=new List<UIImage>();private readonly List<Window> Pictures=new List<Window>();
  private PetBreedDialog(PetShopDisplay display):base("Elanvr.OpenForBusiness.PetShop.Breed",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   try{if(mModalDialogWindow==null)throw new InvalidOperationException("Pet breed layout unavailable.");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
    mModalDialogWindow.Area=OFBUIScale.Center(554,570,0);
    foreach(uint id in new uint[]{0x700,0x702,0x701,0x703,8,0x20,0x21,0x22,3,4,0x60,1,2})Child(id).MoveToFront();
    for(uint n=0;n<9;n++){Child(0x100+n).MoveToFront();Child(0x120+n).MoveToFront();Child(0x120+n).IgnoreMouse=true;}
    Child(8).Caption=OFBLocalization.Text("Elegir una raza");Child(8).IgnoreMouse=true;Button(1).TooltipText=OFBLocalization.Text("Aceptar");Button(2).TooltipText=OFBLocalization.Text("Cancelar");
    Hook(1,Accept);Hook(2,OnTriggerCancel);Hook(3,delegate{if(Page>0){Page--;Draw();}});Hook(4,delegate{if((Page+1)*9<Breeds.Count){Page++;Draw();}});
    Hook(0x20,delegate{SetSpecies(CASAgeGenderFlags.Dog,null);});Hook(0x21,delegate{SetSpecies(CASAgeGenderFlags.LittleDog,null);});Hook(0x22,delegate{SetSpecies(CASAgeGenderFlags.Cat,null);});
    Button(0x20).TooltipText=OFBLocalization.Text("Perro grande");Button(0x21).TooltipText=OFBLocalization.Text("Perro pequeño");Button(0x22).TooltipText=OFBLocalization.Text("Gato");
    for(uint n=0;n<9;n++){int tile=(int)n;Hook(0x100+n,delegate{Index=Page*9+tile;Draw();});}
    Slider slider=Child(0x60)as Slider;slider.SliderValueChange+=delegate(WindowBase w,UIValueChangedEventArgs e){if(!Drawing){Page=slider.Value;Draw();}};
    UiFontGuard.Prepare(mModalDialogWindow);SetSpecies(PetOwnership.SpeciesAllowed(display.PreferredSpecies)?display.PreferredSpecies:display.Species,display.BreedOutfitName);
   }catch{Dispose();throw;}
  }
  private WindowBase Child(uint id){return mModalDialogWindow.GetChildByID(Base+id,true);}private Button Button(uint id){return Child(id)as Button;}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button(id).Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetBreedSelector",ex);OnTriggerCancel();}};}
  private void SetSpecies(CASAgeGenderFlags species,string outfit){Species=species;Breeds=PetOwnership.Breeds(species);Index=-1;for(int n=0;n<Breeds.Count;n++)if(Breeds[n].OutfitName==outfit){Index=n;break;}Page=Index<0?0:Index/9;Draw();}
  private void ClearImages(){foreach(Window picture in Pictures)if(!picture.Disposed&&picture.Drawable is ImageDrawable)((ImageDrawable)picture.Drawable).Image=null;Pictures.Clear();foreach(UIImage image in Images)image.Dispose();Images.Clear();}
  private void Draw()
  {
   if(Closed||Drawing)return;Drawing=true;try{int pages=Math.Max(1,(Breeds.Count+8)/9);Page=Math.Max(0,Math.Min(Page,pages-1));bool repaint=Page!=PaintedPage||Species!=PaintedSpecies;if(repaint){ClearImages();PaintedPage=Page;PaintedSpecies=Species;}
    for(uint n=0;n<9;n++){int index=Page*9+(int)n;Button tile=Button(0x100+n);Window picture=Child(0x120+n)as Window;tile.Visible=picture.Visible=index<Breeds.Count;if(!tile.Visible)continue;PetBreed breed=Breeds[index];tile.Selected=Index==index;tile.TooltipText=breed.Name;if(!repaint)continue;
     SimOutfit outfit=new SimOutfit(ResourceKey.CreateOutfitKeyFromProductVersion(breed.OutfitName,ProductVersion.EP5));ThumbnailKey key=new ThumbnailKey(outfit,-4,ThumbnailSize.ExtraLarge,ThumbnailCamera.Body,(uint)(Species|CASAgeGenderFlags.Adult));UIImage image=UIManager.GetThumbnailImage(key);ImageDrawable drawable=picture.Drawable as ImageDrawable;if(drawable!=null){drawable.Image=image;Pictures.Add(picture);if(image!=null)Images.Add(image);}else if(image!=null)image.Dispose();picture.Invalidate();
    }
    Button(0x20).Selected=Species==CASAgeGenderFlags.Dog;Button(0x21).Selected=Species==CASAgeGenderFlags.LittleDog;Button(0x22).Selected=Species==CASAgeGenderFlags.Cat;Button(3).Enabled=Page>0;Button(4).Enabled=Page+1<pages;Slider slider=Child(0x60)as Slider;slider.MaxValue=Math.Max(1,pages-1);slider.Value=Page;slider.Enabled=pages>1;Button(1).Enabled=Index>=0&&Index<Breeds.Count;
   }finally{Drawing=false;}
  }
  private void Accept(){if(Index<0||Index>=Breeds.Count)return;Accepted=true;EndDialog(OkayID);}public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  public override void Dispose(){if(!Closed){Closed=true;ClearImages();}base.Dispose();}
  public static PetBreed Choose(PetShopDisplay display){if(!ModalDialog.EnableModalDialogs||display==null||display.HasBeenDestroyed)return null;int generation=Bootstrap.Generation;using(PetBreedDialog dialog=new PetBreedDialog(display)){dialog.StartModal();return dialog.Accepted&&Bootstrap.Ready&&generation==Bootstrap.Generation&&!display.HasBeenDestroyed&&dialog.Index>=0&&dialog.Index<dialog.Breeds.Count?dialog.Breeds[dialog.Index]:null;}}
 }

}
