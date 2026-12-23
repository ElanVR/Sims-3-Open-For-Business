"""Disabled-feature adapters for existing legacy-flow suites.

They intentionally test CAS-normal/ordinary retail. Collection/removal behavior
is exercised separately against its production methods, not these adapters.
"""
from pathlib import Path
def generate(base,name):
 code=''
 if name=='BootstrapTests':
  code='public static class ClothingFittingJourney{public static void RecoverOrphans(){}}public static class ClothingCollection{public static void ScheduleFirstUse(){}public static void AskFirstUse(){}public static void Stop(){}}public static class ClothingAccess{public static void Bind(Sims3.Gameplay.Abstracts.GameObject o){}public static void ScheduleRefresh(){}public static void RefreshAll(){}public static void Restore(){}}public static class ClothingCommunity{public static void Refresh(){}public static void Stop(){}}public static class ModRemoval{public static bool InProgress;public static void Stop(){}public static void Register(){}public static bool Process(){return false;}}'
 if name=='BusinessLotScopeTests':code='public class HouseholdClothing{}public class ClothingBoothMemory{}public static partial class Market{public static void Unregister(BusinessData b){Registry.Data.Businesses.Remove(b);}}'
 if name=='RetailFlowTests':
  code='public class ClothingGarment{}public static class ClothingCollection{public static bool Enabled=false;public static bool Ownable(ClothingGarment g,ClothingCategory c){return true;}public static bool Compatible(ClothingGarment g,Sims3.Gameplay.CAS.SimDescription s,ClothingCategory c){return true;}public static void Stage(ClothingOutfitLine l,Sims3.Gameplay.CAS.SimDescription s){}public static void Rollback(ClothingOutfitLine l){}}'
 if name=='ClothingRuntimeTests':
  code='public static class ClothingCommunity{public static int Price(Sims3.Gameplay.Objects.ElanvrBusiness.ClothingParcel p){return 200*p.Quantity;}}'
 if not code:return None
 p=base/'build'/(name+'ClothingBoundary.cs');p.write_text('namespace Elanvr.OpenForBusiness{'+code+'}',encoding='utf8');return p
