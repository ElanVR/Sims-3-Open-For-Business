using Sims3.Gameplay.Abstracts;
using Sims3.SimIFace;
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable]
 public sealed class RestockSign:GameObject
 {
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  public override string GetLocalizedName(){global::Elanvr.OpenForBusiness.StockData stock=global::Elanvr.OpenForBusiness.Registry.StockFor(this);return stock==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Agotado"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Agotado — {0}",stock.Name);}
 }
}
