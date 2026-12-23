"""Salon boundaries for older suites; service execution has its own production tests."""
def generate(base,name):
 code=None
 if name=='RestaurantCustomerTests':code='namespace Elanvr.OpenForBusiness{public static class SalonBrowsing{public static bool Considering(VisitData v){return false;}}}'
 if name=='BootstrapTests':code='namespace Elanvr.OpenForBusiness{public static class SalonService{public static void Stop(){}public static void Bind(object o){}}}namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class SalonChair:Sims3.Gameplay.Abstracts.GameObject{}}'
 if name in ['BusinessLotScopeTests','SignFlowTests']:code='namespace Elanvr.OpenForBusiness{public static class SalonService{public static void Close(object b){}}}'
 if name=='MerchandiseEligibilityTests':code='namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class SalonChair:Sims3.Gameplay.Abstracts.GameObject{}public class SalonProp:Sims3.Gameplay.Abstracts.GameObject{}}'
 if code is None:return None
 p=base/'build'/(name+'SalonBoundary.cs');p.write_text(code,encoding='utf8');return p
