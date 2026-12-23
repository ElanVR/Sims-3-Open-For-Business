"""Wire the actual breed picker; keep the stable buy preview lifecycle."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
BREED=r'''
 public sealed class PetBreedDialog:ModalDialog
 {
  private const uint Base=0xd0fcb800;private CASAgeGenderFlags Species;private List<PetBreed> Breeds;private int Page,Index=-1;private bool Drawing,Accepted,Closed;
  private readonly List<UIImage> Images=new List<UIImage>();private readonly List<Window> Pictures=new List<Window>();
  private PetBreedDialog(PetShopDisplay display):base("Elanvr.OpenForBusiness.PetShop.Breed",1,true,PauseMode.PauseSimulator,"OKCancelDialog")
  {
   try{if(mModalDialogWindow==null)throw new InvalidOperationException("Pet breed layout unavailable.");OkayID=Base+1;CancelID=Base+2;SelectedID=CancelID;
    Rect screen=UIManager.GetMainWindow().Area;float x=Math.Max(0,(screen.Width-554)/2),y=Math.Max(0,(screen.Height-570)/2);mModalDialogWindow.Area=new Rect(x,y,x+554,y+570);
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
   if(Closed||Drawing)return;Drawing=true;try{ClearImages();int pages=Math.Max(1,(Breeds.Count+8)/9);Page=Math.Max(0,Math.Min(Page,pages-1));
    for(uint n=0;n<9;n++){int index=Page*9+(int)n;Button tile=Button(0x100+n);Window picture=Child(0x120+n)as Window;tile.Visible=picture.Visible=index<Breeds.Count;if(!tile.Visible)continue;PetBreed breed=Breeds[index];tile.Selected=Index==index;tile.TooltipText=breed.Name;
     SimOutfit outfit=new SimOutfit(ResourceKey.CreateOutfitKeyFromProductVersion(breed.OutfitName,ProductVersion.EP5));ThumbnailKey key=new ThumbnailKey(outfit,-4,ThumbnailSize.ExtraLarge,ThumbnailCamera.Body,(uint)(Species|CASAgeGenderFlags.Adult));UIImage image=UIManager.GetThumbnailImage(key);ImageDrawable drawable=picture.Drawable as ImageDrawable;if(drawable!=null){drawable.Image=image;Pictures.Add(picture);if(image!=null)Images.Add(image);}else if(image!=null)image.Dispose();picture.Invalidate();
    }
    Button(0x20).Selected=Species==CASAgeGenderFlags.Dog;Button(0x21).Selected=Species==CASAgeGenderFlags.LittleDog;Button(0x22).Selected=Species==CASAgeGenderFlags.Cat;Button(3).Enabled=Page>0;Button(4).Enabled=Page+1<pages;Slider slider=Child(0x60)as Slider;slider.MaxValue=Math.Max(1,pages-1);slider.Value=Page;slider.Enabled=pages>1;Button(1).Enabled=Index>=0&&Index<Breeds.Count;
   }finally{Drawing=false;}
  }
  private void Accept(){if(Index<0||Index>=Breeds.Count)return;Accepted=true;EndDialog(OkayID);}public override void OnTriggerOk(){Accept();}public override void OnTriggerCancel(){Accepted=false;EndDialog(CancelID);}
  public override void Dispose(){if(!Closed){Closed=true;ClearImages();}base.Dispose();}
  public static PetBreed Choose(PetShopDisplay display){if(!ModalDialog.EnableModalDialogs||display==null||display.HasBeenDestroyed)return null;int generation=Bootstrap.Generation;using(PetBreedDialog dialog=new PetBreedDialog(display)){dialog.StartModal();return dialog.Accepted&&Bootstrap.Ready&&generation==Bootstrap.Generation&&!display.HasBeenDestroyed&&dialog.Index>=0&&dialog.Index<dialog.Breeds.Count?dialog.Breeds[dialog.Index]:null;}}
 }
'''
def main():
 p=B/'ui/pets/PetSelectionDialog.cs';s=p.read_text(encoding='utf8');old='    Viewer=new ClothingSimPreview(Child(0x50),Child(0x58));';assert old in s
 s=s.replace(old,old+'''
    // LAYO is front-to-back. Establish runtime order explicitly as in uniforms.
    foreach(uint id in new uint[]{0x700,0x702,0x701,0x50,0x58,8,0x20,0x21,0x22,0x30,0x31,0x42,3,4,5,0x41,0x40,6,1,2}){WindowBase child=Child(id);if(child!=null)child.MoveToFront();}for(uint n=0;n<9;n++)Child(0x100+n).MoveToFront();''')
 old='{int generation=Bootstrap.Generation;using(PetSelectionDialog dialog=new PetSelectionDialog(display,price,displayOnly))'
 new='''{int generation=Bootstrap.Generation;if(displayOnly){PetBreed breed=PetBreedDialog.Choose(display);if(breed==null||!Bootstrap.Ready||generation!=Bootstrap.Generation)return null;PetOwnershipData animal=PetOwnership.Create(breed.Species,CASAgeGenderFlags.Adult,display.DisplayGender,breed);if(animal==null)return null;if(!Bootstrap.Ready||generation!=Bootstrap.Generation||display.HasBeenDestroyed){PetOwnership.Discard(animal);return null;}LastBreedOutfit=breed.OutfitName;LastBreedName=breed.Name;return animal;}using(PetSelectionDialog dialog=new PetSelectionDialog(display,price,displayOnly))'''
 assert old in s;s=s.replace(old,new);s=s.rsplit('\n}',1)[0]+BREED+'\n}\n';p.write_text(s,encoding='utf8')
 print('Native breed thumbnails, species icons, paging/slider and confirmation wired.')
if __name__=='__main__':main()
