// Compile-only API feasibility probe. Not part of the mod; never executed.
using System.Collections;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;
namespace Elanvr.OpenForBusiness.Research
{
 public static class PreviewApiProbe
 {
  public static CASGeneticsPreviewSim CreateTemporaryModel(SimDescription source,SimOutfit outfit)
  {
   Hashtable overrides=new Hashtable();
   overrides["simOutfitKey"]=outfit.Key;
   overrides["scriptClass"]="Sims3.Gameplay.CAS.CASGeneticsPreviewSim";
   overrides["rigKey"]=CASUtils.GetRigKeyForAgeGenderSpecies(source.AgeGenderSpecies);
   overrides["enableSimPoseProcessing"]=1u;
   overrides["animationRunsInRealtime"]=1u;
   SimInitParameters init=new SimInitParameters(source);init.AddToObjectManager=false;
   return GlobalFunctions.CreateObjectWithOverrides("GameSim",Vector3.Zero,0,Vector3.UnitZ,overrides,init)as CASGeneticsPreviewSim;
  }
  public static bool Attach(BabyMakerSceneWindow scene,CASGeneticsPreviewSim model)
  {
   if(!scene.InitScene())return false;
   scene.AddObject(model.ObjectId);scene.FrameAll();scene.SetCameraOrientation(.36f,0f,0f,1f);return true;
  }
  public static void ChangePreviewClothes(CASGeneticsPreviewSim model,SimOutfit outfit,CASUtils.SwapReadyCallback ready)
  {CASUtils.SetOutfitInGameObjectDelayed(outfit.Key,model.ObjectId,ready);}
  public static void FinishClothes(CASGeneticsPreviewSim model){CASUtils.CompleteDelayedModelSwap(model.ObjectId);}
  public static void CancelClothes(CASGeneticsPreviewSim model){CASUtils.AbortDelayedModelSwap(model.ObjectId);}
  public static void Release(BabyMakerSceneWindow scene,CASGeneticsPreviewSim model)
  {scene.RemoveObject(model.ObjectId);Simulator.DestroyObject(model.ObjectId);}
 }
}
