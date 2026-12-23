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
  // 0.38.7: the editor opens the window rebuilt with native TS3 art (SalonAppearance.NativeSelect,
  // tools/build_salon_native_ui_0387.py), which replaced the TS2-converted SalonAppearance window at the
  // user's request (8/12/2026: "Yes, replace it"). Same relative IDs; the native window adds 0x32 / 0x33
  // (previous zone, zone name), 0x09 (customer name) and 0x72 / 0x73 (rotate petals). Native stays a
  // field: the branches it guards keep exactly the code the bench validated.
  private const uint NativeBase=0xd0fd4000;
  private const string NativeLayout="Elanvr.OpenForBusiness.SalonAppearance.NativeSelect";
  private readonly uint Base;private readonly bool Native;
  private readonly Sim Customer;private readonly int Generation=Bootstrap.Generation;
  private readonly SimDescription ColorsSource;private readonly SalonAppearance.Colors OriginalColors;
  private readonly List<ClothingGarment> Look=new List<ClothingGarment>();
  private readonly Dictionary<int,List<ClothingGarment>> Catalogs=new Dictionary<int,List<ClothingGarment>>();
  private readonly Dictionary<int,List<int[]>> Layouts=new Dictionary<int,List<int[]>>();private readonly List<ResourceKey> Worn=new List<ResourceKey>();
  // 0.39.6 (user 19/12/2026: native CAS parity). Hats: CAS's hair / hats silhouettes (0x34 here). Custom: the four
  // hair colours (base, highlights, roots, tips) picked with the CAS colour wheel (0x35 opens HairColorDialog).
  // 0x36: CAS makeup opacity slider.
  private bool Hats,RebuildQueued;private Color[] Custom;
  private readonly List<UIImage> Images=new List<UIImage>();private readonly List<Window> Pictures=new List<Window>();
  private SalonAppearance.Selection Result;private ClothingSimPreview Viewer;private SimOutfit Preview;private int Tab,Sub,Page,Dye=-1;private bool Accepted,Cancelled,Failed,Drawing,Disposed;
  private static readonly BodyTypes[][] Bodies={new[]{BodyTypes.Hair},new[]{BodyTypes.Blush,BodyTypes.EyeLiner,BodyTypes.EyeShadow,BodyTypes.Lipstick,BodyTypes.Mascara},new[]{BodyTypes.Glasses},new[]{BodyTypes.CostumeMakeup},new[]{BodyTypes.Eyebrows},new[]{BodyTypes.BodyHairUpperChest,BodyTypes.BodyHairStomach,BodyTypes.BodyHairLowerBack,BodyTypes.BodyHairUpperBack,BodyTypes.BodyHairFullBack,BodyTypes.BodyHairForearms,BodyTypes.BodyHairCalves,BodyTypes.BodyHairFeet},new[]{BodyTypes.Beard}};
  private static string[] Names { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Peinado y color"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Maquillaje"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gafas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Maquillaje de fantasía"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cejas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vello corporal"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Barba y bigote")}; } }
  private static string[] Detail { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Colorete"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Delineador"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sombra de ojos"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Labios"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Máscara de pestañas")}; } }
  private static readonly uint[] Dyes={0xff191616,0xff563223,0xffd5b367,0xff8d3b25,0xffb3b3b3};
  private bool Current{get{return Bootstrap.Ready&&Generation==Bootstrap.Generation&&SalonAppearance.Eligible(Customer);}}
  private BodyTypes Body{get{return Bodies[Tab][Sub];}}
  private bool HatView{get{return Tab==0&&Hats;}}
  private int Key{get{return (int)Body*2+(HatView?1:0);}}
  // Hair-coloured bodies: a tile per style; hats and the rest: a part's designs in one row (GarmentGrid).
  private List<ClothingGarment> Rows{get{List<ClothingGarment> rows;if(!Catalogs.TryGetValue(Key,out rows)){rows=EmployeeUniforms.Catalog(Customer.SimDescription,ClothingCategory.Everyday,Body,Body==BodyTypes.Hair?(bool?)Hats:null,true,Worn);Catalogs.Add(Key,rows);}return rows;}}
  private List<int[]> Pages{get{List<int[]> pages;if(!Layouts.TryGetValue(Key,out pages)){pages=GarmentGrid.Pages(Rows,4,3,!HatView&&!EmployeeUniforms.HairColoured(Body));Layouts.Add(Key,pages);}return pages;}}
  private ClothingGarment Wearing{get{for(int n=Look.Count-1;n>=0;n--)if(Look[n].Body==(int)Body&&(Body!=BodyTypes.Hair||ClothingCollection.IsHat(new CASPart(Look[n].Part))==HatView))return Look[n];return null;}}
  private int WornIndex(){try{return GarmentGrid.Worn(Rows,Wearing);}catch(Exception ex){Bootstrap.Error("Salon worn tile",ex);return -1;}}
  // CAS opens a panel on the page of what the Sim wears.
  private void Focus(){Page=GarmentGrid.PageOf(Pages,WornIndex());}
  // Game strings (translated by TS3): CASHair's hats silhouette and hair colour caption; no new STBL text.
  private static string HatsName{get{string text=Game("Ui/Tooltip/CAS/Physical:Hats");return text.Length>0?text:"Sombreros";}}
  private bool Makeup{get{return Tab==1||Tab==3;}}
  private SalonAppearanceDialog(Sim customer):base(NativeLayout,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Native=true;Base=NativeBase;Customer=customer;OriginalColors=new SalonAppearance.Colors(customer.SimDescription);ColorsSource=new SimDescription(customer.CurrentOutfit);OriginalColors.Apply(ColorsSource);
   foreach(CASPart part in customer.CurrentOutfit.Parts)Worn.Add(part.Key);
   foreach(CASPart part in customer.CurrentOutfit.Parts)if(SalonAppearance.IsAppearancePart(part.BodyType))Look.Add(new ClothingGarment{Part=part.Key,Body=(int)part.BodyType,NativePreset=customer.CurrentOutfit.GetPartPreset(part.Key),AgeGenderSpecies=(uint)part.AgeGenderSpecies,Category=(int)ClothingCategory.Everyday});
   try{
    OFBLayoutLocalization.Prepare(mModalDialogWindow,NativeLayout);
    if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar Cambiar apariencia.");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
    mModalDialogWindow.Area=Native?OFBUIScale.Center(712,536,0):OFBUIScale.Center(658,523,0);
    Viewer=new ClothingSimPreview(Child(0x50),Child(0x58));Viewer.Camera(1);
    // Native window: the drawing order is authored in the layout (category tabs under the card).
    if(!Native)foreach(uint id in new uint[]{0x700,0x702,0x701,0x50,0x58,8,6,7,0x30,0x31,3,4,1,2})if(Child(id)!=null)Child(id).MoveToFront();
    if(Native){Child(8).Caption=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiar apariencia");Child(9).Caption=customer.FullName;Child(8).IgnoreMouse=Child(9).IgnoreMouse=Child(0x33).IgnoreMouse=true;
     Hook(0x32,delegate{if(Bodies[Tab].Length>1){Sub=(Sub+Bodies[Tab].Length-1)%Bodies[Tab].Length;Focus();Draw();}});Child(0x32).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiar zona de maquillaje o vello corporal");
     Hook(0x72,delegate{Viewer.AdjustView(-.25f,0);});Hook(0x73,delegate{Viewer.AdjustView(.25f,0);});}
    Hook(1,delegate{EndDialog(Base+1);});Hook(2,delegate{EndDialog(Base+2);});
    Hook(3,delegate{if(Page>0){Page--;Draw();}});Hook(4,delegate{if(Page+1<Pages.Count){Page++;Draw();}});
    Hook(0x30,delegate{if(Bodies[Tab].Length>1){Sub=(Sub+1)%Bodies[Tab].Length;Focus();Draw();}});
    Hook(0x34,delegate{Hats=!Hats;Focus();Draw();});Hook(0x35,OpenColors);Hook(0x37,OpenDesign);
    Slider opacity=Child(0x36)as Slider;if(opacity!=null){opacity.MinValue=0;opacity.MaxValue=100;opacity.SliderValueChange+=delegate(WindowBase sender,UIValueChangedEventArgs e){if(!Drawing&&Current)SetOpacity(opacity.Value/100f);};}
    Hook(0x31,delegate{for(int n=Look.Count-1;n>=0;n--)if(Look[n].Body==(int)Body)Look.RemoveAt(n);Rebuild();Draw();});
    for(uint n=0;n<7;n++){int tab=(int)n;Hook(0x40+n,delegate{Tab=tab;Sub=0;Focus();Draw();});if(!Native)Child(0x40+n).MoveToFront();Child(0x40+n).TooltipText=Names[n];}
    for(uint n=0;n<5;n++){int dye=(int)n;Hook(0x80+n,delegate{Dye=dye;Custom=null;Rebuild();Draw();});if(!Native){Child(0x80+n).MoveToFront();Child(0x90+n).MoveToFront();}Child(0x90+n).IgnoreMouse=true;}
    for(uint n=0;n<12;n++){int tile=(int)n;Hook(0x100+n,delegate{List<int[]> pages=Pages;if(Page<pages.Count)Select(pages[Page][tile]);});if(!Native){Child(0x100+n).MoveToFront();Child(0x120+n).MoveToFront();}}
    Hook(0x70,delegate{Viewer.Camera(1);});Hook(0x71,delegate{Viewer.Camera(0);});if(!Native){Child(0x70).MoveToFront();Child(0x71).MoveToFront();}
    Child(0x34).TooltipText=HatsName;Tip(0x37,Game("Ui/Tooltip/CreateAStyle:CreateAStyle"),"Crear un estilo");Tip(0x35,Game("Ui/Caption/CAS/Hair:HairColor"),"Color de pelo");
    Child(0x30).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiar zona de maquillaje o vello corporal");Child(0x31).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar la parte de apariencia de esta categoría");Child(0x70).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ver rostro");Child(0x71).TooltipText=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ver cuerpo entero");
    UiFontGuard.Prepare(mModalDialogWindow);Rebuild();Focus();Draw();
   }catch{Dispose();throw;}
  }
  private WindowBase Child(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(Base+id,true);}
  private Button Button(uint id){return Child(id)as Button;}
  private void Tip(uint id,string game,string fallback){WindowBase c=Child(id);if(c!=null)c.TooltipText=string.IsNullOrEmpty(game)?fallback:game;}
  // A string the game itself ships in every language (empty if the key is absent).
  private static string Game(string key){string text;return Sims3.SimIFace.StringTable.GetLocalizedString(key,out text)&&text!=null?text:string.Empty;}
  private void QueueRebuild(){if(RebuildQueued)return;RebuildQueued=true;Bootstrap.Defer(delegate{RebuildQueued=false;if(Disposed||Accepted||Cancelled||!Current||Child(1)==null)return;try{Rebuild();Draw();}catch(ResetException){throw;}catch(Exception ex){Failed=true;Bootstrap.Error("Salon editor",ex);EndDialog(Base+2);}});}
  // CASMakeup.SetMakeupOpacity: the "Opacity" variable of the makeup complates of the worn design.
  private static readonly string[] OpacityComplates={"CasOverlayMultiTintable","CasSkinOverlayTintable"};
  private static int Complate(string preset,out int end){end=-1;if(preset==null)return -1;foreach(string name in OpacityComplates){int at=preset.IndexOf("\""+name+"\"",StringComparison.OrdinalIgnoreCase);if(at<0)continue;at=preset.LastIndexOf("<complate",at,StringComparison.OrdinalIgnoreCase);if(at<0)continue;end=preset.IndexOf("</complate>",at,StringComparison.Ordinal);if(end>at)return at;}end=-1;return -1;}
  private const string OpacityKey="<value key=\"Opacity\" value=\"";
  internal static float Opacity(string preset){int end,at=Complate(preset,out end);if(at<0)return -1;int v=preset.IndexOf(OpacityKey,at,end-at,StringComparison.Ordinal);if(v<0)return 1;v+=OpacityKey.Length;int q=preset.IndexOf('"',v);float value;return q>v&&float.TryParse(preset.Substring(v,q-v),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out value)?Math.Max(0,Math.Min(1,value)):1;}
  internal static string WithOpacity(string preset,float value)
  {
   int end,at=Complate(preset,out end);if(at<0)return preset;string text=value.ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);int v=preset.IndexOf(OpacityKey,at,end-at,StringComparison.Ordinal);
   if(v>=0){v+=OpacityKey.Length;int q=preset.IndexOf('"',v);return q<0?preset:preset.Substring(0,v)+text+preset.Substring(q);}
   int open=preset.IndexOf('>',at);return open<0||open>end?preset:preset.Substring(0,open+1)+OpacityKey+text+"\" />"+preset.Substring(open+1);
  }
  private void SetOpacity(float value)
  {
   ClothingGarment worn=Wearing;if(worn==null)return;string preset=worn.NativePreset??worn.Preset;string changed=WithOpacity(preset,value);if(changed==preset)return;
   worn.NativePreset=changed;worn.Preset=ClothingCollection.CanonicalPreset(changed);QueueRebuild();
  }
  private Color[] HairColors(){Color[] colors=new Color[4];GeneticColor[] hair=ColorsSource.HairColors;for(int n=0;n<4;n++)colors[n]=Custom!=null&&n<Custom.Length?Custom[n]:hair!=null&&n<hair.Length?hair[n].ActiveColor:new Color(0xff563223);return colors;}
  // CASHair.OnAdvancedHairColoredClick: the colour window is opened from a task (a modal opened by a click closes at once).
  // Create a Style on the worn hat (hat view) or glasses: the design of that Look garment changes live.
  private ClothingGarment DesignTarget()
  {
   if(!HatView&&Tab!=2)return null;ClothingGarment worn=Wearing;if(worn==null)return null;if(worn.NativePreset==null&&worn.Preset==null)ClothingCollection.LoadDesign(worn);
   return DesignColorDialog.Editable(worn.NativePreset??worn.Preset)?worn:null;
  }
  private void OpenDesign()
  {
   ClothingGarment worn=DesignTarget();if(worn==null)return;string native=worn.NativePreset,canonical=worn.Preset,start=native??canonical;Rect area=mModalDialogWindow.Area;Vector2 at=new Vector2(area.TopLeft.x+area.Width*.663f,area.TopLeft.y+area.Height*.5f);
   Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(delegate{
    if(Disposed||!Current)return;string picked=null;
    try{picked=DesignColorDialog.Pick(start,at,delegate(string live){if(Disposed)return;worn.NativePreset=live;worn.Preset=ClothingCollection.CanonicalPreset(live);QueueRebuild();});}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Salon Create a Style",ex);}
    if(Disposed)return;if(picked!=null){worn.NativePreset=picked;worn.Preset=ClothingCollection.CanonicalPreset(picked);}else{worn.NativePreset=native;worn.Preset=canonical;}QueueRebuild();
   }));
  }
  private void OpenColors()
  {
   Color[] start=HairColors(),before=Custom;int dye=Dye;Rect area=mModalDialogWindow.Area;Vector2 at=new Vector2(area.TopLeft.x+area.Width*.663f,area.TopLeft.y+area.Height*.5f);
   Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(delegate{
    if(Disposed||!Current)return;Color[] picked=null;
    try{picked=HairColorDialog.Pick(start,at,delegate(Color[] live){if(Disposed)return;Custom=live;QueueRebuild();});}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Salon hair colour",ex);}
    if(Disposed)return;if(picked!=null){Custom=picked;Dye=-1;}else{Custom=before;Dye=dye;}QueueRebuild();
   }));
  }
  // Native window: a clicked TS3 icon toggle keeps its flag but may draw unselected after the click
  // (pet window, bench 7/12); redraw once the click has been processed. Selection of an unchanged value
  // is cycled so the button really repaints its selected art.
  private void Hook(uint id,Sims3.Gameplay.Function action){Button b=Button(id);if(b!=null)b.Click+=delegate(WindowBase sender,UIButtonClickEventArgs e){e.Handled=true;if(!Current){EndDialog(Base+2);return;}try{action();if(Native&&id!=1&&id!=2)Bootstrap.Defer(delegate{if(!Disposed&&!Accepted&&!Cancelled&&Child(1)!=null)Draw();});}catch(ResetException){throw;}catch(Exception ex){Failed=true;Bootstrap.Trace("SALON_EDITOR_ERROR; "+ex);Bootstrap.Error("Salon editor",ex);EndDialog(Base+2);}};}
  private void Mark(uint id,bool value){Button b=Button(id);if(b==null)return;if(Native&&b.Selected==value)b.Selected=!value;b.Selected=value;}
  private void Select(int index){if(index<0||index>=Rows.Count)return;ClothingGarment chosen=Rows[index];ClothingCollection.LoadDesign(chosen);
   // A new makeup design keeps the opacity the worn one had (CAS keeps the slider).
   ClothingGarment old=Makeup?Wearing:null;float opacity=old==null?-1:Opacity(old.NativePreset??old.Preset);
   for(int n=Look.Count-1;n>=0;n--)if(Look[n].Body==chosen.Body)Look.RemoveAt(n);ClothingGarment copy=chosen.Copy();
   if(opacity>=0&&opacity<1){string preset=WithOpacity(copy.NativePreset??copy.Preset,opacity);if(preset!=(copy.NativePreset??copy.Preset)){copy.NativePreset=preset;copy.Preset=ClothingCollection.CanonicalPreset(preset);}}
   Look.Add(copy);Rebuild();Draw();}
  private void Rebuild()
  {
   if(Preview!=null){Viewer.Retire(Preview);Preview=null;}OriginalColors.Apply(ColorsSource);
   Color[] custom=Custom;if(custom!=null||Dye>=0){GeneticColor[] hair=ColorsSource.HairColors;for(int n=0;n<hair.Length;n++){hair[n]=new GeneticColor(hair[n]);hair[n].Dye=custom!=null?custom[Math.Min(n,custom.Length-1)]:new Color(Dyes[Dye]);hair[n].UseDye=true;}ColorsSource.HairColors=hair;}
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
  // 0.38.10: a CAS ThumbnailKey takes the preset ID (CASUtils.PartDataGetPresetId), not the preset index
  // (catalog rows keep the index); with the index the tile showed another colour than the one applied.
  private static int ThumbPreset(ClothingGarment g){try{if(g.PresetIndex<CASUtils.PartDataNumPresets(g.Part)){uint id=CASUtils.PartDataGetPresetId(g.Part,g.PresetIndex);return id==uint.MaxValue?-1:(int)id;}}catch(Exception ex){Bootstrap.Error("Garment thumbnail preset",ex);}return -1;}
  private void Picture(uint id,ThumbnailKey key){Window w=Child(id)as Window;ImageDrawable d=w==null?null:w.Drawable as ImageDrawable;if(d==null)return;UIImage image=UIUtils.GetUIImageFromThumbnailKey(key);if(image==null)return;d.Image=image;Images.Add(image);Pictures.Add(w);w.IgnoreMouse=true;w.Invalidate();}
  private void Draw()
  {
   if(Drawing)return;Drawing=true;try{ClearImages();int count=Rows.Count;List<int[]> layout=Pages;int pages=layout.Count;Page=Math.Max(0,Math.Min(Page,pages-1));int worn=WornIndex();
    for(uint n=0;n<7;n++)Mark(0x40+n,Tab==n);if(Native)Child(0x40+(uint)Tab).MoveToFront();
    for(uint n=0;n<5;n++){Button(0x80+n).Visible=Tab==0&&!HatView;Child(0x90+n).Visible=Tab==0&&!HatView;Mark(0x80+n,Custom==null&&Dye==n);}
    if(Button(0x34)!=null){Button(0x34).Visible=Tab==0;Mark(0x34,Hats);}if(Button(0x37)!=null)Button(0x37).Visible=DesignTarget()!=null;if(Button(0x35)!=null){Button(0x35).Visible=Tab==0;Mark(0x35,Custom!=null);}
    Slider opacity=Child(0x36)as Slider;ClothingGarment wearing=Makeup?Wearing:null;float level=wearing==null?-1:Opacity(wearing.NativePreset??wearing.Preset);
    if(opacity!=null){opacity.Visible=Makeup;opacity.Enabled=level>=0;opacity.Value=(int)Math.Round((level<0?1:level)*100);}
    string zone=Tab==1?Detail[Sub]:global::Elanvr.OpenForBusiness.OFBLocalization.Text("Zona {0}",(Sub+1));Button(0x30).Visible=Bodies[Tab].Length>1;
    if(Native){Child(0x32).Visible=Child(0x33).Visible=Bodies[Tab].Length>1;Child(0x33).Caption=zone;}else{Button(0x30).Caption=zone;Button(0x31).Caption=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Quitar");}
    for(uint n=0;n<12;n++){int index=layout[Page][n];bool present=index>=0&&index<count;Button(0x100+n).Visible=present;Child(0x120+n).Visible=present;if(!present)continue;ClothingGarment g=Rows[index];Mark(0x100+n,index==worn);Picture(0x120+n,new ThumbnailKey(g.Part,ThumbPreset(g),(uint)g.Body,(uint)Customer.SimDescription.AgeGenderSpecies,ThumbnailSize.Large));}
    Button(3).Enabled=Page>0;Button(4).Enabled=Page+1<pages;Button(1).Enabled=Preview!=null&&Preview.IsValid;Child(6).Caption=(Page+1)+" / "+pages;Child(7).Caption=(HatView?HatsName:Names[Tab])+(count==0?global::Elanvr.OpenForBusiness.OFBLocalization.Text(" — Sin opciones compatibles"):"");Child(6).IgnoreMouse=Child(7).IgnoreMouse=true;
   }finally{Drawing=false;}
  }
  protected override bool OnEnd(uint id){Cancelled=id==Base+2&&Current&&!Failed;Accepted=id==Base+1&&Current&&!Failed&&Preview!=null&&Preview.IsValid;if(Accepted){SimOutfit copy=SalonAppearance.Copy(Preview,Customer.SimDescription,"ModalSelected");if(copy==null)return false;Result=new SalonAppearance.Selection(copy,new SalonAppearance.Colors(ColorsSource));}return base.OnEnd(id);}
  public override void Dispose(){if(Disposed)return;Disposed=true;try{ClearImages();if(Preview!=null){if(Viewer!=null)Viewer.Retire(Preview);else Preview.Uncache();Preview=null;}if(Viewer!=null){Viewer.Dispose();Viewer=null;}if(ColorsSource!=null){ColorsSource.ClearOutfits(false);ColorsSource.Dispose(false);}}finally{base.Dispose();}}
  // 0.39.6: CAS's advanced hair colour window (CASHairAdvancedDialog) on the native modal frame (CAS frames stay in CAS):
  // its hair diagram (base / highlights / roots / tips buttons and tinted regions), the swatches / wheel tabs and TS3's
  // ColorPicker control (Init as CASHairAdvancedDialog: natural hair swatches). The native class needs CAS (it writes
  // through ICASModel and hooks CASController's camera): this window only reports the colours.
  // Layout: tools/build_cas_parity_ui_0396.py.
  internal sealed class HairColorDialog:ModalDialog
  {
   internal const string LayoutName="Elanvr.OpenForBusiness.SalonHairColor";private const uint B=0xd0fd4c00;
   // CASHairAdvancedDialog.GetHairFilterIndexFromID: buttons 0x24..0x27 = colours 0..3 (base, highlights, roots, tips).
   private static readonly uint[] Channels={0x24,0x25,0x26,0x27},Fills={0x44,0x45,0x46,0x47},Regions={0x40,0x41,0x42,0x43};
   private readonly Color[] mColors;private readonly Action<Color[]> mChanged;private ColorPicker mPicker;private int mChannel;private bool mOk,mPainting;
   private HairColorDialog(Color[] start,Vector2 center,Action<Color[]> changed):base(LayoutName,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
   {
    mColors=(Color[])start.Clone();mChanged=changed;if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar el color de pelo.");
    OkayID=B+1;CancelID=B+2;SelectedID=CancelID;Rect a=mModalDialogWindow.Area;float w=a.Width,h=a.Height;Rect screen=UIManager.ScreenArea;
    float x=Math.Max(0,Math.Min(center.x-w/2,screen.Width-w)),y=Math.Max(0,Math.Min(center.y-h/2,screen.Height-h));mModalDialogWindow.Area=new Rect(x,y,x+w,y+h);
    WindowBase title=Get(8);if(title!=null){string text=Game("Ui/Caption/CAS/Hair:HairColor");title.Caption=text.Length>0?text:"Color de pelo";title.IgnoreMouse=true;}
    Click(1,delegate{mOk=true;EndDialog(B+1);});Click(2,delegate{EndDialog(B+2);});
    for(int n=0;n<4;n++){int channel=n;Click(Channels[n],delegate{SelectChannel(channel);});}
    mPicker=Get(0x29)as ColorPicker;if(mPicker==null)throw new InvalidOperationException("Selector de color ausente.");
    mPicker.Init("dm_swatch_basics_natural","HairColorGridItem",6,7);mPicker.SeparatePresetsAndWheel=false;mPicker.WheelColorChanged+=OnColor;mPicker.ColorChanged+=OnColor;
    Click(0x22,delegate{mPicker.WheelVisible=false;Tabs();});Click(0x23,delegate{mPicker.WheelVisible=true;Tabs();});
    UiFontGuard.Prepare(mModalDialogWindow);Paint();SelectChannel(0);Tabs();
   }
   private WindowBase Get(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(B+id,true);}
   private void Click(uint id,Sims3.Gameplay.Function action){Button b=Get(id)as Button;if(b!=null)b.Click+=delegate(WindowBase s,UIButtonClickEventArgs e){e.Handled=true;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Hair colour window",ex);EndDialog(B+2);}};}
   private void Tabs(){Button swatches=Get(0x22)as Button,wheel=Get(0x23)as Button;if(swatches!=null)swatches.Selected=!mPicker.WheelVisible;if(wheel!=null)wheel.Selected=mPicker.WheelVisible;}
   private static Vector3 ToVector(Color c){const float k=1f/255f;return new Vector3(c.Red*k,c.Green*k,c.Blue*k);}
   private static Color ToColor(Vector3 v){return new Color((int)(v.x*255f+.5f),(int)(v.y*255f+.5f),(int)(v.z*255f+.5f));}
   private void Paint(){for(int n=0;n<4;n++){foreach(uint id in new uint[]{Fills[n],Regions[n]}){WindowBase w=Get(id);if(w!=null){w.ShadeColor=mColors[n];w.Invalidate();}}}}
   // CASHairAdvancedDialog.SelectColor: the chosen channel's button selected, its caption shown and its leader line white.
   private void SelectChannel(int channel)
   {
    mChannel=channel;for(int n=0;n<4;n++){Button b=Get(Channels[n])as Button;if(b==null)continue;b.Selected=n==channel;WindowBase line=b.GetChildByID(0x15,false),text=b.GetChildByID(0x16,false);if(text!=null)text.Visible=n==channel;if(line!=null)line.ShadeColor=n==channel?new Color(0xffffffff):new Color(0x80ffffff);}
    mPainting=true;try{mPicker.WheelColor=ToVector(mColors[channel]);mPicker.UpdateColorChange();}finally{mPainting=false;}
   }
   private void OnColor(Vector3 color){if(mPainting)return;mColors[mChannel]=ToColor(color);Paint();if(mChanged!=null)mChanged((Color[])mColors.Clone());}
   internal static Color[] Pick(Color[] start,Vector2 center,Action<Color[]> changed)
   {
    if(!EnableModalDialogs)return null;using(HairColorDialog dialog=new HairColorDialog(start,center,changed)){dialog.StartModal();return dialog.mOk?(Color[])dialog.mColors.Clone():null;}
   }
  }
  // 0.39.6 Create a Style recolour (user 19/12/2026: "La ropa, accesorios y sombreros también puede re-colorarse con un
  // ui que tiene CAS"). As CASCompositorController: the materials are the design's enabled pattern variables
  // "Pattern A".."Pattern D" (DoUpdateMaterialSkewerThumbnails), each with 1-4 colours (CompositorUtil.GetPatternColors /
  // SetPatternColor); the new design is CompositorUtil.GetPresetString. Fabrics are not swapped. Shared by the salon
  // (hats, glasses), the clothing purchase / style windows and the uniform planner.
  internal sealed class DesignColorDialog:ModalDialog
  {
   internal const string LayoutName="Elanvr.OpenForBusiness.DesignColor";private const uint B=0xd0fd5000;
   private static readonly string[] MaterialNames={"Pattern A","Pattern B","Pattern C","Pattern D"};
   private static readonly Dictionary<string,bool> sEditable=new Dictionary<string,bool>();
   private readonly KeyValuePair<string,Dictionary<string,Sims3.Metadata.Complate>> mEntry;private readonly List<string> mNames=new List<string>();private readonly List<Sims3.Metadata.Complate> mMaterials=new List<Sims3.Metadata.Complate>();
   private readonly Action<string> mChanged;private ColorPicker mPicker;private int mMaterial,mColour;private bool mOk,mPainting,mThumbsQueued;private string mResult;
   private static KeyValuePair<string,Dictionary<string,Sims3.Metadata.Complate>> Entry(string preset){return string.IsNullOrEmpty(preset)?CompositorUtil.kInvalidPresetEntry:CompositorUtil.GetPresetEntry(preset,0u,false);}
   private static void Materials(KeyValuePair<string,Dictionary<string,Sims3.Metadata.Complate>> entry,List<string> names,List<Sims3.Metadata.Complate> materials)
   {
    Sims3.Metadata.Complate main;if(entry.Value==null||string.IsNullOrEmpty(entry.Key)||!entry.Value.TryGetValue(entry.Key,out main)||main==null)return;
    foreach(Sims3.Metadata.Complate.Variable v in main.Variables){
     if(v.Type!=Sims3.Metadata.Complate.Variable.Types.Pattern||Array.IndexOf(MaterialNames,v.Name)<0)continue;
     string enabled=v[Sims3.Metadata.Complate.kEnabledAttribute];if(!string.IsNullOrEmpty(enabled)){bool on;if(!bool.TryParse(main[enabled],out on)||!on)continue;}
     Sims3.Metadata.Complate pattern;if(!entry.Value.TryGetValue(v.Name,out pattern)||pattern==null||CompositorUtil.GetPatternColors(pattern).Length==0)continue;
     names.Add(v.Name);materials.Add(pattern);if(materials.Count==4)break;
    }
   }
   // Called while drawing: parsed once per design text.
   internal static bool Editable(string preset)
   {
    if(string.IsNullOrEmpty(preset))return false;bool known;if(sEditable.TryGetValue(preset,out known))return known;
    List<string> names=new List<string>();List<Sims3.Metadata.Complate> found=new List<Sims3.Metadata.Complate>();
    try{Materials(Entry(preset),names,found);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("DESIGN_COLOR_PARSE; "+ex.Message);}
    if(sEditable.Count>256)sEditable.Clear();sEditable[preset]=found.Count>0;return found.Count>0;
   }
   // Materials and colours of a design, and a design with one colour changed (bench checks; same steps as the window).
   internal static int[] Shape(string preset){List<string> names=new List<string>();List<Sims3.Metadata.Complate> found=new List<Sims3.Metadata.Complate>();Materials(Entry(preset),names,found);int[] counts=new int[found.Count];for(int n=0;n<found.Count;n++)counts[n]=CompositorUtil.GetPatternColors(found[n]).Length;return counts;}
   internal static string Recolour(string preset,int material,int colour,Vector3 color){KeyValuePair<string,Dictionary<string,Sims3.Metadata.Complate>> entry=Entry(preset);List<string> names=new List<string>();List<Sims3.Metadata.Complate> found=new List<Sims3.Metadata.Complate>();Materials(entry,names,found);if(material>=found.Count)return null;CompositorUtil.SetPatternColor(found[material],colour,color);return CompositorUtil.GetPresetString(entry);}
   internal static Vector3 ColourOf(string preset,int material,int colour){KeyValuePair<string,Dictionary<string,Sims3.Metadata.Complate>> entry=Entry(preset);List<string> names=new List<string>();List<Sims3.Metadata.Complate> found=new List<Sims3.Metadata.Complate>();Materials(entry,names,found);return material<found.Count?CompositorUtil.GetPatternColor(found[material],colour):new Vector3(-1,-1,-1);}
   private DesignColorDialog(string preset,Vector2 center,Action<string> changed):base(LayoutName,1,true,PauseMode.PauseSimulator,"OKCancelDialog")
   {
    mChanged=changed;if(mModalDialogWindow==null)throw new InvalidOperationException("No se pudo cargar Crear un estilo.");
    mEntry=Entry(preset);Materials(mEntry,mNames,mMaterials);if(mMaterials.Count==0)throw new InvalidOperationException("Diseño sin materiales editables.");
    OkayID=B+1;CancelID=B+2;SelectedID=CancelID;Rect a=mModalDialogWindow.Area;float w=a.Width,h=a.Height;Rect screen=UIManager.ScreenArea;
    float x=Math.Max(0,Math.Min(center.x-w/2,screen.Width-w)),y=Math.Max(0,Math.Min(center.y-h/2,screen.Height-h));mModalDialogWindow.Area=new Rect(x,y,x+w,y+h);
    WindowBase title=Get(8);if(title!=null){string text=Game("Ui/Tooltip/CreateAStyle:CreateAStyle");title.Caption=text.Length>0?text:"Crear un estilo";title.IgnoreMouse=true;}
    Click(1,delegate{mOk=true;EndDialog(B+1);});Click(2,delegate{EndDialog(B+2);});
    for(int n=0;n<4;n++){int k=n;Click(0x50+(uint)n,delegate{SelectMaterial(k);});Click(0x60+(uint)n,delegate{SelectColour(k);});WindowBase m=Get(0x50+(uint)n);if(m!=null)m.Visible=n<mMaterials.Count;WindowBase t=Get(0x58+(uint)n);if(t!=null)t.IgnoreMouse=true;t=Get(0x68+(uint)n);if(t!=null)t.IgnoreMouse=true;}
    mPicker=Get(0x29)as ColorPicker;if(mPicker==null)throw new InvalidOperationException("Selector de color ausente.");
    mPicker.Init("dt_swatch_basics_rev2",null);mPicker.TextVisible=false;mPicker.PresetsVisible=true;mPicker.ColorChanged+=OnColor;
    Click(0x22,delegate{mPicker.PresetsVisible=true;Tabs();});Click(0x23,delegate{mPicker.PresetsVisible=false;Tabs();});
    mCategories=Get(0x2a)as ComboBox;mFabrics=Get(0x2b)as ItemGrid;Categories();if(mFabrics!=null)mFabrics.ItemClicked+=OnFabric;
    Click(0x2c,delegate{mCustom=!mCustom;Fill();});Click(0x2d,delegate{SaveFabric(true);});Click(0x30,delegate{SaveFabric(false);});Click(0x2e,DeleteFabric);Click(0x2f,ShareFabric);
    WindowBase none=Get(0x31);if(none!=null){none.Visible=false;none.IgnoreMouse=true;}FabricButtons();
    UiFontGuard.Prepare(mModalDialogWindow);Thumbs();QueueThumbs();SelectMaterial(0);Tabs();Fill();
   }
   // 0.39.7 fabrics, as CASCompositor's Materials Bin: the categories of the game's MaterialCategories list ("Old" and
   // "InProgress" never shown; the last, Miscellaneous, also takes the categories the list does not name), and the
   // patterns of the chosen one in MaterialsGridItem cells, added a few per step so the window never stalls.
   private ComboBox mCategories;private ItemGrid mFabrics;private int mFill;private readonly List<string> mCategoryTypes=new List<string>();
   internal static int FabricsShown;internal static string FabricCategory;
   private void Categories()
   {
    if(mCategories==null)return;mCategories.ValueList.Clear();mCategoryTypes.Clear();
    try{System.Xml.XmlDocument doc=Simulator.LoadXML("MaterialCategories");if(doc!=null)foreach(System.Xml.XmlElement item in doc.GetElementsByTagName("Category")){
      string type=item.GetAttribute("type"),key=item.GetAttribute("localizedName");if(string.IsNullOrEmpty(type))continue;string text=Game(key);mCategories.ValueList.Add(text.Length>0?text:type,type);mCategoryTypes.Add(type);}}
    catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("DESIGN_FABRIC_CATEGORIES; "+ex.Message);}
    if(mCategoryTypes.Count==0)foreach(string type in Sims3.Metadata.Pattern.GetPatternCategories())if(type!="Old"&&type!="InProgress"){mCategories.ValueList.Add(type,type);mCategoryTypes.Add(type);}
    string fav=Game("Ui/Caption/CreateAStyle:FavoritesFilterLabel");mCategories.ValueList.Add(fav.Length>0?fav:"Favoritos","Favorite");mCategoryTypes.Add("Favorite");
    if(mCategoryTypes.Count>0)mCategories.CurrentSelection=0;
    mCategories.SelectionChange+=delegate(WindowBase s,UISelectionChangeEventArgs e){try{Fill();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Create a Style fabrics",ex);}};
   }
   private string Filter{get{if(mCategories==null||mCategoryTypes.Count==0)return null;int n=(int)mCategories.CurrentSelection;return n>=0&&n<mCategoryTypes.Count?mCategoryTypes[n]:mCategoryTypes[0];}}
   private bool Fits(string category,string filter,bool favorite)
   {if(favorite)return filter=="Favorite";if(category=="Old"||category=="InProgress"||filter=="Favorite")return false;if(category==filter)return true;return filter=="Miscellaneous"&&!mCategoryTypes.Contains(category);}
   // A grid cell: a game pattern, or a saved material (a CAS Sims3.Metadata.ColorInfo preset: the player's own, favourites, or
   // downloaded ones shared by other players).
   private sealed class FabricTag{public ResourceKey Key;public bool Saved;public string Category;}
   private FabricTag mPicked;internal static int SavedShown,LastFabricApplied;
   private bool mCustom;private bool OnlyCustom{get{return mCustom;}}
   private static bool CustomOnly(ResourceKey key){return UIUtils.IsCustomFiltered(UIUtils.GetCustomContentType(key));}
   private void FabricButtons()
   {
    Button fav=Get(0x2d)as Button,save=Get(0x30)as Button,del=Get(0x2e)as Button,share=Get(0x2f)as Button;bool material=mMaterial>=0&&mMaterial<mMaterials.Count;
    if(fav!=null)fav.Enabled=material;if(save!=null)save.Enabled=material;if(share!=null)share.Enabled=material;
    if(del!=null)del.Enabled=mPicked!=null&&mPicked.Saved&&ObjectDesigner.IsUserColorInfoPreset(mPicked.Key);DeleteEnabled=del!=null&&del.Enabled;CustomFilter=OnlyCustom;Button filter=Get(0x2c)as Button;if(filter!=null)filter.Selected=mCustom;
   }
   private void Fill()
   {
    if(mFabrics==null)return;int fill=++mFill;mFabrics.Clear();FabricsShown=0;SavedShown=0;mPicked=null;FabricButtons();string filter=Filter;FabricCategory=filter;if(filter==null)return;bool custom=OnlyCustom;
    List<FabricTag> todo=new List<FabricTag>();
    foreach(string category in Sims3.Metadata.Pattern.GetPatternCategories())if(Fits(category,filter,false))foreach(ResourceKey key in Sims3.Metadata.Pattern.GetPatternsForCategory(category))if(!custom||CustomOnly(key))todo.Add(new FabricTag{Key=key,Category=category});
    try{foreach(ResourceKey key in Sims3.Metadata.ColorInfo.GetColorInfos(global::Sims3.ResourceTypes.kCASColorInfoResourceID)){if(custom&&!CustomOnly(key))continue;Sims3.Metadata.ColorInfo info=Sims3.Metadata.ColorInfo.FromResourceKey(key);if(info==null||info.Fabrics.Length>1)continue;
      Sims3.Metadata.Complate c=CompositorUtil.ColorInfoToComplate(info);if(c==null||c.Key==ResourceKey.kInvalidResourceKey||!Fits(c.Category,filter,info.Favorite))continue;todo.Add(new FabricTag{Key=key,Saved=true,Category=c.Category});}}
    catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("DESIGN_FABRIC_SAVED; "+ex.Message);}
    // Cells are always built in a task: a saved material's swatch waits for ObjectDesigner (Simulator.Sleep), which a click
    // handler cannot do ("Attempting to yield in a non-yielding context").
    WindowBase none=Get(0x31);if(none!=null)none.Visible=todo.Count==0;Bootstrap.Defer(delegate{try{FillFrom(fill,todo,0);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("DESIGN_FABRIC_FILL; "+ex.Message);}});
   }
   private void FillFrom(int fill,List<FabricTag> todo,int start)
   {
    if(fill!=mFill||mModalDialogWindow==null||mModalDialogWindow.Disposed)return;ResourceKey layout=ResourceKey.CreateUILayoutKey("MaterialsGridItem",0u);int end=Math.Min(todo.Count,start+8);
    for(int n=start;n<end;n++){FabricTag tag=todo[n];string category=tag.Category;ResourceKey key=tag.Key;
     try{uint image=tag.Saved?SavedThumb(key):CompositorUtil.GetPatternThumbnail(category,key.InstanceId,null);if(image==0&&!tag.Saved)image=CompositorUtil.GetPatternThumbnail(category,key.InstanceId,Sims3.Metadata.Pattern.GetCompositor(key));
      if(fill!=mFill||mModalDialogWindow==null||mModalDialogWindow.Disposed)return;
      WindowBase cell=UIManager.LoadLayout(layout).GetWindowByExportID(1);if(cell==null)continue;
      CustomContentIcon icon=cell.GetChildByID(34u,false)as CustomContentIcon;if(icon!=null)icon.ContentType=UIUtils.GetCustomContentType(key);
      Window thumb=cell.GetChildByID(32u,false)as Window;ImageDrawable d=thumb==null?null:thumb.Drawable as ImageDrawable;if(d!=null){d.Image=new UIImage(image);thumb.Invalidate();}
      mFabrics.AddItem(new ItemGridCellItem(cell,tag));FabricsShown++;if(tag.Saved)SavedShown++;}
     catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("DESIGN_FABRIC_CELL; "+ex.Message);}}
    if(end<todo.Count)Bootstrap.Defer(delegate{try{FillFrom(fill,todo,end);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("DESIGN_FABRIC_FILL; "+ex.Message);}});
   }
   // A fabric replaces the selected material with a copy of the pattern and its own colours, as ApplyMaterial.
   private void OnFabric(WindowBase sender,ItemGridCellClickEvent e)
   {
    try{FabricTag tag=e.mTag as FabricTag;if(tag==null)return;Audio.StartSound("ui_tertiary_button");mPicked=tag;FabricButtons();string changed=Refabric(mEntry,mNames,mMaterials,mMaterial,tag);if(changed==null)return;
     mResult=changed;LastFabricApplied++;Thumbs();QueueThumbs();SelectColour(0);if(mChanged!=null)mChanged(mResult);}
    catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Create a Style fabric",ex);}
   }
   private static string Refabric(KeyValuePair<string,Dictionary<string,Sims3.Metadata.Complate>> entry,List<string> names,List<Sims3.Metadata.Complate> materials,int material,FabricTag tag)
   {
    if(material<0||material>=materials.Count)return null;Sims3.Metadata.Complate copy;
    if(tag.Saved){Sims3.Metadata.ColorInfo info=Sims3.Metadata.ColorInfo.FromResourceKey(tag.Key);copy=info==null?null:CompositorUtil.ColorInfoToComplate(info);}
    else{Sims3.Metadata.Complate pattern=Sims3.Metadata.Pattern.GetComplate(tag.Key);copy=pattern==null?null:pattern.Clone()as Sims3.Metadata.Complate;}if(copy==null||copy.Key==ResourceKey.kInvalidResourceKey)return null;
    entry.Value[names[material]]=copy;materials[material]=copy;return CompositorUtil.GetPresetString(entry);
   }
   // A saved material's swatch, built as the native bin does (its compositor sent to ObjectDesigner first).
   private static uint SavedThumb(ResourceKey key)
   {
    Sims3.Metadata.ColorInfo info=Sims3.Metadata.ColorInfo.FromResourceKey(key);Sims3.Metadata.Complate c=info==null?null:CompositorUtil.ColorInfoToComplate(info);if(c==null)return 0;
    Sims3.Metadata.TextureCompositor tc=c.CreateTextureCompositor(null,null,0u);if(tc==null)return CompositorUtil.GetPatternThumbnail(c.Category,key.InstanceId,null);
    byte[] data=tc.ExportData(null,null,null);ObjectDesigner.SetNewPattern(c.Name,data);ObjectDesigner.UpdateTextures();for(int n=0;n<200&&ObjectDesigner.IsProcessing;n++)Simulator.Sleep(0u);
    return CompositorUtil.GetPatternThumbnail(c.Category,key.InstanceId,data);
   }
   // Save / Favorites: the selected material becomes a CAS Sims3.Metadata.ColorInfo preset (the same files the CAS keeps); a
   // favourite shows the Favorites list. Delete removes the player's own saved material; Share exports it as the CAS.
   private void SaveFabric(bool favorite)
   {
    if(mMaterial<0||mMaterial>=mMaterials.Count)return;Sims3.Metadata.ColorInfo info=CompositorUtil.ComplateToColorInfo(mMaterials[mMaterial]);if(info==null)return;
    if(favorite){info.Favorite=true;info.FavoriteContentType=0u;}ResourceKey key=info.SaveCASPreset();Bootstrap.Trace("DESIGN_FABRIC_SAVE; favorite="+favorite+"; key="+key);SavedKeys.Add(key);Audio.StartSound("ui_tertiary_button");
    if(favorite&&mCategories!=null){int at=mCategoryTypes.IndexOf("Favorite");if(at>=0&&mCategories.CurrentSelection!=(uint)at){mCategories.CurrentSelection=(uint)at;}}
    Fill();
   }
   internal static readonly List<ResourceKey> SavedKeys=new List<ResourceKey>();internal static int ColourChanges;internal static bool CustomFilter,DeleteEnabled;
   private void DeleteFabric()
   {
    if(mPicked==null||!mPicked.Saved||!ObjectDesigner.IsUserColorInfoPreset(mPicked.Key))return;Sims3.Metadata.ColorInfo.DeletePreset(mPicked.Key);Bootstrap.Trace("DESIGN_FABRIC_DELETE; key="+mPicked.Key);mPicked=null;Fill();
   }
   private void ShareFabric()
   {
    Sims3.Metadata.ColorInfo info=null;if(mPicked!=null&&mPicked.Saved)info=Sims3.Metadata.ColorInfo.FromResourceKey(mPicked.Key);else if(mMaterial>=0&&mMaterial<mMaterials.Count)info=CompositorUtil.ComplateToColorInfo(mMaterials[mMaterial]);if(info==null)return;
    Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(delegate{
     try{string title=Game("Ui/Caption/Global:Share"),cancel=Game("Ui/Caption/Global:Cancel"),done=Game("Ui/Tooltip/CreateAStyle:CreateAStyle");
      List<string> names=TwoStringInputDialog.Show(title,Game("Ui/Caption/Global:ShareDialogPrompt"),Game("Ui/Caption/Global:ShareSecondDialogPrompt"),"","",title,cancel,true);if(names==null)return;
      ProgressDialog.Show(Game("Ui/Caption/Global:Sharing"));bool ok=false;try{CompositorUtil.CreateLargePatternThumbnail(info);ok=info.ShareColorInfo(names[0],names[1],global::Sims3.ResourceTypes.kCASColorInfoResourceID);}finally{ProgressDialog.Close();}
      Bootstrap.Trace("DESIGN_FABRIC_SHARE; ok="+ok);SimpleMessageDialog.Show(done,Game(ok?"Ui/Tooltip/CreateAStyle:PatternShared":"Ui/Tooltip/CreateAStyle:PatternShareFailed"),ModalDialog.PauseMode.PauseTask,new Vector2(-1f,-1f),ok?"ui_cas_save_success":"ui_error","ui_hardwindow_close");}
     catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Create a Style share",ex);}
    }));
   }
   // Bench: the first pattern of the first category on a material, and the pattern's name read back from the result.
   internal static string Refabric(string preset,int material,out string pattern,out string back)
   {
    pattern=back=null;KeyValuePair<string,Dictionary<string,Sims3.Metadata.Complate>> entry=Entry(preset);List<string> names=new List<string>();List<Sims3.Metadata.Complate> found=new List<Sims3.Metadata.Complate>();Materials(entry,names,found);if(material>=found.Count)return null;
    foreach(string category in Sims3.Metadata.Pattern.GetPatternCategories()){if(category=="Old"||category=="InProgress")continue;ResourceKey[] keys=Sims3.Metadata.Pattern.GetPatternsForCategory(category);if(keys.Length==0)continue;
     ResourceKey key=keys[keys.Length/2];pattern=Sims3.Metadata.Pattern.GetComplateName(key);string result=Refabric(entry,names,found,material,new FabricTag{Key=key,Category=category});if(result==null)return null;
     KeyValuePair<string,Dictionary<string,Sims3.Metadata.Complate>> again=Entry(result);Sims3.Metadata.Complate read;if(again.Value!=null&&again.Value.TryGetValue(names[material],out read)&&read!=null)back=read.Name;return result;}
    return null;
   }
   private WindowBase Get(uint id){return mModalDialogWindow==null||mModalDialogWindow.Disposed?null:mModalDialogWindow.GetChildByID(B+id,true);}
   private void Click(uint id,Sims3.Gameplay.Function action){Button b=Get(id)as Button;if(b!=null)b.Click+=delegate(WindowBase s,UIButtonClickEventArgs e){e.Handled=true;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Create a Style window",ex);EndDialog(B+2);}};}
   private void Tabs(){Button swatches=Get(0x22)as Button,wheel=Get(0x23)as Button;if(swatches!=null)swatches.Selected=mPicker.PresetsVisible;if(wheel!=null)wheel.Selected=!mPicker.PresetsVisible;}
   private static Vector3 ToVector(Color c){const float k=1f/255f;return new Vector3(c.Red*k,c.Green*k,c.Blue*k);}
   // Fabric swatch of each material with its current colours (CompositorUtil.GetPatternThumbnail, as the skewer);
   // the material's first colour tints the frame when the game gives no thumbnail.
   private void Thumbs()
   {
    for(int n=0;n<mMaterials.Count;n++){Window w=Get(0x58+(uint)n)as Window;if(w==null)continue;Color[] colors=CompositorUtil.GetPatternColors(mMaterials[n]);uint image=0;
     try{image=CompositorUtil.GetPatternThumbnail(mNames[n],mMaterials[n],false);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("DESIGN_COLOR_THUMB; "+ex.Message);}
     ImageDrawable d=w.Drawable as ImageDrawable;if(image!=0&&d!=null){d.Image=new UIImage(image);w.ShadeColor=new Color(0xffffffff);}else if(colors.Length>0)w.ShadeColor=colors[0];w.Invalidate();}
   }
   private void QueueThumbs(){if(mThumbsQueued)return;mThumbsQueued=true;Bootstrap.Defer(delegate{mThumbsQueued=false;if(mModalDialogWindow==null||mModalDialogWindow.Disposed)return;try{Thumbs();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Trace("DESIGN_COLOR_THUMB; "+ex.Message);}});}
   private void Swatches()
   {
    Color[] colors=CompositorUtil.GetPatternColors(mMaterials[mMaterial]);
    for(int n=0;n<4;n++){Button b=Get(0x60+(uint)n)as Button;if(b!=null){b.Visible=n<colors.Length;b.Selected=n==mColour;}WindowBase s=Get(0x68+(uint)n);if(s!=null&&n<colors.Length){s.ShadeColor=colors[n];s.Invalidate();}}
   }
   private void SelectMaterial(int material)
   {
    if(material<0||material>=mMaterials.Count)return;mMaterial=material;for(int n=0;n<4;n++){Button b=Get(0x50+(uint)n)as Button;if(b!=null)b.Selected=n==material;}
    SelectColour(0);
   }
   private void SelectColour(int colour)
   {
    int count=CompositorUtil.GetPatternColors(mMaterials[mMaterial]).Length;mPicker.Enabled=count>0;if(count==0){mColour=-1;Swatches();return;}if(colour<0||colour>=count)return;mColour=colour;Swatches();
    Vector3 v=CompositorUtil.GetPatternColor(mMaterials[mMaterial],colour);mPainting=true;try{mPicker.StartingColor=v;mPicker.Color=v;}finally{mPainting=false;}
   }
   private void OnColor(Vector3 color)
   {
    if(mPainting||mColour<0)return;ColourChanges++;CompositorUtil.SetPatternColor(mMaterials[mMaterial],mColour,color);Swatches();QueueThumbs();
    mResult=CompositorUtil.GetPresetString(mEntry);if(mChanged!=null&&!string.IsNullOrEmpty(mResult))mChanged(mResult);
   }
   // From a click: the window runs in its own task; done gets the new design or null (cancelled / unchanged).
   internal static void Open(string preset,float x,float y,Action<string> live,Action<string> done)
   {Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(delegate{string picked=null;try{picked=Pick(preset,new Vector2(x,y),live);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Create a Style window",ex);}if(done!=null)done(picked);}));}
   // The recoloured design, or null when cancelled or unchanged. Call from a task (a click opens it through
   // OneShotFunctionTask, as the hair colour window).
   internal static string Pick(string preset,Vector2 center,Action<string> changed)
   {
    if(!EnableModalDialogs||!Editable(preset))return null;using(DesignColorDialog dialog=new DesignColorDialog(preset,center,changed)){dialog.StartModal();return dialog.mOk&&!string.IsNullOrEmpty(dialog.mResult)?dialog.mResult:null;}
   }
  }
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
