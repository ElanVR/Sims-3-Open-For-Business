using System;

namespace Elanvr.OpenForBusiness
{
 // Pure D1 rules reconstructed from the EP2 dining chair 7F1FCAC0. No engine
 // types: RestaurantDiningSocials supplies positions, traits and moods.
 public static class RestaurantDiningSocialRules
 {
  // 7F1FCAC0:1023 Get Pos/Mirror: relative direction 0 at distance 2 is
  // across; 1/7 at distance 1 is 45cw; 2/6 at distance 1 is side; 6/7 (the
  // left) play the same ANIM mirrored. Directions are 45-degree sectors.
  // forward/delta are horizontal TS3 vectors; right = Cross(forward, Up).
  public static bool Classify(float fx,float fz,float dx,float dz,out string position,out bool mirror)
  {
   position=null;mirror=false;
   float fl=(float)Math.Sqrt(fx*fx+fz*fz),d=(float)Math.Sqrt(dx*dx+dz*dz);if(fl<.01f||d<.05f)return false;
   fx/=fl;fz/=fl;float vx=dx/d,vz=dz/d;
   float ahead=fx*vx+fz*vz,right=-fz*vx+fx*vz;
   double angle=Math.Atan2(right,ahead)*180.0/Math.PI,a=Math.Abs(angle);
   // Distances: TS2 tile 2 straight ahead (<=3 m), tile 1 sideways/diagonal.
   if(a<=22.5){if(d>3.0f)return false;position="Across";return true;}
   if(a>112.5)return false;
   mirror=angle<0;
   if(a<=67.5){if(d>2.2f)return false;position="Diag";return true;}
   if(d>1.8f){mirror=false;return false;}
   position="Side";return true;
  }
  // Approved Pulcritud mapping of TS2 Person[0007]: Neat=1000, Slob=0, else 500.
  public static int NeatValue(bool neat,bool slob){return neat?1000:slob?0:500;}
  // 7F1FCAC0:1031 Steal A Bite. Node 015 (STR>35) decides ONLY by node 014
  // (Person7>600); it never falls through to the STR>0 test (node 016).
  public static bool StealAccepted(int liking,int mood,int neat)
  {return mood>-10&&(liking>55||(liking>35?neat>600:liking>0&&neat>400));}
  // 7F1FCAC0:1048 Throw Food (same tree, inverted personality tests).
  public static bool ThrowFoodAccepted(int liking,int mood,int neat)
  {return mood>-10&&(liking>55||(liking>35?neat<600:liking>0&&neat<400));}
  // Order: actorSocial, actorSTR, targetSocial, targetSTR, actorLTR, targetLTR.
  public static readonly int[] FeedAccept={10,8,8,7,1,1},FeedReject={-6,-8,0,-6,-1,-1};
  public static readonly int[] StealAccept={4,4,3,2,0,0},StealReject={4,-3,0,-4,0,0};
  public static readonly int[] ThrowFoodAccept={5,6,4,6,1,1},ThrowFoodReject={4,-6,0,-6,-1,-1};
  public static readonly int[] ThrowDrinkEffect={4,-7,-10,-13,-3,-4};
  // Approved: sum STR+LTR of each direction, average both, apply ONCE.
  public static float SharedRelationship(int[] e){return ((e[1]+e[4])+(e[3]+e[5]))/2f;}
  // Approved Amabilidad mapping of TS2 Person[0002]: Good/Friendly=1000,
  // Evil/MeanSpirited=0, else 500.
  public static int NiceValue(bool good,bool friendly,bool evil,bool mean){return good||friendly?1000:evil||mean?0:500;}
  // 7F1FCAC0:1028 Set Result - Toast To, node for node. l1/l2 are the two
  // directional STRs (one shared TS3 liking), mood and nice of the toastee.
  public static bool ToastAccepted(int l1,int l2,int mood,int nice)
  {
   if(!(l2>-10))return false;
   if(l1>-10){
    if(l2>20){if(l1>20)return mood>0||nice>500;return mood>20||nice>700;}
   }else if(!(l2>30))return false;
   if(l1>40)return mood>60||nice>800;
   return mood>80&&nice>800;
  }
  // 1016/1017: toaster<->toastee as the other socials; observers change
  // only their own Social and their STR toward the toastee (LTR 0).
  public static readonly int[] ToastAccept={7,5,7,8,0,0},ToastReject={4,-6,0,-6,-1,-1};
  public static readonly int[] ToastObserverAccept={7,6},ToastObserverReject={4,-3};
  public static float ObserverRelationship(int[] observer){return (observer[1]+0)/2f;}
  // 7F1FCAC0:1038: four loops of loop1/loop2/loopBreathe; node 25 sends a
  // roll equal to the previous loop back to the Random Number node.
  public static int HoldHandsCandidate(int roll){return 1+((roll%3)+3)%3;}
  public static bool HoldHandsRepeat(int previous,int candidate){return candidate==previous;}
  public const int HoldHandsLoops=4;
  public static string Graph(string social,string position,bool mirror,bool bar,string result,string ages)
  {return "ElanvrOFBDine"+social+position+(mirror?"Mirror":"")+(bar?"Bar":"")+(result??"")+(ages??"");}
 }
}
