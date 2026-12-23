using System;
using Sims3.SimIFace;
using Sims3.SimIFace.BuildBuy;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 public static class CatalogDiagnostics
 {
  public static void Trace()
  {
   if(!OFBDebug.Enabled)return;try{
    ResourceKey key=new ResourceKey(0xCA216BABA0CF1E4DUL,0x319E4F1D,0);
    BuildBuyProduct product=UserToolUtils.GetProduct(UserToolUtils.BuildBuyProductType.Object,key);
    Bootstrap.Trace(product==null?"CashRegister catalog: native GetProduct returned null for "+key:"CashRegister catalog: native product found; name="+product.CatalogName+"; instance="+product.ObjectInstanceName+"; price="+product.Price);
    if(product!=null)Bootstrap.Trace("CashRegister lot filters: rooms="+product.RoomTypeFlags+"; residentialAllowed="+((product.RoomTypeFlags&512u)==0)+"; communityAllowed="+((product.RoomTypeFlags&1024u)==0));
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("CashRegisterCatalog",ex);}
  }
 }
}
