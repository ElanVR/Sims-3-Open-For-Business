"""Boundary adapters for earlier single-service regression fixtures.

Those suites keep their previous native world doubles. MixedBusinessRuntimeTests
executes the real service discovery, dispatcher, migration and receipt guards.
"""
from pathlib import Path
def generate(base,name):
 code=None
 if name=='RestaurantDiagnosticsTests':
  code='public static class MixedBusiness{public static string DiagnosticDescription(BusinessData b){return b.Kind.ToString();}}'
 if name=='RestaurantFlowTests':
  code='public enum CustomerActivity{None,Shopping,Dining,Styling}public class StockData{} public static class CustomerIndicators{public static void Hide(VisitData v){}}public static class MixedBusiness{public static bool HasDining(BusinessData b){return true;}public static bool CanStartService(VisitData v){return true;}public static bool FinishDining(BusinessSession s,VisitData v,bool player){return false;}public static bool KeepBrowsing(BusinessSession s,VisitData v){return false;}}'
 if name=='ClothingRuntimeTests':
  code='public static class MixedBusiness{public static bool CanShop(Sims3.Gameplay.Actors.Sim a,BusinessData b){return true;}}'
 if name=='RetailFlowTests':
  code='public enum CustomerActivity{None,Shopping,Dining,Styling}'
 if name=='BrowseFlowTests':
  code='public enum CustomerActivity{None,Shopping,Dining,Styling} public static class MixedBusiness{public static bool CanShop(Sims3.Gameplay.Actors.Sim a,BusinessData b){return true;}}'
 if name=='BusinessLotScopeTests':
  code='public static class MixedBusiness{public static string Description(BusinessData b){return "Servicios del solar";}public static bool HasDining(BusinessData b){return false;}}'
 if name=='CustomerRuntimeTests':
  code='public static class MixedBusiness{public static void RecoverVisit(VisitData v){}}'
 if code is None:return None
 p=base/'build'/(name+'MixedBoundary.cs');p.write_text('namespace Elanvr.OpenForBusiness{'+code+'}',encoding='utf8');return p
