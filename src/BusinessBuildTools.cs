using System;
using Function=Sims3.Gameplay.Function;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // A native Build/Buy session, with independent for-sale and wholesale tools.
 // The simulator is paused by the native state; the shop controller is untouched.
 public static class BusinessBuildTools
 {
  private static Window sMain;private static Sim sActor;private static BusinessData sBusiness;
  private static int sGeneration;private static bool sTag,sWholesale,sOpening,sReturning,sChangedLotFlag;
  private static DateTime sDeadline;private static readonly List<Function> Requests=new List<Function>();
  private static bool sTaskQueued;private static int sRequestGeneration=-1;
  public static BusinessData Business{get{return sBusiness;}}
  public static bool Tagging{get{return sTag;}}
  public static bool Wholesale{get{return sWholesale;}}
  public static bool Active{get{return sBusiness!=null;}}
  public static bool Valid{get{return Bootstrap.Ready&&sGeneration==Bootstrap.Generation&&sActor==Sim.ActiveActor&&BusinessContext.Valid(sActor,sBusiness);}}
  public static void Defer(Function action)
  {
   int generation=Bootstrap.Generation;if(sRequestGeneration!=generation){Requests.Clear();sTaskQueued=false;sRequestGeneration=generation;}
   Requests.Add(delegate{if(Bootstrap.Ready&&generation==Bootstrap.Generation)action();});
   if(!sTaskQueued){sTaskQueued=true;Simulator.AddObject(new BuildToolTask(generation));}
  }
  internal static void Process(int generation)
  {if(sRequestGeneration!=generation)return;sTaskQueued=false;List<Function> actions=new List<Function>(Requests);Requests.Clear();foreach(Function action in actions)action();}
  internal static void Discard(){sTaskQueued=false;Requests.Clear();sRequestGeneration=-1;}
  internal static void Discard(int generation){if(sRequestGeneration==generation)Discard();}
  public static void ToggleTag(Sim actor,BusinessData business)
  {
   if(Tagging){Stop(true);return;}
   if(!Begin(actor,business))return;if(BusinessContext.Editing&&World.HandToolGetObjectHeld()!=ObjectGuid.InvalidObjectGuid)UserToolUtils.ForwardUserToolTriggerEvent(UserToolUtils.TriggerAction.kTypeTriggerDown,39129091);sTag=true;
  }
  public static void ToggleWholesale(Sim actor,BusinessData business)
  {
   if(Wholesale){sWholesale=false;WholesaleCatalog.Stop();SaleTool.ClearOverlay();return;}
   if(!Begin(actor,business))return;sWholesale=true;SaleTool.Detach();sTag=false;
  }
  private static bool Begin(Sim actor,BusinessData business)
  {
   if(!BusinessContext.Valid(actor,business)||UIManager.IsModal()||(!GameStates.IsLiveState&&!BusinessContext.Editing))return false;
   AwningToolUI.Close();
   if(Active&&sBusiness==business&&sActor==actor&&!sReturning)return true;
   if(Active)Stop(false);
   sActor=actor;sBusiness=business;sGeneration=Bootstrap.Generation;sOpening=!BusinessContext.Editing;sReturning=false;
   sMain=UIManager.GetMainWindow();if(sMain==null){Clear();return false;}sMain.Tick+=Tick;
   if(!sOpening){WholesaleCatalog.Capture();return true;}
   Lot lot=Registry.Lot(business);sChangedLotFlag=!lot.BuildBuyOnThisLotCheatEnabled;
   if(sChangedLotFlag)lot.BuildBuyOnThisLotCheatEnabled=true;
   string reason=null;
   if(!InWorldSubState.IsBuildBuyValid(lot,ref reason,false)){if(sChangedLotFlag)lot.BuildBuyOnThisLotCheatEnabled=false;Clear();Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se puede entrar en Construir/Comprar en este momento.{0}",(reason==null?"":" "+reason)),true);return false;}
   sDeadline=DateTime.UtcNow.AddSeconds(30);
   // GotoBuyMode carries the exact owned lot and retains native funds/undo.
   GameStates.TransitionToBuyMode(lot,null);return true;
  }
  private static void Tick(WindowBase sender,UIEventArgs args)
  {
   if(!Active)return;
   try{
    if(!Bootstrap.Ready||sGeneration!=Bootstrap.Generation){Stop(false);return;}
    if(sReturning){if(GameStates.IsLiveState){Stop(false);return;}return;}
    if(sOpening){
     if(BusinessContext.Editing&&LotManager.sActiveBuildBuyLot==Registry.Lot(sBusiness)){sOpening=false;WholesaleCatalog.Capture();}
     else{if(DateTime.UtcNow>sDeadline){Stop(false);Bootstrap.Notify(sActor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo abrir Construir/Comprar para el negocio."),true);}return;}
    }
    if(!BusinessContext.Editing||!Valid){Stop(false);return;}
    WholesaleCatalog.Update();
    if(sTag)SaleTool.Attach(sActor,sBusiness);else SaleTool.Detach();
    if(sTag||sWholesale)SaleTool.UpdateOverlay(sBusiness);
   }catch(ResetException){throw;}catch(Exception ex){Stop(false);Bootstrap.Error("BusinessBuildTools",ex);}
  }
  public static void Stop(bool returnToLive)
  {
   if(!Active)return;bool tagged=sTag;BusinessData business=sBusiness;sTag=false;sWholesale=false;SaleTool.Detach();SaleTool.ClearOverlay();WholesaleCatalog.Stop();
   if(tagged)BusinessHud.TaggingStopped(business);
   if(returnToLive&&Bootstrap.Ready&&sGeneration==Bootstrap.Generation&&(BusinessContext.Editing||sOpening)){
    sOpening=false;sReturning=true;Defer(delegate{if(Active&&sReturning)GameStates.TransitionToLiveMode();});return;
   }
   Clear();
  }
  private static void Clear()
  {
   Lot lot=Registry.Lot(sBusiness);if(sChangedLotFlag&&lot!=null)lot.BuildBuyOnThisLotCheatEnabled=false;
   if(sMain!=null&&!sMain.Disposed)sMain.Tick-=Tick;
   sMain=null;sActor=null;sBusiness=null;sTag=sWholesale=sOpening=sReturning=sChangedLotFlag=false;
  }
  public static void Shutdown(){Stop(false);WholesaleCatalog.Shutdown();Discard();}
 }
 internal sealed class BuildToolTask:Task
 {
  private readonly int Generation;private bool Done;
  public BuildToolTask(int generation){Generation=generation;}
  public override void Simulate()
  {
   if(Done)return;
   if(!Bootstrap.Ready||Generation!=Bootstrap.Generation){Done=true;BusinessBuildTools.Discard(Generation);Simulator.DestroyObject(ObjectId);return;}
   if(!GameStates.IsLiveState&&!BusinessContext.Editing)return;
   Done=true;try{BusinessBuildTools.Process(Generation);}catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BuildToolTask",ex);}finally{Simulator.DestroyObject(ObjectId);}
  }
 }
}
