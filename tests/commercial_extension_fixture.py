"""Keep pre-existing suites focused on ordinary lots without admission equipment.

New machine transitions/receipts execute production code in CommercialAdmissionTests.
New car slot/ownership hooks execute production code in CommercialVehicleTests.
"""
def generate(base,name):
 code=''
 if name=='BootstrapTests':code='public static class TicketAdmission{public static void RecoverProps(){}}public static class CommercialBusiness{public static void Bind(Sims3.Gameplay.Abstracts.GameObject o){}public static void Tick(){}public static void Stop(){}}'
 if name=='RetailFlowTests':code='public static class CommercialBusiness{public static void DeliveredVehicles(System.Collections.Generic.List<BasketItem> items,Sims3.Gameplay.Actors.Sim buyer){}public static void RemovedVehicle(StockData s,Sims3.Gameplay.Abstracts.GameObject o){}public static void PlacedVehicle(StockData s,Sims3.Gameplay.Abstracts.GameObject o){}}'
 if name=='BrowseFlowTests':code='public static class CommercialBusiness{public static bool NativeView(Sims3.Gameplay.Abstracts.GameObject o){return true;}public static bool RouteBrowse(Sims3.Gameplay.Actors.Sim a,Sims3.Gameplay.Abstracts.GameObject o){return a.RouteToObjectRadius(o,1.5f);}}public static class TicketAdmission{public static bool Gate(Sims3.Gameplay.Actors.Sim s,BusinessData b){return true;}}'
 if name in ['RestaurantCustomerTests','PurchaseInterestTests']:code='public static class TicketAdmission{public static bool Considering(VisitData v){return false;}}'
 if name=='CustomerRuntimeTests':code='public static class TicketAdmission{public static void Recover(VisitData v){}}'
 if not code:return None
 p=base/'build'/(name+'CommercialBoundary.cs');p.write_text('namespace Elanvr.OpenForBusiness{'+code+'}',encoding='utf8');return p
