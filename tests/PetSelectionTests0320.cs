using System;
using System.Collections.Generic;
using System.Reflection;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.SimIFace;
using Sims3.UI;

namespace Sims3.Gameplay { public delegate void Function(); }
namespace Sims3.Gameplay.Actors { public class Sim {} }
namespace Sims3.Gameplay.CAS {
 public enum OutfitCategories { Everyday }
 public class SimDescription { public string FirstName="NativePet";public object Outfit=new object();public object GetOutfit(OutfitCategories c,int i){return Outfit;} }
}
namespace Sims3.SimIFace {
 [Flags]public enum CASAgeGenderFlags { Cat=1,LittleDog=2,Dog=4,Male=8,Female=16,Adult=32 }
 public class ResetException:Exception {}
}
namespace Sims3.SimIFace.CAS { }
namespace Sims3.Gameplay.Objects.ElanvrBusiness {
 public class PetShopDisplay { public CASAgeGenderFlags Species=CASAgeGenderFlags.Cat,PreferredSpecies,DisplayGender=CASAgeGenderFlags.Male; }
}
namespace Sims3.UI {
 public struct Rect {public float Left,Top,Right,Bottom;public Rect(float l,float t,float r,float b){Left=l;Top=t;Right=r;Bottom=b;}public float Width{get{return Right-Left;}}public float Height{get{return Bottom-Top;}}}
 public class UIEventArgs {public bool Handled;}
 public class UITextChangeEventArgs:UIEventArgs {}
 public class UIButtonClickEventArgs:UIEventArgs {}
 public class WindowBase {
  public Rect Area=new Rect(0,0,1920,1080);public bool Visible=true,Enabled=true;public virtual string Caption{get;set;}public string TooltipText;public Dictionary<uint,WindowBase> Children=new Dictionary<uint,WindowBase>();
  public WindowBase GetChildByID(uint id,bool recursive){return Children[id];}
 }
 public class Button:WindowBase {public bool Selected;public event Action<WindowBase,UIButtonClickEventArgs> Click;public void Press(){if(Click!=null)Click(this,new UIButtonClickEventArgs());}}
 public class TextEdit:WindowBase {public int MaxTextLength;public bool AcceptsReturn;public event Action<WindowBase,UITextChangeEventArgs> TextChange;private string Text="";public override string Caption{get{return Text;}set{Text=value;if(TextChange!=null)TextChange(this,new UITextChangeEventArgs());}}}
 public static class UIManager {public static WindowBase GetMainWindow(){return new WindowBase();}}
 public class ModalDialog:IDisposable {
  public enum PauseMode { PauseSimulator }
  public WindowBase mModalDialogWindow=new WindowBase();public uint OkayID,CancelID,SelectedID;public static string LastLayout;public static Action<ModalDialog> Start;public bool Ended,Disposed;
  public ModalDialog(string layout,int n,bool flag,PauseMode pause,string kind){LastLayout=layout;uint b=0xd0fcb000;uint[] buttons={1,2,3,4,0x20,0x21,0x22,0x30,0x31,0x100,0x101,0x102,0x103,0x104,0x105,0x106,0x107,0x108};foreach(uint id in buttons)mModalDialogWindow.Children.Add(b+id,new Button());uint[] texts={5,6,8,0x41,0x42,0x50,0x58};foreach(uint id in texts)mModalDialogWindow.Children.Add(b+id,new WindowBase{Caption=""});mModalDialogWindow.Children.Add(b+0x40,new TextEdit());}
  public void EndDialog(uint id){SelectedID=id;Ended=true;}
  public void StartModal(){if(Start!=null)Start(this);}
  public virtual void OnTriggerOk(){}public virtual void OnTriggerCancel(){}public virtual void Dispose(){Disposed=true;}
 }
}
namespace Elanvr.OpenForBusiness {
 public class PetBreed {public string Name,OutfitName;}
 public class PetOwnershipData {public SimDescription Pet=new SimDescription();public CASAgeGenderFlags Species,Age,Gender;public PetBreed Breed;public bool Discarded;}
 public static class PetOwnership {
  public static List<PetOwnershipData> Created=new List<PetOwnershipData>();public static Action OnCreate;public static bool EmptyName;
  public static bool SpeciesAllowed(CASAgeGenderFlags f){return f==CASAgeGenderFlags.Cat||f==CASAgeGenderFlags.LittleDog||f==CASAgeGenderFlags.Dog;}
  public static List<PetBreed> Breeds(CASAgeGenderFlags species){List<PetBreed> r=new List<PetBreed>();for(int i=0;i<20;i++)r.Add(new PetBreed{Name=species+"Breed"+i,OutfitName="Outfit"+i});return r;}
  public static PetOwnershipData Create(CASAgeGenderFlags s,CASAgeGenderFlags a,CASAgeGenderFlags g,PetBreed b){PetOwnershipData r=new PetOwnershipData{Species=s,Age=a,Gender=g,Breed=b};if(EmptyName)r.Pet.FirstName="";Created.Add(r);if(OnCreate!=null)OnCreate();return r;}
  public static void Discard(PetOwnershipData d){if(d!=null){if(!ClothingSimPreview.Closed)throw new Exception("Native owner discarded before renderer close");d.Discarded=true;}}
 }
 public static class OFBLocalization {public static string Text(string t,params object[] args){return String.Format(t,args);}}
 public static class UiFontGuard {public static void Prepare(WindowBase w){}}
 public class ClothingSimPreview {public static bool Closed;public static int Shown;public static SimDescription Last;public ClothingSimPreview(WindowBase scene,WindowBase status){Closed=false;}public void Show(SimDescription p,object outfit){Shown++;Last=p;if(outfit!=p.Outfit)throw new Exception("wrong outfit");}public void Dispose(){Closed=true;}public void AfterClose(Function f){if(!Closed)throw new Exception("callback before renderer close");f();}}
 public static class Bootstrap {public static bool Ready=true;public static int Generation;public static Queue<Function> Queue=new Queue<Function>();public static List<string> Errors=new List<string>();public static void Defer(Function f){Queue.Enqueue(f);}public static void Flush(){while(Queue.Count>0)Queue.Dequeue()();}public static void Error(string label,Exception e){Errors.Add(label+":"+e.Message);}}
}
public static class PetSelectionTests {
 static int N;static void Check(bool b,string message){N++;if(!b)throw new Exception(message);}
 static PetSelectionDialog Open(bool displayOnly,CASAgeGenderFlags species){Reset();return (PetSelectionDialog)Activator.CreateInstance(typeof(PetSelectionDialog),BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{new PetShopDisplay{Species=species},230,displayOnly},null);}
 static void Reset(){Bootstrap.Queue.Clear();Bootstrap.Ready=true;Bootstrap.Generation=0;Bootstrap.Errors.Clear();PetOwnership.Created.Clear();PetOwnership.OnCreate=null;PetOwnership.EmptyName=false;ClothingSimPreview.Shown=0;ModalDialog.Start=null;}
 static WindowBase Child(PetSelectionDialog d,uint id){return d.mModalDialogWindow.GetChildByID(0xd0fcb000+id,true);}static Button B(PetSelectionDialog d,uint id){return (Button)Child(d,id);}static void Press(PetSelectionDialog d,uint id){B(d,id).Press();}
 static object Field(PetSelectionDialog d,string name){return typeof(PetSelectionDialog).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(d);}
 static void Cancel(PetSelectionDialog d){d.OnTriggerCancel();d.Dispose();Bootstrap.Flush();}
 public static void Main(){
  PetSelectionDialog d=Open(false,CASAgeGenderFlags.Cat);Check(ModalDialog.LastLayout=="Elanvr.OpenForBusiness.PetShop.Select","isolated layout name");Check(d.OkayID==0xd0fcb001&&d.CancelID==0xd0fcb002,"matching modal IDs");Check(!B(d,1).Enabled,"cannot accept before create");Check(((TextEdit)Child(d,0x40)).MaxTextLength==32&&!((TextEdit)Child(d,0x40)).AcceptsReturn,"native name constraints");Check(Child(d,6).Caption=="Precio: §230","price set through controller");Bootstrap.Flush();Check(PetOwnership.Created.Count==1&&ClothingSimPreview.Shown==1,"real-model preview path selected");Check(PetOwnership.Created[0].Age==CASAgeGenderFlags.Adult&&PetOwnership.Created[0].Species==CASAgeGenderFlags.Cat,"factory age andspecies");Check(B(d,1).Enabled&&Child(d,0x40).Caption=="NativePet","name enables acceptance");Check(!B(d,3).Enabled&&B(d,4).Enabled&&Child(d,5).Caption=="1 / 3","initial page");
  Press(d,4);Check(B(d,3).Enabled&&Child(d,5).Caption=="2 / 3","next page");Press(d,0x100);Bootstrap.Flush();Check(PetOwnership.Created[1].Breed.OutfitName=="Outfit9","page-relative breed selection");Press(d,4);int visible=0;for(uint i=0;i<9;i++)if(B(d,0x100+i).Visible)visible++;Check(visible==2&&!B(d,4).Enabled,"final page bounded");Press(d,0x31);Bootstrap.Flush();Check(PetOwnership.Created[2].Gender==CASAgeGenderFlags.Female&&B(d,0x31).Selected&&!B(d,0x30).Selected,"gender selection");Child(d,0x40).Caption="   ";Check(!B(d,1).Enabled,"trimmed blank disallowed");d.OnTriggerOk();Check(!d.Ended,"blankname cannot confirm");Child(d,0x40).Caption="  Luna  ";d.OnTriggerOk();PetOwnershipData selected=(PetOwnershipData)Field(d,"Selected");Check(d.Ended&&selected.Pet.FirstName=="Luna","accepted name trimmed");d.Dispose();Check(!selected.Discarded&&PetOwnership.Created[0].Discarded&&PetOwnership.Created[1].Discarded,"only accepted pet retained after preview close");
  d=Open(true,CASAgeGenderFlags.Cat);Bootstrap.Flush();Check(!B(d,0x21).Enabled&&!B(d,0x22).Enabled,"cat display dog buttons disabled");Press(d,0x22);Bootstrap.Flush();Check(PetOwnership.Created.Count==1,"display species guard rejects forced button callback");Cancel(d);Check(PetOwnership.Created[0].Discarded,"cancel discards generated preview animal");
  d=Open(true,CASAgeGenderFlags.Dog);Bootstrap.Flush();Check(!B(d,0x20).Enabled&&B(d,0x21).Enabled&&B(d,0x22).Enabled,"dogdisplay two sizes only");Press(d,0x21);Bootstrap.Flush();Check(PetOwnership.Created[1].Species==CASAgeGenderFlags.LittleDog,"dogdisplay chooses little dog");Cancel(d);
  d=Open(false,CASAgeGenderFlags.Cat);Press(d,0x22);Bootstrap.Flush();Check(PetOwnership.Created.Count==1&&PetOwnership.Created[0].Species==CASAgeGenderFlags.Dog,"superseded deferred generation skipped");Cancel(d);
  d=Open(false,CASAgeGenderFlags.Cat);Cancel(d);Check(PetOwnership.Created.Count==0&&ClothingSimPreview.Shown==0,"close before deferred generation skips native create");
  d=Open(false,CASAgeGenderFlags.Cat);PetSelectionDialog closing=d;PetOwnership.OnCreate=delegate{closing.OnTriggerCancel();closing.Dispose();};Bootstrap.Flush();Check(PetOwnership.Created.Count==1&&PetOwnership.Created[0].Discarded&&ClothingSimPreview.Shown==0,"close during native create discards late result");
  d=Open(false,CASAgeGenderFlags.Cat);PetOwnership.EmptyName=true;Bootstrap.Flush();Check(Child(d,0x40).Caption=="Gato","localized fallback animal name");Cancel(d);
  Reset();ModalDialog.Start=delegate(ModalDialog modal){Bootstrap.Flush();PetSelectionDialog current=(PetSelectionDialog)modal;current.OnTriggerOk();};PetOwnershipData result=PetSelectionDialog.Choose(new Sim(),new PetShopDisplay(),230,false);Check(result!=null&&!result.Discarded,"Choose returns owned accepted result");Check(ClothingSimPreview.Closed,"Choose closes renderer");
  Reset();ModalDialog.Start=delegate(ModalDialog modal){Bootstrap.Flush();((PetSelectionDialog)modal).OnTriggerOk();Bootstrap.Generation++;};result=PetSelectionDialog.Choose(new Sim(),new PetShopDisplay(),230,false);Check(result==null&&PetOwnership.Created[0].Discarded,"world-generation change cancels and cleans accepted animal");
  Reset();ModalDialog.Start=delegate(ModalDialog modal){Bootstrap.Flush();((PetSelectionDialog)modal).OnTriggerOk();Bootstrap.Ready=false;};result=PetSelectionDialog.Choose(new Sim(),new PetShopDisplay(),230,false);Check(result==null&&PetOwnership.Created[0].Discarded,"worldshutdown cancels andcleans accepted animal");
  Console.WriteLine("PASS "+N+" pet selector controller assertions; explicit UI/native doubles, no native render.");
 }
}
