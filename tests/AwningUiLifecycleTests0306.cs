using System;using System.Reflection;using Sims3.SimIFace;using Sims3.UI;using Sims3.Gameplay.Core;using Elanvr.OpenForBusiness;
class AwningUiLifecycleTests0306
{
 static Window MainWindow,Mode,Middle;static BuildController Controller;static SceneMgrWindow Scene;static int Checks,Observers;
 static void Check(bool ok,string name){Checks++;if(!ok)throw new Exception(name);}
 static T Field<T>(string name){FieldInfo f=typeof(AwningToolUI).GetField(name,BindingFlags.NonPublic|BindingFlags.Static);return f==null?default(T):(T)f.GetValue(null);}
 static Button Control(uint id){return Field<Window>("Catalog").GetChildByID(0xd0fb9000+id,true)as Button;}
 static void Observer(WindowBase w,UIButtonClickEventArgs e){Observers++;}
 static void Setup()
 {
  UIManager.NativeLayoutOwnership=true;UIManager.InvalidNativeDestroys=UIManager.EarlyLayoutDetaches=0;BuildController.Active=true;BuildController.SawAwningAtNavigation=false;UIManager.Modal=false;
  MainWindow=new Window{Area=new Rect(0,0,1280,720)};Controller=new BuildController();MainWindow.Add(Controller,1);
  Mode=new Window();Middle=new Window{Visible=false};Controller.Add(Mode,115832448);Controller.Add(Middle,115831032);Controller.Mode=Mode;Controller.Middle=Middle;
  Mode.Add(new Button{Area=new Rect(231,-3,355,74)},4105);Mode.Add(new Button(),4101);Mode.Add(new Button(),4100);Middle.Add(new Window{Visible=false},697088);
  Controller.Add(new Button(),740);Controller.Add(new Button(),741);Button undo=new Button(),redo=new Button();Controller.Add(undo,738);Controller.Add(redo,739);Controller.InitNativeHistory(undo,redo);
  Scene=new SceneMgrWindow();Scene.InitNative();UIManager.Main=MainWindow;UIManager.Scene=Scene;LotManager.sActiveBuildBuyLot=new Lot{LotId=101};Bootstrap.Ready=true;
  AwningToolUI.Start();typeof(AwningToolUI).GetField("Next",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,DateTime.MinValue);MainWindow.EmitTick();
 }
 static void Open(){(MainWindow.GetChildByID(0xd0fb9001,true)as Button).Press();BusinessBuildTools.Flush();Check(Field<bool>("Active"),"tool opens for native lifecycle scenario");}
 static void Retired(Window panel)
 {Check(!panel.Visible&&panel.Parent==null&&panel.NativeDestroyed,"Layout retired the hidden native hierarchy");Check(UIManager.InvalidNativeDestroys==0&&UIManager.EarlyLayoutDetaches==0,"no stale Window.Dispose or detach before Layout shutdown");Check(!Field<bool>("Active")&&Field<Window>("Catalog")==null,"no inactive catalog retained");foreach(WindowBase w in Middle.Children)Check(w.ID!=0xd0fb9010||!w.Visible,"no orphan awning catalog covers the next tool");}
 static void Layers()
 {
  Setup();Open();Window panel=Field<Window>("Catalog");WindowBase layer=panel.GetChildByID(0xd0fb9030,true);Check(layer!=null,"foreground layer separates controls from decorative backgrounds");
  Check(panel.Children[panel.Children.Count-1]==layer,"foreground explicitly raised above native decorative windows");
  foreach(WindowBase w in panel.Children)if(w!=layer)Check(w.IgnoreMouse&&!w.ClickToFront,"background cannot take input or raise itself");
  foreach(uint id in new uint[]{0x11,0x12,0x23,0x24})Check(panel.GetChildByID(0xd0fb9000+id,true).Parent==layer,"interactive control belongs to foreground");
  Layout resource=Field<Layout>("CatalogLayout");AwningToolUI.Close();Retired(panel);Check(resource!=null&&resource.ShutdownCalled&&resource.Disposed,"native layout shutdown and destruction are owned");AwningToolUI.Stop();
 }
 static void Radio()
 {
  Setup();Open();Button draw=Control(0x23),erase=Control(0x24);
  Check(draw.ButtonType==Button.ButtonTypes.Radio&&erase.ButtonType==Button.ButtonTypes.Radio&&draw.ButtonGroupID==erase.ButtonGroupID&&draw.ButtonGroupID==0xd0fb9040,"draw and erase use one private native radio group");
  for(int i=0;i<25;i++){draw.Depressed=draw.Highlighted=true;erase.Press();Check(!draw.Depressed&&!draw.Highlighted,"switching mode clears stale pressed and hover flags");Check(!draw.Selected&&erase.Selected&&Field<bool>("EraseMode"),"erase exclusively selected after native click");draw.Press();Check(draw.Selected&&!erase.Selected&&!Field<bool>("EraseMode"),"draw exclusively selected after native click");}
  AwningToolUI.Stop();
 }
 static void Navigation()
 {
  Setup();Button door=Controller.GetChildByID(4101,true)as Button,back=Controller.GetChildByID(115904816,true)as Button;door.Click+=Observer;back.Click+=Observer;
  string doorHandlers=UIManager.HandlerNames(door,678582774),backHandlers=UIManager.HandlerNames(back,678582774),sceneHandlers=UIManager.HandlerNames(Scene,6);
  for(int i=0;i<15;i++){
   Open();Window panel=Field<Window>("Catalog");BuildController.SawAwningAtNavigation=false;int cats=BuildController.NativeCategories,observers=Observers;
   // No MainWindow.Tick between click and assertion: native navigation must get a
   // clean shelf before its handler creates and selects the next catalog.
   door.Press();Check(!BuildController.SawAwningAtNavigation,"native category runs after awning panel retirement without a tick");Retired(panel);
   Check(BuildController.NativeCategories==cats+1&&Observers==observers+1,"native category and foreign observer run exactly once");Check(BuildController.GetCurrentCatalogWindow().ID==14101,"new native category remains current");
   Check(UIManager.HandlerNames(door,678582774)==doorHandlers&&UIManager.HandlerNames(back,678582774)==backHandlers&&UIManager.HandlerNames(Scene,6)==sceneHandlers,"navigation and scene delegate order restored");
   back.Press();Open();panel=Field<Window>("Catalog");BuildController.SawAwningAtNavigation=false;int backs=BuildController.NativeBacks;Check(UIManager.PointClick(Middle,15,80)==back,"actual Back click is not intercepted by catalog or background");
   Check(!BuildController.SawAwningAtNavigation&&BuildController.NativeBacks==backs+1,"Back retires tool before native navigation");Retired(panel);Check(Mode.Visible&&!Middle.Visible,"native build menu visible after Back");
  }
  AwningToolUI.Stop();
 }
 static void Modes()
 {
  foreach(uint id in new uint[]{2415915008u+2563,2415915008u+2564}){
   Setup();Open();Window panel=Field<Window>("Catalog");BuildController.SawAwningAtNavigation=false;int modes=BuildController.NativeModes;
   (Controller.GetChildByID(id,true)as Button).Press();Check(!BuildController.SawAwningAtNavigation&&BuildController.NativeModes==modes+1,"real Build puck mode button retires panel before transition");Retired(panel);AwningToolUI.Stop();
  }
 }
 static void CleanupFailures()
 {
  for(int fault=0;fault<2;fault++){
   Setup();string native=UIManager.HandlerNames(Scene,6);Open();Window panel=Field<Window>("Catalog");
   if(fault==0)UIManager.FailCursorOnce=true;else ItemGrid.FailClearOnce=true;
   AwningToolUI.Close();Retired(panel);Check(!UIManager.FailCursorOnce&&!ItemGrid.FailClearOnce,"injected native cleanup failure actually exercised");
   Check(UIManager.HandlerNames(Scene,6)==native,"input restored despite cleanup failure");int count=Scene.NativeInputs;Scene.Input(0,1,1,Modifiers.kModifierMaskLMB);Check(Scene.NativeInputs==count+1,"native hand receives input after faulty cleanup");
   Check(Mode.Visible&&!Middle.Visible,"native shell restored despite cleanup failure");AwningToolUI.Stop();
  }
 }
 static void BackHit()
 {
  Setup();Open();Button back=Controller.GetChildByID(115904816,true)as Button;
  Check(UIManager.HitTest(Middle,15,80)==back,"Back must be above the overlapping catalog rectangle");
  int n=BuildController.NativeBacks;UIManager.PointClick(Middle,15,80);
  Check(BuildController.NativeBacks==n+1&&Mode.Visible&&!Middle.Visible&&!Field<bool>("Active"),"physical Back click returns to the native tool menu");AwningToolUI.Stop();
 }
 static void Ownership()
 {Setup();for(int i=0;i<40;i++){Open();Window panel=Field<Window>("Catalog");AwningToolUI.Close();Retired(panel);}AwningToolUI.Stop();}
 static void Queue()
 {
  Setup();Button icon=MainWindow.GetChildByID(0xd0fb9001,true)as Button;
  icon.Press();icon.Press();AwningToolUI.Close();BusinessBuildTools.Flush();
  Check(!Field<bool>("Active"),"cancel invalidates requests queued before native UI teardown");
  Open();AwningToolUI.Close();AwningToolUI.Stop();
 }
 static void Controls()
 {Setup();Open();Check(Control(0x20)==null&&Control(0x21)==null,"private Undo/Redo removed from literal XML");Check(Control(0x23)!=null&&Control(0x24)!=null,"draw/erase remain");AwningToolUI.Stop();}
 static int MainTest(string name){if(name=="back")BackHit();else if(name=="ownership")Ownership();else if(name=="queue")Queue();else if(name=="controls")Controls();else if(name=="layers")Layers();else if(name=="radio")Radio();else if(name=="navigation")Navigation();else if(name=="modes")Modes();else if(name=="cleanup")CleanupFailures();else throw new Exception("Unknown case");BusinessBuildTools.Flush();Console.WriteLine("PASS "+name+" "+Checks+" lifecycle checks; native C++ render not executed");return 0;}
 static int Main(string[] args){try{return MainTest(args[0]);}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
