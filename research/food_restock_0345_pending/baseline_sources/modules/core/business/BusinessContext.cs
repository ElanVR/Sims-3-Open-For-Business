using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public static class BusinessContext
 {
  public static bool Editing{get{return GameStates.GetInWorldSubState() is BuyModeState||GameStates.GetInWorldSubState() is BuildModeState;}}
  public static Lot ViewedLot
  {
   get{
    if(!Bootstrap.Ready)return null;
    if(Editing)return LotManager.sActiveBuildBuyLot;
    SceneMgrWindow scene=UIManager.GetSceneWindow();
    if(!GameStates.IsLiveState||scene==null||scene.MapViewModeEnabled)return null;
    // Camera.Simulate uses this target for the focus lot. Do not fall back
    // to the actor's home/physical lot when looking at a road or the map.
    Lot lot=LotManager.GetLotAtPoint(CameraController.GetLODInterestPosition());
    return lot!=null&&!lot.IsWorldLot?lot:null;
   }
  }
  public static bool Valid(Sim actor,BusinessData business)
  {Lot lot=ViewedLot;return lot!=null&&BusinessUI.Valid(actor,business)&&Registry.Lot(business)==lot&&Registry.At(lot)==business;}
  public static BusinessData Business(Sim actor)
  {BusinessData business=Registry.At(ViewedLot);return Valid(actor,business)?business:null;}
 }
}
