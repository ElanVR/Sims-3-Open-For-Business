// Historical focused executables model only their original service. The
// separate 0.30.16 gate executes the real PublicRetail and Market endpoints.
namespace Elanvr.OpenForBusiness
{
 public static class PublicRetail
 {
  public static void Start(){}public static void Stop(){}public static void Refresh(){}
  public static void Tick(object business,double now){}public static void Purchased(object business,object stock){}
 }
}
