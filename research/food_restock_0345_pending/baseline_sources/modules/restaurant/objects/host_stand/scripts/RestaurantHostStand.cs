using Sims3.Gameplay.Abstracts;
using Sims3.SimIFace;
using OFB=global::Elanvr.OpenForBusiness;

namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]
 public sealed class RestaurantHostStand:GameObject
 {
  // The installed native podium supplies this standing route behind the stand.
  // Restaurant interactions bind independently of the university speech role.
  public override void OnStartup(){Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);OFB.RestaurantInteractions.Bind(this);}
 }
}
