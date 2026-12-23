using Sims3.Gameplay.Abstracts;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 [Persistable]
 public sealed class BasketItem
 {
  public StockData Stock;
  public GameObject Object;
#if GAME
  public SmallPetLife SmallPetLife;
#endif
  public int Price;
        public bool Paid,Returned;
        public ulong OwnerHouseholdId;
        public int Refund;
 }
}
