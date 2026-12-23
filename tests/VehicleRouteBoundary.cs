namespace Sims3.SimIFace{
 public enum RouteOrientationPreference{TowardsObject}
 public class Route{public enum RouteOption{DoLineOfSightCheckUserOverride}public bool Success=true,LineOfSight=true;public Sims3.SimIFace.RouteDestinations.RadialRangeDestination Destination;public void SetOption(RouteOption option,bool value){LineOfSight=value;}public void AddDestination(Sims3.SimIFace.RouteDestinations.RadialRangeDestination d){Destination=d;}public RoutePlanResult Plan(){return new RoutePlanResult{Success=Success};}}
 public class RoutePlanResult{public bool Success;public bool Succeeded(){return Success;}}
}
namespace Sims3.SimIFace.RouteDestinations{public class RadialRangeDestination{public Sims3.Gameplay.Abstracts.GameObject mTargetObject;public Sims3.SimIFace.Vector3 mCenterPoint;public float mfMinRadius,mfMaxRadius;public Sims3.SimIFace.RouteOrientationPreference mFacingPreference;}}
