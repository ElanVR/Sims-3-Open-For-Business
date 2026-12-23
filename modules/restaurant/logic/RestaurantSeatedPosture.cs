using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Autonomy;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Untuned interactions otherwise have null posture preconditions. Native
 // Posture.GetTransition then falls back to standing BEFORE their Run method.
 public static class RestaurantSeatedPosture
 {
  public static PreconditionOptions Create(bool targetIsChair)
  {
   PosturePreconditionOptionsData options=new PosturePreconditionOptionsData();
   PosturePreconditionSetData sitting=new PosturePreconditionSetData(CommodityKind.Sitting,1f);
   sitting.AddCheck(CommodityKind.Sitting);
   if(targetIsChair)sitting.AddCheck(CommodityKind.IsTarget);
   options.AddOption(sitting);return new PreconditionOptions(options);
  }
 }
}
