namespace Elanvr.OpenForBusiness
{
 // 0.40.10: TS2 employee jobs Be Bartender (7F827001:100A), Be Barista (100C) and Be DJ (100E).
 public static class VenueRules
 {
  // Espresso Stand - Customer Grab Cup (7F8C5BAC:200F) credits 25 to the owner. The bar and the DJ booth credit nothing.
  public const int CoffeePrice=25;
  public const int CustomerChance=40;public const double TickMinutes=10,RestMinutes=180;
  public static bool Is(StaffJob job){return job==StaffJob.Bartender||job==StaffJob.Barista||job==StaffJob.DJ;}
  public static bool Serves(StaffJob job){return job==StaffJob.Bartender||job==StaffJob.Barista;}
  public static bool Due(double last,double now,double pause){return last<=0||now<last||now-last>=pause;}
  // Amount a coffee moves: nothing inside the owner's family, nothing when the customer cannot pay.
  public static int Charge(bool sameFamily,int funds){return sameFamily||funds<CoffeePrice?0:CoffeePrice;}
  public static bool CanBuy(bool sameFamily,int funds){return sameFamily||funds>=CoffeePrice;}
 }
}
