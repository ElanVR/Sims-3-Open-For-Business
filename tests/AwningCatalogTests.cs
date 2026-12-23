using System;using System.Reflection;using Sims3.SimIFace;using Sims3.UI;using Sims3.Gameplay.Core;using Elanvr.OpenForBusiness;
class AwningCatalogTests
{
 static int Count;static Window MainWindow,Middle,Mode;static BuildController Controller;static SceneMgrWindow Scene;
 static void Check(bool ok,string label){Count++;if(!ok)throw new Exception(label);}
 static T Field<T>(string name){return(T)typeof(AwningToolUI).GetField(name,BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);}
 static void Tick(){typeof(AwningToolUI).GetField("Next",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,DateTime.MinValue);typeof(AwningToolUI).GetField("NextPreview",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,DateTime.MinValue);MainWindow.EmitTick();}
 static Button Button(uint n){return Field<Window>("Catalog").GetChildByID(0xd0fb9000+n,true)as Button;}
 static void Open(){(MainWindow.GetChildByID(0xd0fb9001,true)as Button).Press();BusinessBuildTools.Flush();}
 static void Stroke(int x,int z,int x1,int z1){Scene.Input(0,x,z,Modifiers.kModifierMaskLMB);Scene.Input(1,x1,z1,Modifiers.kModifierMaskLMB);Scene.Input(2,x1,z1,Modifiers.kModifierMaskNone);}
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
  MainWindow=new Window();Controller=new BuildController();MainWindow.Add(Controller,10);Mode=new Window();Middle=new Window{Visible=false};Controller.Add(Mode,115832448);Controller.Add(Middle,115831032);Controller.Middle=Middle;Controller.Mode=Mode;
  Mode.Add(new Button{Area=new Rect(231,-3,355,74)},4105);Middle.Add(new Window{Visible=false},697088);
  Scene=new SceneMgrWindow();UIManager.Main=MainWindow;UIManager.Scene=Scene;
  LotManager.sActiveBuildBuyLot=new Lot{LotId=15};Bootstrap.Ready=true;AwningToolUI.Start();Tick();Open();
  Check(Field<bool>("Active")&&Middle.Visible&&!Mode.Visible,"catalog occupies native foundation shelf");
  Check(UIManager.NativeCells==13&&Field<ItemGrid>("Grid").Count==13,"all styles use real catalog cells");
  Check(BuildController.Cancelled==1&&BuildController.FoundationCreations==0,"opening cancels tool without building foundations");
  Field<ItemGrid>("Grid").Pick(2);Check(Field<int>("Style")==2&&Field<ItemGrid>("Grid").SelectedItem==2,"native selection retained");
  Stroke(2,2,5,4);BusinessBuildTools.Flush();Check(Cells()==6&&LotManager.Charges==1,"3 by 2 area confirmed exactly once");Check(Scene.NativeInputs==0,"native terrain receives no construction mouse events");
  Stroke(6,2,7,4);Stroke(7,2,8,4);BusinessBuildTools.Flush();Check(Cells()==10,"quick confirmed edits survive later input");
  Button(0x20).Press();BusinessBuildTools.Flush();Check(Cells()==8,"catalog undo");Button(0x21).Press();BusinessBuildTools.Flush();Check(Cells()==10,"catalog redo");
  Scene.Input(0,10,10,Modifiers.kModifierMaskLMB);Tick();BusinessBuildTools.Flush();Check(Field<bool>("Dragging"),"preview active");Scene.Right();BusinessBuildTools.Flush();Check(!Field<bool>("Dragging")&&Field<bool>("Active")&&Cells()==10,"RMB cancels only unconfirmed stroke through actual MouseUp");
  Scene.Input(0,10,10,Modifiers.kModifierMaskLMB);Scene.LoseFocus();BusinessBuildTools.Flush();Check(!Field<bool>("Dragging")&&Cells()==10,"focus loss cancels drag");
  Scene.Input(0,10,10,Modifiers.kModifierMaskLMB);Scene.Input(1,11,11,Modifiers.kModifierMaskNone);BusinessBuildTools.Flush();Check(!Field<bool>("Dragging"),"missing button release cannot leave stuck drag");
  Button(0x24).Press();Check(Button(0x24).Selected&&!Button(0x23).Selected,"erase mode marked");Stroke(2,2,5,4);BusinessBuildTools.Flush();Check(Cells()==4,"erase uses same foundation rectangle");
  Button(0x23).Press();Stroke(2,2,5,4);MainWindow.Escape();BusinessBuildTools.Flush();Check(!Field<bool>("Active")&&Cells()==10,"confirmed mouse-up survives Esc before simulator turn");Check(!Middle.Visible&&Mode.Visible,"closing restores native build picker");
  int before=Scene.NativeInputs;Scene.Input(0,1,1,Modifiers.kModifierMaskLMB);Check(Scene.NativeInputs==before+1,"native input restored after close");
  Tick();Open();Scene.Input(0,12,12,Modifiers.kModifierMaskLMB);MainWindow.Escape();BusinessBuildTools.Flush();Check(Field<bool>("Active")&&!Field<bool>("Dragging")&&Cells()==10,"first Esc cancels preview");
  World.DisplayLevel=1;Tick();Check(Field<int>("DisplayLevel")==1&&Field<bool>("Active"),"storey change retains catalog");
  Window other=new Window();BuildController.Current=other;Tick();Check(!Field<bool>("Active")&&other.Visible,"another category closes awnings without hiding native catalog");
  AwningToolUI.Stop();BusinessBuildTools.Flush();Check(Field<Window>("Main")==null,"unload detaches UI");
  Console.WriteLine("PASS: "+Count+" awning catalog/drag assertions; native game not executed");
 }
 static int Main(){try{MainTest();return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
