using System;using System.Reflection;using Sims3.SimIFace;using Sims3.UI;using Sims3.Gameplay.Core;using Elanvr.OpenForBusiness;
class AwningInputTests
{
 static int Count,HistoryObservers;static Window MainWindow,Middle,Mode;static BuildController Controller;static SceneMgrWindow Scene;
 static void Check(bool ok,string label){Count++;if(!ok)throw new Exception(label);}
 static T Field<T>(string name){return(T)typeof(AwningToolUI).GetField(name,BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);}
 static void Tick(){typeof(AwningToolUI).GetField("Next",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,DateTime.MinValue);typeof(AwningToolUI).GetField("NextPreview",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,DateTime.MinValue);MainWindow.EmitTick();}
 static Button Button(uint n){return Field<Window>("Catalog").GetChildByID(0xd0fb9000+n,true)as Button;}
 static void Open(){(MainWindow.GetChildByID(0xd0fb9001,true)as Button).Press();BusinessBuildTools.Flush();}
 static void Stroke(int x,int z,int x1,int z1){Stroke(x,z,x1,z1,Modifiers.kModifierMaskLMB);}static void Stroke(int x,int z,int x1,int z1,Modifiers modifiers){Scene.Input(0,x,z,modifiers);Scene.Input(1,x1,z1,modifiers);Scene.Input(2,x1,z1,Modifiers.kModifierMaskNone);}
 static void Observer(WindowBase w,UIMouseEventArgs e){}
 static void HistoryObserver(WindowBase w,UIButtonClickEventArgs e){HistoryObservers++;}
 static int Cells(){return AwningBuilder.Read(LotManager.sActiveBuildBuyLot,0).Count;}
 static void MainTest()
 {
  for(int x=-6;x<=6;x++)for(int z=-6;z<=6;z++){
   AwningRectangle r=AwningDrag.Rectangle(0,0,x,z),reverse=AwningDrag.Rectangle(x,z,0,0);
   Check(r.X0==reverse.X0&&r.X1==reverse.X1&&r.Z0==reverse.Z0&&r.Z1==reverse.Z1,"reverse drag uses same area");
   Check(r.Width==Math.Max(1,Math.Abs(x))&&r.Depth==Math.Max(1,Math.Abs(z)),"far vertex excluded");
  }
  Check(AwningDrag.Snap(2.49f)==2&&AwningDrag.Snap(2.51f)==3&&AwningDrag.Snap(-1.51f)==-2,"snap to native grid vertices");
  float px,pz;Check(AwningDrag.Project(0,10,0,10,0,20,5,out px,out pz)&&px==5&&pz==10,"project display plane");
  Check(!AwningDrag.Project(0,0,0,10,0,20,5,out px,out pz),"parallel ray rejected");
  MainWindow=new Window{Area=new Rect(0,0,1280,720)};Controller=new BuildController();MainWindow.Add(Controller,10);Mode=new Window();Middle=new Window{Visible=false};Controller.Add(Mode,115832448);Controller.Add(Middle,115831032);Controller.Middle=Middle;Controller.Mode=Mode;
  Mode.Add(new Button{Area=new Rect(231,-3,355,74)},4105);Middle.Add(new Window{Visible=false},697088);
  Controller.Add(new Button{Selected=true},740);Controller.Add(new Button(),741);Button globalUndo=new Button{Enabled=false},globalRedo=new Button{Enabled=true};Controller.Add(globalUndo,738);Controller.Add(globalRedo,739);Controller.InitNativeHistory(globalUndo,globalRedo);globalUndo.Click+=HistoryObserver;globalRedo.Click+=HistoryObserver;
  string originalUndo=UIManager.HandlerNames(globalUndo,678582774u),originalRedo=UIManager.HandlerNames(globalRedo,678582774u);
  Scene=new SceneMgrWindow{Area=new Rect(0,0,1280,720)};Scene.InitNative();UIManager.Main=MainWindow;UIManager.Scene=Scene;Scene.MouseDown+=Observer;string originalOrder=UIManager.HandlerNames(Scene,6);
  LotManager.sActiveBuildBuyLot=new Lot{LotId=15};Bootstrap.Ready=true;AwningToolUI.Start();Tick();Open();
  Check(Field<bool>("Active")&&Middle.Visible&&!Mode.Visible,"catalog occupies native foundation shelf");
  Check(BuildController.GetCurrentCatalogWindow()==Field<Window>("Catalog"),"BuildController owns the awning catalog during the lease");
  Check(Field<WindowBase>("Icon").Area.Width==41,"larger awning hit target and image area");
  Check(Field<WindowBase>("Icon").Area.TopLeft.x>=355&&Field<WindowBase>("Icon").Area.BottomRight.x<=396&&Field<WindowBase>("Icon").Area.BottomRight.y<=33,"awning button fits the native roof/basement/tree gap");
  int resizes=BuildController.ResizeCalls;Rect stable=Field<Window>("Catalog").Area;
  for(int n=0;n<1000;n++)Tick();
  Check(BuildController.ResizeCalls==resizes&&Field<Window>("Catalog").Area.Width==stable.Width,"cursor ticks never feed native resize its previous result");
  Scene.Area=new Rect(0,0,400,720);Tick();Check(BuildController.ResizeCalls==resizes+1&&Field<Window>("Catalog").Area.Width<=400,"viewport resize recomputes once within scene bounds");
  Field<ExpandableCatalogGrid>("Expandable").Expanded=true;
  Check(BuildController.PreviewHeight==Field<ExpandableCatalogGrid>("Expandable").ExtraHeight&&BuildController.PreviewHeight<=4*54,"native preview follows bounded expansion");
  Scene.Area=new Rect(0,0,1920,1080);Tick();Check(!Field<ExpandableCatalogGrid>("Expandable").Expanded&&BuildController.PreviewHeight==0,"growing viewport collapses rows when expansion is no longer needed");
  for(int n=0;n<1000;n++)Tick();Check(BuildController.ResizeCalls==resizes+2,"resized layout remains stable");
  Check(UIManager.NativeCells==13&&Field<ItemGrid>("Grid").Count==13,"all styles use real catalog cells");
  Check(UIManager.LayoutFiles.Count==3,"button, catalog and marker load their real XML assets");
  Check(Field<Window>("Catalog").GetChildByID(0xd0fb9011,true)is Text,"literal catalog caption ID resolves without remapping");
  Window markerRoot=(Window)typeof(AwningMarker).GetField("Root",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(Field<AwningMarker>("Marker"));
  Check(markerRoot.Children.Count==129&&markerRoot.GetChildByID(0xd0fba001,true)!=null,"marker has the actual 129 authored children and matching icon ID");
  foreach(WindowBase child in markerRoot.Children)Check(child.IgnoreMouse,"every authored marker child ignores mouse");
  Check(markerRoot.IgnoreMouse,"marker root ignores mouse");
  Check(BuildController.Cancelled==1&&BuildController.FoundationCreations==0,"opening cancels tool without building foundations");
  Field<ItemGrid>("Grid").Pick(2);Check(Field<int>("Style")==2&&Field<ItemGrid>("Grid").SelectedItem==2,"native selection retained");
  Scene.Input(1,1,1,Modifiers.kModifierMaskNone);Tick();Scene.Input(1,2,2,Modifiers.kModifierMaskNone);BusinessBuildTools.Flush();Tick();BusinessBuildTools.Flush();
  Check(!Field<bool>("Pending"),"a cancelled queued hover releases its pending slot");
  Scene.Input(1,2,2,Modifiers.kModifierMaskNone);Tick();BusinessBuildTools.Flush();
  Check(Field<bool>("HoverValid")&&Cells()==0&&LotManager.Charges==0,"hover previews without charging");
  Check((Controller.GetChildByID(740,true)as Button).Selected==false,"hand button is not selected while awning placement owns scene");
  Scene.StartForwardingEventsToGame();
  Stroke(2,2,5,4);BusinessBuildTools.Flush();Check(Cells()==6&&LotManager.Charges==1,"3 by 2 area confirmed exactly once");Check(Scene.NativeInputs==0,"owned raw input survives native forwarding flags and never reaches hand or terrain");Check(UIManager.GetCaptureTarget(InputContext.kICMouse)==null,"normal mouse-up releases capture after commit");
  Stroke(6,2,7,4);Stroke(7,2,8,4);BusinessBuildTools.Flush();Check(Cells()==10,"quick confirmed edits survive later input");
  Tick();Check(globalUndo.Enabled&&!globalRedo.Enabled,"global undo state reflects awning history");int foreignHistory=HistoryObservers;globalUndo.Press();BusinessBuildTools.Flush();Check(Cells()==8&&BuildController.NativeUndo==0&&HistoryObservers==foreignHistory+1,"global undo reaches awning history once and preserves foreign observer");
  Tick();Check(globalRedo.Enabled,"global redo enabled after awning undo");globalRedo.Press();BusinessBuildTools.Flush();Check(Cells()==10&&BuildController.NativeRedo==0&&HistoryObservers==foreignHistory+2,"global redo reaches awning history and never native terrain history");
  Check(Button(0x20)==null&&Button(0x21)==null,"private history buttons removed; native history tested above");
  Scene.Input(0,10,10,Modifiers.kModifierMaskLMB);Tick();BusinessBuildTools.Flush();Check(Field<bool>("Dragging"),"preview active");Scene.Right();BusinessBuildTools.Flush();Check(!Field<bool>("Dragging")&&Field<bool>("Active")&&Cells()==10,"RMB cancels only unconfirmed stroke through actual MouseUp");
  Scene.Input(0,10,10,Modifiers.kModifierMaskLMB);Scene.LoseFocus();BusinessBuildTools.Flush();Check(!Field<bool>("Dragging")&&Cells()==10,"focus loss cancels drag");
  Scene.Input(0,10,10,Modifiers.kModifierMaskLMB);Scene.Input(1,11,11,Modifiers.kModifierMaskNone);BusinessBuildTools.Flush();Check(Field<bool>("Dragging"),"move modifier mask does not cancel a captured drag");Scene.LoseFocus();BusinessBuildTools.Flush();Check(!Field<bool>("Dragging"),"genuine capture loss cancels the unconfirmed stroke");
  Scene.Input(0,15,15,Modifiers.kModifierMaskLMB);UIManager.OverCatalog=true;Scene.Input(2,16,16,Modifiers.kModifierMaskNone);UIManager.OverCatalog=false;BusinessBuildTools.Flush();
  Check(Cells()==10&&UIManager.GetCaptureTarget(InputContext.kICMouse)==null,"release over catalog cancels without placing behind UI");
  int nativeKeys=Scene.NativeKeys;Scene.Key(39129088);BusinessBuildTools.Flush();Check(Cells()==8&&Scene.NativeKeys==nativeKeys,"Ctrl-Z uses awning history instead of underlying hand tool");Scene.Key(39129089);BusinessBuildTools.Flush();Check(Cells()==10,"Ctrl-Y redoes awning edit");
  Check(Button(0x24)==null,"redundant erase button removed");Stroke(2,2,5,4,Modifiers.kModifierMaskLMB|Modifiers.kModifierMaskControl);BusinessBuildTools.Flush();Check(Cells()==4,"erase uses same foundation rectangle");Check(!Field<bool>("Erase"),"release without Ctrl restores build preview after committing erase");
  Button(0x23).Press();Stroke(2,2,5,4);MainWindow.Escape();BusinessBuildTools.Flush();Check(!Field<bool>("Active")&&Cells()==10,"confirmed mouse-up survives Esc before simulator turn");Check(!Middle.Visible&&Mode.Visible,"closing restores native build picker");Check(UIManager.HandlerNames(Scene,6)==originalOrder,"native and foreign handler order restored exactly");
  Check(UIManager.HandlerNames(globalUndo,678582774u)==originalUndo&&UIManager.HandlerNames(globalRedo,678582774u)==originalRedo,"global history delegates and foreign order restored exactly");
  Check(BuildController.GetCurrentCatalogWindow()==null,"closing restores the original native catalog context");
  Check(!globalUndo.Enabled&&globalRedo.Enabled,"global button enabled values restored exactly");int nativeRedo=BuildController.NativeRedo;globalRedo.Press();Check(BuildController.NativeRedo==nativeRedo+1,"native redo dispatch restored after close");
  int before=Scene.NativeInputs;Scene.Input(0,1,1,Modifiers.kModifierMaskLMB);Check(Scene.NativeInputs==before+1,"native input restored after close");
  Tick();Open();Stroke(20,20,20,20);BusinessBuildTools.Flush();Check(Cells()==11,"single click places one tile without dragging");globalUndo.Enabled=true;globalUndo.Press();BusinessBuildTools.Flush();Check(Cells()==10,"single click undo");Scene.Input(0,12,12,Modifiers.kModifierMaskLMB);MainWindow.Escape();BusinessBuildTools.Flush();Check(Field<bool>("Active")&&!Field<bool>("Dragging")&&Cells()==10,"first Esc cancels preview");
  World.DisplayLevel=1;Tick();Check(Field<int>("DisplayLevel")==1&&Field<bool>("Active"),"storey change retains catalog");
  Window other=new Window();BuildController.Current=other;Tick();Check(!Field<bool>("Active")&&other.Visible,"another category closes awnings without hiding native catalog");
  BuildController.Current=null;Tick();bool priorMode=Mode.Visible,priorMiddle=Middle.Visible;Open();(Controller.GetChildByID(741,true)as Button).Press();BusinessBuildTools.Flush();Check(!Field<bool>("Active")&&Mode.Visible==priorMode&&Middle.Visible==priorMiddle,"native hammer exits awning mode and restores build shell");
  Tick();Open();Middle.Visible=false;Mode.Visible=true;Tick();BusinessBuildTools.Flush();
  Check(!Field<bool>("Active")&&BuildController.GetCurrentCatalogWindow()==null&&Mode.Visible&&!Middle.Visible,"native Back closes and releases context without reopening the shelf");
  AwningBuilder.NeedsReconcile=false;World.EmitWalls(999);Check(!AwningBuilder.NeedsReconcile,"foreign lot wall changes do not schedule work");
  World.EmitWalls(LotManager.sActiveBuildBuyLot.LotId);Check(AwningBuilder.NeedsReconcile,"native wall callback marks the active lot for reconciliation");
  int queued=BusinessBuildTools.Queue.Count;Tick();Check(!AwningBuilder.NeedsReconcile&&BusinessBuildTools.Queue.Count==queued+1,"native wall work is deferred outside the UI callback");BusinessBuildTools.Flush();
  Window foundation=Controller.GetChildByID(697088,true)as Window;foundation.Visible=true;Middle.Visible=true;Mode.Visible=false;BuildController.Current=foundation;
  ItemGrid nativeGrid=new ItemGrid();nativeGrid.AddItem(new ItemGridCellItem(new Window(),99));ExpandableCatalogGrid nativeExpandable=new ExpandableCatalogGrid();
  typeof(BuildController).GetField("mCurrentCatalogGrid",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(Controller,nativeGrid);
  typeof(BuildController).GetField("mCurrCatalogGrid",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(Controller,nativeGrid);
  typeof(BuildController).GetField("mCurrExpandableCatalogGrid",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(Controller,nativeExpandable);
  Open();Check(!foundation.Visible&&BuildController.GetCurrentCatalogWindow()==Field<Window>("Catalog"),"opening from foundations hands the shelf to awnings");
  MainWindow.Escape();BusinessBuildTools.Flush();
  Check(foundation.Visible&&BuildController.GetCurrentCatalogWindow()==foundation&&nativeGrid.Count==1,"closing restores foundation panel and preserves its native cells");
  Check(object.ReferenceEquals(typeof(BuildController).GetField("mCurrCatalogGrid",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(Controller),nativeGrid),"native grid context is restored exactly");
  AwningToolUI.Stop();BusinessBuildTools.Flush();Check(Field<Window>("Main")==null,"unload detaches UI");
  Console.WriteLine("PASS: "+Count+" scene input/capture/placement assertions; native game not executed");
 }
 static int Main(){try{MainTest();return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
