using System;using System.Reflection;using Sims3.SimIFace;using Sims3.UI;using Sims3.Gameplay.Core;using Elanvr.OpenForBusiness;
// The exact same mouse-release scenario must fail on 0.22.1 and pass on 0.22.2.
class AwningInputBaselineTests
{
 static int Main()
 {
  Window main=new Window{Area=new Rect(0,0,1280,720)};BuildController controller=new BuildController();main.Add(controller,10);
  Window mode=new Window(),middle=new Window{Visible=false};controller.Add(mode,115832448);controller.Add(middle,115831032);controller.Middle=middle;controller.Mode=mode;
  mode.Add(new Button{Area=new Rect(231,-3,355,74)},4105);middle.Add(new Window{Visible=false},697088);
  Button undo=new Button(),redo=new Button();controller.Add(undo,738);controller.Add(redo,739);controller.InitNativeHistory(undo,redo);
  SceneMgrWindow scene=new SceneMgrWindow();scene.InitNative();UIManager.Main=main;UIManager.Scene=scene;LotManager.sActiveBuildBuyLot=new Lot{LotId=15};Bootstrap.Ready=true;
  AwningToolUI.Start();typeof(AwningToolUI).GetField("Next",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,DateTime.MinValue);main.EmitTick();
  (main.GetChildByID(0xd0fb9001,true)as Button).Press();BusinessBuildTools.Flush();
  scene.Input(0,2,2,Modifiers.kModifierMaskLMB);scene.Input(1,5,4,Modifiers.kModifierMaskLMB);scene.Input(2,5,4,Modifiers.kModifierMaskNone);BusinessBuildTools.Flush();
  int actual=AwningBuilder.Read(LotManager.sActiveBuildBuyLot,0).Count;Console.WriteLine("release/capture scenario: placed "+actual+" / 6 expected tiles; native engine not executed");AwningToolUI.Stop();BusinessBuildTools.Flush();return actual==6?0:1;
 }
}
