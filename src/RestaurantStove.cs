using Sims3.Gameplay.Objects.Appliances.Mimics;
using Sims3.Gameplay.ObjectComponents;
using Sims3.SimIFace;
using Sims3.SimIFace.Enums;
using OFB=global::Elanvr.OpenForBusiness;

namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]
 public sealed class RestaurantStove:StoveModern,ISurface
 {
  public static readonly Slot PassSlot=Slots.Hash("ElanvrOFBRestaurantPass");
  public static readonly Slot PassRoute=Slots.Hash("ElanvrOFBRestaurantPassRoute");
  private static readonly SurfaceAddOn sPassSurface=CreatePassSurface();
  private static SurfaceAddOn CreatePassSurface()
  {
   SurfaceAddOn surface=new SurfaceAddOn();
   // Prepared plates use a real counter-height slot on the right worktop.
   // The burner has placement mask 0x1; it is not a plate surface.
   surface.AddSurface(PassSlot,new Slot[]{PassRoute},SurfaceType.Normal,SurfaceHeight.Counter,CarrySystemPutDownRule.PreferOtherSlotsOnSurface,null);
   // Retain legacy slot3 for picking up already-saved plates, never new delivery.
   // The native burner is at worktop height. It becomes the service pass only
   // after the restaurant cooking interaction has removed its finished pot.
   // Native oven slot2 is lower and cannot serve as a counter-height pass.
   surface.AddSurface(Slot.ContainmentSlot_3,new Slot[]{Slot.RoutingSlot_1},SurfaceType.Normal,SurfaceHeight.Counter,CarrySystemPutDownRule.PreferOtherSlotsOnSurface,null);
   return surface;
  }
  public SurfacePair Surface{get{return new SurfacePair(sPassSurface,this);}}
  public SurfaceTypes GetSoundMaterial(uint index){return (SurfaceTypes)0;}
  public void SetSoundMaterial(uint index,SurfaceTypes soundMaterial){}
  // Retain native cooking/cleaning components and the exact native stove slots,
  // then attach the commercial restaurant actions.
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);OFB.RestaurantInteractions.Bind(this);}
 }
}
