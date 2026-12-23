"""Replace only the buyer modal; preserve the accepted shopkeeper breed dialog."""
from pathlib import Path
import json
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3')
def main():
 contract=json.loads((O/'ui/contract.json').read_text());palette=json.loads((O/'ui/manifest.json').read_text())['palette']
 code=r''' public sealed class PetSelectionDialog:ModalDialog
 {
  private const uint Base=0xd0fcb000;
  private static readonly uint[] Order={/*ORDER*/};
  private static readonly uint[] Colors={/*COLORS*/};
  private static readonly ulong[] Swatches={/*SWATCHES*/};
  private static readonly string[] Headings={"Elegir una raza","Colores y marcas del pelaje","Cambiar cuerpo y cara","Personalidad"};
  private static readonly string[] BodyNames={"Mascota completa","Cuerpo","Facciones completas","Cejas y ojos","Hocico y mandíbula","Orejas","Colas"};
  private static readonly uint[] BodyMasks={0,0xe400,0xc0,0x101,0x1f0206,0x10,0x8000};
  private static readonly string[] Axes={"Genio","Bobo","Híper","Perezoso","Independiente","Cariñoso","Agresivo","Cobarde","Cochino","Delicado"};
  private static readonly string[] Signs={"Aries","Tauro","Géminis","Cáncer","Leo","Virgo","Libra","Escorpio","Sagitario","Capricornio","Acuario","Piscis"};
  private readonly Dictionary<uint,WindowBase> Controls=new Dictionary<uint,WindowBase>();
  private readonly Dictionary<uint,UIImage> Images=new Dictionary<uint,UIImage>();
  private readonly List<PetOwnershipData> Candidates=new List<PetOwnershipData>();
  private ClothingSimPreview Viewer;private PetOwnershipData Current,Selected;private PetCustomization Style=new PetCustomization();private SimOutfit CreateThumbnail;
  private List<PetBreed> Breeds=new List<PetBreed>();private List<CASPart> Marks=new List<CASPart>(),FilteredMarks=new List<CASPart>();private List<PetMorphChoice> Morphs=new List<PetMorphChoice>();
  private CASAgeGenderFlags Species,Age=CASAgeGenderFlags.Adult,Gender;
  private int Step,BreedPage,Index,Serial,BuildRunning,PalettePage,LayerPage,LayerIndex=-1,MarkPage,BodySection,BodyPage;
  private bool Closed,Creating,Accepted,Drawing,ChoosingMark,PreviewClosed,InitialFraming;private string BreedPaint,MarkPaint,BodyPaint,PalettePaint;
  private readonly int Price;private readonly bool DisplayOnly;private readonly CASAgeGenderFlags DisplaySpecies;
  public static string LastBreedOutfit,LastBreedName;
  private PetSelectionDialog(PetShopDisplay display,int price,bool displayOnly):base("Elanvr.OpenForBusiness.PetShop.Select",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   Price=price;DisplayOnly=displayOnly;DisplaySpecies=display.Species;Gender=display.DisplayGender;
   try{
    if(mModalDialogWindow==null)throw new InvalidOperationException("Pet purchase layout unavailable.");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
    Rect screen=UIManager.GetMainWindow().Area;float x=Math.Max(0,(screen.Width-774)/2),y=Math.Max(0,(screen.Height-548)/2);mModalDialogWindow.Area=new Rect(x,y,x+774,y+548);
    foreach(uint id in Order){WindowBase child=mModalDialogWindow.GetChildByID(Base+id,true);if(child==null)throw new InvalidOperationException("Missing pet purchase control "+id);Controls.Add(id,child);child.MoveToFront();}
    Viewer=new ClothingSimPreview(Child(0x50),Child(0x58));
    Hook(1,Accept);Hook(2,OnTriggerCancel);Hook(3,delegate{ChangeBreedPage(BreedPage-1);});Hook(4,delegate{ChangeBreedPage(BreedPage+1);});
    Hook(0x20,delegate{SetSpecies(CASAgeGenderFlags.Dog,null);});Hook(0x21,delegate{SetSpecies(CASAgeGenderFlags.LittleDog,null);});Hook(0x22,delegate{SetSpecies(CASAgeGenderFlags.Cat,null);});
    Hook(0x30,delegate{SetGender(CASAgeGenderFlags.Male);});Hook(0x31,delegate{SetGender(CASAgeGenderFlags.Female);});Hook(0x32,delegate{SetAge(CASAgeGenderFlags.Adult);});Hook(0x33,delegate{SetAge(CASAgeGenderFlags.Elder);});
    for(uint n=0;n<4;n++){int page=(int)n;Hook(0x80+n,delegate{Step=page;Draw();});int tile=(int)n;Hook(0x100+n,delegate{int next=BreedPage*4+tile;if(next>Breeds.Count)return;Index=next;Style=new PetCustomization();LayerIndex=-1;LayerPage=0;Generate();});}
    Hook(0x70,delegate{Viewer.AdjustPetView(-.25f,0);});Hook(0x71,delegate{Viewer.AdjustPetView(.25f,0);});Hook(0x72,delegate{Viewer.AdjustPetView(0,-.1f);});Hook(0x73,delegate{Viewer.AdjustPetView(0,.1f);});
    for(uint n=0;n<5;n++){int color=(int)n;Hook(0x200+n,delegate{ApplyColor((PalettePage*5+color)%Colors.Length);});int kind=(int)n;Hook(0x210+n,delegate{if(!PetOwnership.FurStyleAvailable(Species,Age,Gender,kind))return;Style.FurStyle=kind;Generate();});}
    Hook(0x205,delegate{PalettePage=(PalettePage+1)%((Colors.Length+4)/5);Draw();});
    Hook(0x230,delegate{if(ChoosingMark){ChoosingMark=false;Draw();}else OpenMarkings();});Hook(0x231,delegate{MoveLayer(1);});Hook(0x232,delegate{MoveLayer(-1);});Hook(0x233,DeleteLayer);
    for(uint n=0;n<4;n++){int row=(int)n;Hook(0x220+n,delegate{LayerIndex=row==0?-1:LayerPage*3+row-1;Draw();});}
    for(uint n=0;n<9;n++){int tile=(int)n;Hook(0x250+n,delegate{AddMark(MarkPage*9+tile);});}
    Hook(0x261,delegate{MarkPage=Math.Max(0,MarkPage-1);Draw();});Hook(0x262,delegate{MarkPage=Math.Min(Math.Max(0,(FilteredMarks.Count-1)/9),MarkPage+1);Draw();});
    for(uint n=0;n<7;n++){int section=(int)n;Hook(0x300+n,delegate{BodySection=section;BodyPage=0;RefreshMorphs();Draw();});}
    for(uint n=0;n<6;n++){int pair=(int)n;Hook(0x310+n,delegate{SetMorph(pair/2,pair%2);});}
    Hook(0x341,delegate{BodyPage=Math.Max(0,BodyPage-1);Draw();});Hook(0x342,delegate{BodyPage=Math.Min(Math.Max(0,(Morphs.Count-1)/3),BodyPage+1);Draw();});
    for(uint n=0;n<15;n++){int option=(int)n;Hook(0x400+n,delegate{Style.Personality[option/3]=option%3;Generate();});}
    for(uint n=0;n<12;n++){int sign=(int)n;Hook(0x450+n,delegate{Style.Zodiac=sign;Generate();});}
    SliderHook(0x60,delegate(int value){BreedPage=value;Draw();});SliderHook(0x260,delegate(int value){MarkPage=value;Draw();});SliderHook(0x340,delegate(int value){BodyPage=value;Draw();});SliderHook(0x290,delegate(int value){LayerPage=value;Draw();});
    SliderHook(0x291,delegate(int value){if(!EditableLayer())return;Style.ReplaceLayers=true;Style.Layers[LayerIndex].Opacity=value/100f;Generate();});
    for(uint n=0;n<3;n++){int row=(int)n;SliderHook(0x320+n,delegate(int value){SetMorph(row,value/100f);});}
    TextEdit name=Child(0x40)as TextEdit;name.MaxTextLength=32;name.AcceptsReturn=false;name.Caption=OFBLocalization.Text("Introducir nombre");name.TextChange+=delegate(WindowBase w,UITextChangeEventArgs e){if(!Closed)Draw();};
    Set(8,OFBLocalization.Text("Comprar una mascota"));Set(0x285,OFBLocalization.Text("Ayuda de capas del pelaje"));Set(0x292,OFBLocalization.Text("Opacidad"));
    Tip(1,OFBLocalization.Text("Aceptar")+" · "+OFBLocalization.Text("Precio: §{0}",Price));Tip(2,OFBLocalization.Text("Cancelar"));
    Tip(0x20,OFBLocalization.Text("Perro grande"));Tip(0x21,OFBLocalization.Text("Perro pequeño"));Tip(0x22,OFBLocalization.Text("Gato"));Tip(0x30,OFBLocalization.Text("Macho"));Tip(0x31,OFBLocalization.Text("Hembra"));Tip(0x32,OFBLocalization.Text("Adulto"));Tip(0x33,OFBLocalization.Text("Anciano"));
    Tip(0x230,OFBLocalization.Text("Añadir una nueva capa"));Tip(0x231,OFBLocalization.Text("Mover capa arriba"));Tip(0x232,OFBLocalization.Text("Mover capa abajo"));Tip(0x233,OFBLocalization.Text("Borrar capa seleccionada"));
    for(uint n=0;n<4;n++)Tip(0x80+n,OFBLocalization.Text(Headings[n]));for(uint n=0;n<7;n++)Tip(0x300+n,OFBLocalization.Text(BodyNames[n]));
    for(uint n=0;n<12;n++)Tip(0x450+n,OFBLocalization.Text(Signs[n]));for(uint n=0;n<10;n++)Set(0x430+n,OFBLocalization.Text(Axes[n]));
    UiFontGuard.Prepare(mModalDialogWindow);SetSpecies(PetOwnership.SpeciesAllowed(display.PreferredSpecies)?display.PreferredSpecies:display.Species,display.BreedOutfitName);
   }catch{Dispose();throw;}
  }
  private WindowBase Child(uint id){WindowBase child;return Controls.TryGetValue(id,out child)?child:null;}
  private Button Button(uint id){return Child(id)as Button;}
  private void Set(uint id,string text){WindowBase w=Child(id);if(w!=null)w.Caption=text;}
  private void Tip(uint id,string text){WindowBase w=Child(id);if(w!=null)w.TooltipText=text;}
  private void Visible(uint id,bool value){WindowBase w=Child(id);if(w!=null)w.Visible=value;}
  private void Enabled(uint id,bool value){WindowBase w=Child(id);if(w!=null)w.Enabled=value;}
  private void Hook(uint id,Sims3.Gameplay.Function action){Button button=Button(id);if(button!=null)button.Click+=delegate(WindowBase w,UIButtonClickEventArgs e){e.Handled=true;if(Closed)return;try{action();}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection",ex);OnTriggerCancel();}};}
  private void SliderHook(uint id,Action<int> action){Slider slider=Child(id)as Slider;if(slider!=null)slider.SliderValueChange+=delegate(WindowBase w,UIValueChangedEventArgs e){if(!Closed&&!Drawing)action(slider.Value);};}
  private void SliderValue(uint id,int maximum,int value){Slider slider=Child(id)as Slider;if(slider==null)return;slider.MaxValue=Math.Max(1,maximum);slider.Value=Math.Max(0,Math.Min(maximum,value));slider.Enabled=maximum>0;}
  private string Name{get{string value=Child(0x40)==null?null:Child(0x40).Caption;return String.IsNullOrEmpty(value)||value.Trim()==OFBLocalization.Text("Introducir nombre")?"":value.Trim();}}
  private void SetSpecies(CASAgeGenderFlags species,string wanted)
  {if(DisplayOnly&&(DisplaySpecies==CASAgeGenderFlags.Cat)!=(species==CASAgeGenderFlags.Cat))return;Species=species;Breeds=PetOwnership.Breeds(species);Index=0;for(int n=0;n<Breeds.Count;n++)if(Breeds[n].OutfitName==wanted)Index=n+1;BreedPage=Index/4;Style=new PetCustomization();CreateThumbnail=null;LayerIndex=-1;LayerPage=0;ChoosingMark=false;RefreshCatalogs();Generate();}
  private void SetAge(CASAgeGenderFlags age){if(Age==age)return;Age=age;Style.Template=null;CreateThumbnail=null;RefreshCatalogs();Generate();}
  private void SetGender(CASAgeGenderFlags gender){if(Gender==gender)return;Gender=gender;Style.Template=null;CreateThumbnail=null;RefreshCatalogs();Generate();}
  private void RefreshCatalogs(){Marks=PetOwnership.CoatChoices(Species,Age,Gender);FilteredMarks=Marks;MarkPage=0;RefreshMorphs();BreedPaint=MarkPaint=BodyPaint=null;}
  private void RefreshMorphs(){Morphs=PetOwnership.MorphChoices(Species|Age|Gender,BodyMasks[BodySection]);BodyPaint=null;}
  private void ChangeBreedPage(int page){BreedPage=Math.Max(0,Math.Min(Breeds.Count/4,page));Draw();}
  private PetBreed Breed{get{return Index>0&&Index<=Breeds.Count?Breeds[Index-1]:null;}}
  private string BreedName(int index){return index==0?OFBLocalization.Text(Species==CASAgeGenderFlags.Cat?"Crear un gato":"Crear un perro"):Breeds[index-1].Name;}
  private void Generate()
  {
   if(Closed)return;int serial=++Serial,generation=Bootstrap.Generation;CASAgeGenderFlags species=Species,age=Age,gender=Gender;PetBreed breed=Breed;PetCustomization settings=Style.Copy();Current=null;Creating=true;Draw();
   Bootstrap.Defer(delegate{
    PetOwnershipData created=null;
    try{
     if(Closed||serial!=Serial||!Bootstrap.Ready||generation!=Bootstrap.Generation)return;
     BuildRunning++;try{created=PetOwnership.BuildCandidate(species,age,gender,breed,settings);}finally{BuildRunning--;}
     if(created==null)return;Candidates.Add(created);if(Closed||serial!=Serial||!Bootstrap.Ready||generation!=Bootstrap.Generation)return;
     Current=created;SimOutfit outfit=created.Pet.GetOutfit(OutfitCategories.Everyday,0);if(Style.Template==null)Style.Template=outfit;if(CreateThumbnail==null){CreateThumbnail=outfit;BreedPaint=null;}if(!Style.ReplaceLayers)Style.Layers=PetOwnership.ReadCoatLayers(outfit);
     if(Style.Zodiac<0){int sign=(int)created.Pet.Zodiac;Style.Zodiac=sign>=0&&sign<12?sign:0;}
     Viewer.Show(created.Pet,outfit);if(!InitialFraming){Viewer.AdjustPetView(0,-.4f);InitialFraming=true;}BodyPaint=null;
    }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("PetSelection.Generate",ex);}
    finally{if(serial==Serial){Creating=false;if(!Closed)Draw();}Cleanup();}
   });
  }
  private bool EditableLayer(){return !Creating&&Current!=null&&LayerIndex>=0&&LayerIndex<Style.Layers.Count;}
  private void ApplyColor(int index){if(Creating||Current==null)return;if(LayerIndex<0){Style.TintBase=true;Style.BaseColor=Colors[index];}else if(EditableLayer()){Style.ReplaceLayers=true;Style.Layers[LayerIndex].Tint=true;Style.Layers[LayerIndex].Color=Colors[index];}else return;Generate();}
  private void MoveLayer(int direction){if(!EditableLayer())return;int next=LayerIndex+direction;if(next<0||next>=Style.Layers.Count)return;Style.ReplaceLayers=true;PetCoatLayer value=Style.Layers[LayerIndex];Style.Layers.RemoveAt(LayerIndex);Style.Layers.Insert(next,value);LayerIndex=next;LayerPage=next/3;Generate();}
  private void DeleteLayer(){if(!EditableLayer())return;Style.ReplaceLayers=true;Style.Layers.RemoveAt(LayerIndex);LayerIndex=Math.Min(LayerIndex,Style.Layers.Count-1);LayerPage=Math.Max(0,LayerIndex/3);Generate();}
  private void OpenMarkings(){if(Creating||Current==null)return;MarkPage=0;ChoosingMark=true;MarkPaint=null;Draw();}
  private void AddMark(int index){if(Creating||Current==null||index<0||index>=FilteredMarks.Count)return;Style.ReplaceLayers=true;Style.Layers.Add(new PetCoatLayer{Part=FilteredMarks[index]});LayerIndex=Style.Layers.Count-1;LayerPage=LayerIndex/3;ChoosingMark=false;Generate();}
  private float MorphValue(PetMorphChoice choice){float value;if(Style.Blends.TryGetValue(choice.Key,out value))return value;SimOutfit source=Style.Template;if(source!=null)foreach(SimOutfit.BlendInfo blend in source.Blends)if(blend.key==choice.Key)return blend.amount;return 0;}
  private void SetMorph(int row,float value){int index=BodyPage*3+row;if(index<0||index>=Morphs.Count)return;Style.Blends[Morphs[index].Key]=Math.Max(0,Math.Min(1,value));Generate();}
  private void Picture(uint id,UIImage image)
  {Window window=Child(id)as Window;ImageDrawable drawable=window==null||window.Disposed?null:window.Drawable as ImageDrawable;UIImage previous;if(Images.TryGetValue(id,out previous)){if(drawable!=null)drawable.Image=null;previous.Dispose();Images.Remove(id);}if(drawable==null){if(image!=null)image.Dispose();return;}drawable.Image=image;if(image!=null)Images.Add(id,image);window.IgnoreMouse=true;window.Invalidate();}
  private void DrawBreeds()
  {
   string paint=Species+"|"+Age+"|"+Gender+"|"+BreedPage;bool repaint=BreedPaint!=paint;BreedPaint=paint;
   for(uint n=0;n<4;n++){int index=BreedPage*4+(int)n;bool exists=index<=Breeds.Count;foreach(uint id in new[]{0x100+n,0x120+n,0x140+n,0x180+n})Visible(id,exists);Button(0x100+n).Selected=index==Index;if(!exists){if(repaint)Picture(0x120+n,null);continue;}Set(0x140+n,BreedName(index));Tip(0x100+n,BreedName(index));if(!repaint)continue;
    PetBreed breed=index==0?null:Breeds[index-1];SimOutfit outfit=breed==null?CreateThumbnail:new SimOutfit(ResourceKey.CreateOutfitKeyFromProductVersion(breed.OutfitName,ProductVersion.EP5));Picture(0x120+n,outfit==null?null:UIManager.GetThumbnailImage(new ThumbnailKey(outfit,-4,ThumbnailSize.ExtraLarge,ThumbnailCamera.Body,(uint)(Species|Age))));
   }
   SliderValue(0x60,Breeds.Count/4,BreedPage);Enabled(3,BreedPage>0);Enabled(4,(BreedPage+1)*4<=Breeds.Count);
  }
  private void DrawCoat()
  {
   string palette=PalettePage.ToString();for(uint n=0;n<5;n++){int index=PalettePage*5+(int)n;bool exists=index<Colors.Length;Visible(0x200+n,exists);Visible(0x280+n,exists);if(!exists)continue;uint color=LayerIndex<0?Style.BaseColor:LayerIndex<Style.Layers.Count?Style.Layers[LayerIndex].Color:0;Button(0x200+n).Selected=color==Colors[index];Enabled(0x200+n,!Creating&&Current!=null);Tip(0x200+n,OFBLocalization.Text("Elige el color básico del pelaje de tu mascota"));if(palette!=PalettePaint)Picture(0x280+n,UIManager.LoadUIImage(new ResourceKey(Swatches[index],0x2f7d0004,0)));}PalettePaint=palette;
   string[] furNames={"Pelaje suave","Pelaje greñudo","Pelaje suelto","Pelaje mullido","Pelaje rizado"};for(uint n=0;n<5;n++){Button(0x210+n).Selected=Style.FurStyle==(int)n;Enabled(0x210+n,!Creating&&PetOwnership.FurStyleAvailable(Species,Age,Gender,(int)n));Tip(0x210+n,OFBLocalization.Text(furNames[n]));}
   Visible(0x285,!ChoosingMark&&LayerIndex<0);Visible(0x291,!ChoosingMark&&EditableLayer());Visible(0x292,!ChoosingMark&&EditableLayer());SliderValue(0x291,100,EditableLayer()?(int)(Style.Layers[LayerIndex].Opacity*100):100);
   for(uint n=0;n<4;n++){Visible(0x220+n,!ChoosingMark);Visible(0x240+n,!ChoosingMark);int index=LayerPage*3+(int)n-1;bool exists=n==0||index<Style.Layers.Count;Visible(0x220+n,!ChoosingMark&&exists);Visible(0x240+n,!ChoosingMark&&exists);if(!exists)continue;Set(0x240+n,n==0?OFBLocalization.Text("Pelaje base"):OFBLocalization.Text("Seleccionar capa")+" "+(index+1));Button(0x220+n).Selected=n==0?LayerIndex<0:LayerIndex==index;Enabled(0x220+n,!Creating);}
   Visible(0x290,!ChoosingMark);SliderValue(0x290,Math.Max(0,(Style.Layers.Count-1)/3),LayerPage);
   Enabled(0x230,!Creating&&Current!=null);Enabled(0x231,EditableLayer()&&LayerIndex<Style.Layers.Count-1);Enabled(0x232,EditableLayer()&&LayerIndex>0);Enabled(0x233,EditableLayer());
   string paint=Species+"|"+Age+"|"+Gender+"|"+MarkPage;bool repaint=MarkPaint!=paint;MarkPaint=paint;
   for(uint n=0;n<9;n++){int index=MarkPage*9+(int)n;bool exists=ChoosingMark&&index<FilteredMarks.Count;Visible(0x250+n,exists);Visible(0x270+n,exists);if(!exists){if(repaint)Picture(0x270+n,null);continue;}if(repaint){CASPart part=FilteredMarks[index];Picture(0x270+n,UIManager.GetThumbnailImage(new ThumbnailKey(part.Key,(uint)part.BodyType,(uint)(Species|Age|Gender),ThumbnailSize.Large)));}Button(0x250+n).Selected=false;}
   foreach(uint id in new uint[]{0x260,0x261,0x262,0x263})Visible(id,ChoosingMark);SliderValue(0x260,Math.Max(0,(FilteredMarks.Count-1)/9),MarkPage);Enabled(0x261,MarkPage>0);Enabled(0x262,(MarkPage+1)*9<FilteredMarks.Count);Set(0x263,OFBLocalization.Text("Elige un tipo de marcas"));
  }
  private void DrawBody()
  {
   for(uint n=0;n<7;n++)Button(0x300+n).Selected=BodySection==(int)n;
   for(uint n=0;n<3;n++){int index=BodyPage*3+(int)n;bool exists=index<Morphs.Count;Visible(0x320+n,exists);Visible(0x310+n*2,exists);Visible(0x311+n*2,exists);if(!exists)continue;SliderValue(0x320+n,100,(int)(MorphValue(Morphs[index])*100));Tip(0x320+n,OFBLocalization.Text(BodyNames[BodySection])+" "+(index+1));Set(0x310+n*2,"−");Set(0x311+n*2,"+");}
   SliderValue(0x340,Math.Max(0,(Morphs.Count-1)/3),BodyPage);Enabled(0x341,BodyPage>0);Enabled(0x342,(BodyPage+1)*3<Morphs.Count);
   string paint=Current==null?"none":Current.Pet.SimDescriptionId.ToString();if(BodyPaint!=paint){BodyPaint=paint;Picture(0x330,Current==null?null:UIManager.GetThumbnailImage(new ThumbnailKey(Current.Pet.GetOutfit(OutfitCategories.Everyday,0),-4,ThumbnailSize.ExtraLarge,ThumbnailCamera.Body,(uint)(Species|Age))));}
  }
  private void Draw()
  {
   if(Closed||Drawing||mModalDialogWindow==null)return;Drawing=true;
   try{
    foreach(KeyValuePair<uint,WindowBase> entry in Controls){uint id=entry.Key;if(id>=0x100&&id<=0x4ff)entry.Value.Visible=(id>>8)==(uint)(Step+1);}
    for(uint n=0;n<4;n++){Visible(0x800+n,Step==(int)n);Button(0x80+n).Selected=Step==(int)n;}Set(0x42,OFBLocalization.Text(Headings[Step]));Child(0x42).Area=new Rect(Step==2?470:411,121,732,153);Visible(3,Step==0);Visible(4,Step==0);Visible(0x60,Step==0);
    Button(0x20).Selected=Species==CASAgeGenderFlags.Dog;Button(0x21).Selected=Species==CASAgeGenderFlags.LittleDog;Button(0x22).Selected=Species==CASAgeGenderFlags.Cat;Button(0x30).Selected=Gender==CASAgeGenderFlags.Male;Button(0x31).Selected=Gender==CASAgeGenderFlags.Female;Button(0x32).Selected=Age==CASAgeGenderFlags.Adult;Button(0x33).Selected=Age==CASAgeGenderFlags.Elder;
    Enabled(1,Current!=null&&!Creating&&Name.Length>0);if(Step==0)DrawBreeds();else if(Step==1)DrawCoat();else if(Step==2)DrawBody();else{for(uint n=0;n<15;n++)Button(0x400+n).Selected=Style.Personality[n/3]==(int)(n%3);for(uint n=0;n<12;n++){Button(0x450+n).Selected=Style.Zodiac==(int)n;Visible(0x481+n,Style.Zodiac==(int)n);}Set(0x470,Style.Zodiac>=0&&Style.Zodiac<12?OFBLocalization.Text(Signs[Style.Zodiac]):"");}
   }finally{Drawing=false;}
  }
  private void Accept(){if(Current==null||Creating||Closed||Name.Length==0)return;Current.Pet.FirstName=Name;Selected=Current;Accepted=true;PetBreed breed=Breed;LastBreedOutfit=breed==null?null:breed.OutfitName;LastBreedName=breed==null?null:breed.Name;EndDialog(OkayID);}
  public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  private void Cleanup(){if(!Closed||!PreviewClosed||BuildRunning!=0)return;foreach(PetOwnershipData candidate in Candidates)if(candidate!=Selected)PetOwnership.Discard(candidate);Candidates.Clear();Style.Template=null;CreateThumbnail=null;}
  public override void Dispose()
  {if(!Closed){Closed=true;Serial++;foreach(uint id in new List<uint>(Images.Keys))Picture(id,null);ClothingSimPreview viewer=Viewer;Viewer=null;if(viewer!=null){viewer.Dispose();viewer.AfterClose(delegate{PreviewClosed=true;Cleanup();});}else{PreviewClosed=true;Cleanup();}}base.Dispose();}
  public static PetOwnershipData Choose(Sim buyer,PetShopDisplay display,int price,bool displayOnly)
  {int generation=Bootstrap.Generation;if(displayOnly){PetBreed breed=PetBreedDialog.Choose(display);if(breed==null||!Bootstrap.Ready||generation!=Bootstrap.Generation)return null;PetOwnershipData animal=PetOwnership.Create(breed.Species,CASAgeGenderFlags.Adult,display.DisplayGender,breed);if(animal==null)return null;if(!Bootstrap.Ready||generation!=Bootstrap.Generation||display.HasBeenDestroyed){PetOwnership.Discard(animal);return null;}LastBreedOutfit=breed.OutfitName;LastBreedName=breed.Name;return animal;}using(PetSelectionDialog dialog=new PetSelectionDialog(display,price,displayOnly)){dialog.StartModal();if(!dialog.Accepted||!Bootstrap.Ready||generation!=Bootstrap.Generation){dialog.Selected=null;return null;}return dialog.Selected;}}
 }
'''
 code=code.replace('/*ORDER*/',','.join(hex(i)for i in contract['drawing_order'])).replace('/*COLORS*/',','.join(hex(i['color'])+'u'for i in palette)).replace('/*SWATCHES*/',','.join(hex(i['key'])+'UL'for i in palette))
 p=B/'ui/pets/PetSelectionDialog.cs';s=p.read_text(encoding='utf8');a=s.index(' public sealed class PetSelectionDialog:');z=s.index(' public sealed class PetBreedDialog:',a);p.write_text(s[:a]+code+s[z:],encoding='utf8')
 p=B/'ui/shared/sim_preview/scripts/ClothingSimPreview.cs';s=p.read_text(encoding='utf8');marker='  public void Camera(int mode)'
 if 'public void AdjustPetView('not in s:
  i=s.index(marker);s=s[:i]+'''  // The imported pet camera widget operates this existing scene only.
  public void AdjustPetView(float yaw,float zoom)
  {if(!Alive||mDesired==null||(mDesired.Flags&CASAgeGenderFlags.SpeciesMask)==CASAgeGenderFlags.Human)return;mYaw+=yaw;mZoom=Math.Max(.5f,Math.Min(2f,mZoom+zoom));Frame();}
'''+s[i:];p.write_text(s,encoding='utf8')
 print('Four-page buyer controller integrated; original shopkeeper dialog preserved.')
if __name__=='__main__':main()
