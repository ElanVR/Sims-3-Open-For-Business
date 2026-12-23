using System;using System.Collections.Generic;
namespace Elanvr.OpenForBusiness{
 // Dialog-only cart: no wardrobe grant, payment or stock mutation.
 public sealed class ClothingCart{
  public readonly List<ClothingGarment> Items=new List<ClothingGarment>();public readonly int Stock,Budget,UnitPrice;public readonly bool PublicPrices;
  public ClothingCart(int stock,int budget,int price,bool publicPrices){Stock=Math.Max(0,stock);Budget=Math.Max(0,budget);UnitPrice=price;PublicPrices=publicPrices;}
  public int Price(ClothingGarment g){return PublicPrices?ClothingRules.CommunityCategoryPrice((ClothingCategory)g.Category):UnitPrice;}
  public int Total{get{long n=0;foreach(ClothingGarment g in Items)n+=Price(g);return n>int.MaxValue?-1:(int)n;}}
  public bool Contains(ClothingGarment g){foreach(ClothingGarment item in Items)if(item.SameDesign(g))return true;return false;}
  public string CannotAdd(ClothingGarment g){
   if(g==null)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Selecciona una prenda.");
   if(!ClothingCollection.Ownable(g,(ClothingCategory)g.Category))return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Esta prenda no es compatible con el armario de ropa.");
   if(Contains(g))return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Esta prenda ya está en la cesta.");
   if(Items.Count>=Stock)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("No quedan existencias para añadir más prendas.");
   if(Price(g)<=0||Total<0)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("El precio de esta selección no es válido.");
   if((long)Total+Price(g)>Budget)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("No tienes fondos suficientes para añadir esta prenda.");
   return null;
  }
  public bool CanAdd(ClothingGarment g){return CannotAdd(g)==null;}
  public bool Add(ClothingGarment g){ClothingCollection.LoadDesign(g);if(!CanAdd(g))return false;Items.Add(g.Copy());return true;}
  public bool Remove(int n){if(n<0||n>=Items.Count)return false;Items.RemoveAt(n);return true;}
 }
}
