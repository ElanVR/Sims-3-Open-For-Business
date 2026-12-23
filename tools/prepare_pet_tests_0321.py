"""Versioned native-boundary doubles, including real single-match removal."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 old=(B/'tests/CatalogIdentityTests0320.cs').read_text(encoding='utf8');s=old
 s=s.replace('public class UIEventArgs{}','public class UIEventArgs{}public class UIValueChangedEventArgs:UIEventArgs{}public delegate void UIEventHandler<T>(WindowBase w,T e);')
 s=s.replace('public WindowBase GetChildByIndex(uint i){return','public static int TreeReads;public WindowBase GetChildByIndex(uint i){TreeReads++;return')
 s=s.replace('public class ItemGrid:Window{','public class Scrollbar:Window{public event UIEventHandler<UIValueChangedEventArgs> ScrollbarValueChange;public void Scroll(){if(ScrollbarValueChange!=null)ScrollbarValueChange(this,new UIValueChangedEventArgs());}}\n public class ItemGrid:Window{public delegate void ItemGridItemRowsChangedCallback();public delegate void ItemGridVisibleSizeChangedCallback();public event ItemGridItemRowsChangedCallback ItemRowsChanged;public event ItemGridVisibleSizeChangedCallback VisibleSizeChanged;public Scrollbar HScrollbar=new Scrollbar(),VScrollbar=new Scrollbar();public int Reads;private void Changed(){if(ItemRowsChanged!=null)ItemRowsChanged();}')
 s=s.replace('Items{get{return new List<ItemGridCellItem>(rows);}}','Items{get{Reads++;return new List<ItemGridCellItem>(rows);}}').replace('rows[i]=item;}','rows[i]=item;Changed();}').replace('rows.Clear();Children.Clear();}','rows.Clear();Children.Clear();Changed();}').replace('rows.Add(item);Add(item.mWin);}','rows.Add(item);Add(item.mWin);Changed();}')
 s=s.replace('public ItemGrid Catalog=new ItemGrid();','private ItemGrid mCatalogGrid=new ItemGrid();public ItemGrid Catalog{get{return mCatalogGrid;}}')
 anchor='  buy.Catalog.Replace(0,new ItemGridCellItem(slot,new BuildBuyProduct(13)));'
 assert anchor in s;s=s.replace(anchor,'''  int idleReads=buy.Catalog.Reads,idleTrees=WindowBase.TreeReads;for(int n=0;n<100;n++)Tick();Check(buy.Catalog.Reads==idleReads,"unchanged catalog causes zero repeated cell enumerations across100ticks");Check(WindowBase.TreeReads==idleTrees,"unchanged catalog causes zero full UI tree traversal");
  buy.Catalog.HScrollbar.Scroll();buy.Catalog.VScrollbar.Scroll();Tick();Check(buy.Catalog.Reads==idleReads+1,"scroll notifications coalesce into one grid refresh");
  buy.Catalog.Visible=false;buy.Catalog.HScrollbar.Scroll();Tick();Check(buy.Catalog.Reads==idleReads+1,"hidden grid is not enumerated");buy.Catalog.Visible=true;Tick();Check(buy.Catalog.Reads==idleReads+2,"showing dirty grid paints once");
'''+anchor)
 (B/'tests/CatalogIdentityTests0321.cs').write_text(s,encoding='utf8')
 s=(B/'tests/PetSelectionTests0320.cs').read_text(encoding='utf8')
 s=s.replace('public enum OutfitCategories { Everyday }','public enum OutfitCategories { Everyday }public class SimOutfit {public SimOutfit(Sims3.SimIFace.ResourceKey key){}}')
 s=s.replace('public class ResetException:Exception {}','public enum ProductVersion{EP5}public enum ThumbnailSize{ExtraLarge}public enum ThumbnailCamera{Body}public struct ResourceKey{public static ResourceKey CreateOutfitKeyFromProductVersion(string n,ProductVersion v){return new ResourceKey();}}public struct ThumbnailKey{public ThumbnailKey(SimOutfit o,int a,ThumbnailSize b,ThumbnailCamera c,uint d){}}public class ResetException:Exception {}')
 s=s.replace('DisplayGender=CASAgeGenderFlags.Male; }','DisplayGender=CASAgeGenderFlags.Male;public string BreedOutfitName;public bool HasBeenDestroyed; }')
 s=s.replace('public class UIButtonClickEventArgs:UIEventArgs {}','public class UIButtonClickEventArgs:UIEventArgs {}public class UIValueChangedEventArgs:UIEventArgs {}public class UIImage:IDisposable{public static int Live,Requests;private bool Dead;public UIImage(){Live++;Requests++;}public void Dispose(){if(Dead)throw new Exception("duplicate image disposal");Dead=true;Live--;}}public class ImageDrawable{public UIImage Image;}')
 s=s.replace('public Rect Area=new Rect(0,0,1920,1080);','public bool Disposed,IgnoreMouse;public uint MockId;public static List<uint> Layers=new List<uint>();public void MoveToFront(){Layers.Add(MockId);}public void Invalidate(){}public Rect Area=new Rect(0,0,1920,1080);')
 s=s.replace('return Children[id];','WindowBase child;if(Children.TryGetValue(id,out child)){child.MockId=id;return child;}return null;')
 s=s.replace('public class Button:WindowBase','public class Window:WindowBase{public object Drawable=new ImageDrawable();}public class Slider:WindowBase{private int V;public int MaxValue;public event Action<WindowBase,UIValueChangedEventArgs> SliderValueChange;public int Value{get{return V;}set{V=value;if(SliderValueChange!=null)SliderValueChange(this,new UIValueChangedEventArgs());}}}\n public class Button:WindowBase')
 s=s.replace('public static WindowBase GetMainWindow(){return new WindowBase();}','public static UIImage GetThumbnailImage(ThumbnailKey key){return new UIImage();}public static WindowBase GetMainWindow(){return new WindowBase();}')
 s=s.replace('public static string LastLayout;','public static bool EnableModalDialogs=true;public static string LastLayout;')
 s=s.replace('uint b=0xd0fcb000;','uint b=layout.EndsWith(".Breed")?0xd0fcb800u:0xd0fcb000u;')
 s=s.replace('mModalDialogWindow.Children.Add(b+0x40,new TextEdit());','mModalDialogWindow.Children.Add(b+0x40,new TextEdit());foreach(uint id in new uint[]{0x700,0x701,0x702,0x703})mModalDialogWindow.Children[b+id]=new Window();for(uint tile=0;tile<9;tile++)mModalDialogWindow.Children[b+0x120+tile]=new Window();mModalDialogWindow.Children[b+0x60]=new Slider();')
 s=s.replace('public class PetBreed {public string Name,OutfitName;}','public class PetBreed {public string Name,OutfitName;public CASAgeGenderFlags Species;}')
 s=s.replace('Name=species+"Breed"+i,OutfitName="Outfit"+i','Species=species,Name=species+"Breed"+i,OutfitName="Outfit"+i')
 anchor='  Console.WriteLine("PASS "+N+" pet selector controller assertions; explicit UI/native doubles, no native render.");'
 assert anchor in s;s=s.replace(anchor,BREED_TESTS+'\n'+anchor)
 (B/'tests/PetSelectionTests0321.cs').write_text(s,encoding='utf8')
 print('Catalog fixture prepared with row/size/scroll events and no-poll regressions.')
BREED_TESTS=r'''
  Reset();UIImage.Requests=0;WindowBase.Layers.Clear();PetBreedDialog picker=(PetBreedDialog)Activator.CreateInstance(typeof(PetBreedDialog),BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{new PetShopDisplay()},null);uint root=0xd0fcb800;
  Check(ModalDialog.LastLayout.EndsWith(".Breed")&&picker.OkayID==root+1,"breed picker separate original layout and modal IDs");Check(UIImage.Live==9&&UIImage.Requests==9,"nine native breed thumbnails without creating world animals");Check(PetOwnership.Created.Count==0,"browsing breeds creates no temporary world pets");
  Check(WindowBase.Layers.IndexOf(root+0x701)<WindowBase.Layers.IndexOf(root+0x100)&&WindowBase.Layers.IndexOf(root+0x100)<WindowBase.Layers.IndexOf(root+0x120),"explicit background button thumbnail draw order");
  Button first=(Button)picker.mModalDialogWindow.GetChildByID(root+0x100,true);first.Press();Check(first.Selected&&((Button)picker.mModalDialogWindow.GetChildByID(root+1,true)).Enabled,"selecting breed enables confirm");Check(UIImage.Requests==9,"selecting same page does not regenerate nine thumbnails");
  ((Slider)picker.mModalDialogWindow.GetChildByID(root+0x60,true)).Value=2;Check(UIImage.Live==2,"last page bounded to two images and releases old nine");
  ((Button)picker.mModalDialogWindow.GetChildByID(root+0x20,true)).Press();Check(UIImage.Live==9&&!((Button)picker.mModalDialogWindow.GetChildByID(root+1,true)).Enabled,"species change resets selection and page");
  Check(((Button)picker.mModalDialogWindow.GetChildByID(root+0x20,true)).Selected,"big dog species icon selected");picker.OnTriggerCancel();picker.Dispose();Check(UIImage.Live==0,"breed cancellation releases every thumbnail");
  Reset();ClothingSimPreview.Closed=true;ModalDialog.Start=delegate(ModalDialog modal){((Button)modal.mModalDialogWindow.GetChildByID(root+0x21,true)).Press();((Button)modal.mModalDialogWindow.GetChildByID(root+0x103,true)).Press();modal.OnTriggerOk();};result=PetSelectionDialog.Choose(new Sim(),new PetShopDisplay(),0,true);Check(result!=null&&result.Species==CASAgeGenderFlags.LittleDog&&result.Breed.OutfitName=="Outfit3","display selection uses original picker then creates only confirmed animal");Check(PetOwnership.Created.Count==1&&UIImage.Live==0,"one confirmed pet and no retained thumbnail resources");
  Reset();ModalDialog.Start=delegate(ModalDialog modal){modal.OnTriggerCancel();};result=PetSelectionDialog.Choose(new Sim(),new PetShopDisplay(),0,true);Check(result==null&&PetOwnership.Created.Count==0&&UIImage.Live==0,"breed cancel preserves display without generating candidate");
  Reset();ModalDialog.Start=delegate(ModalDialog modal){((Button)modal.mModalDialogWindow.GetChildByID(root+0x100,true)).Press();modal.OnTriggerOk();Bootstrap.Generation++;};result=PetSelectionDialog.Choose(new Sim(),new PetShopDisplay(),0,true);Check(result==null&&PetOwnership.Created.Count==0&&UIImage.Live==0,"world change rejects stale confirmed breed before create");
'''
if __name__=='__main__':main()
