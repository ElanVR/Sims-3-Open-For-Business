"""Native equipment absent on legacy test lots. New production paths run in FixtureRuntimeTests."""
def generate(base,name):
 code='';extra=''
 if name=='BootstrapTests':code='public static class ClothingSimPreview{public static void StopAll(){}}public static class BusinessCatalogCollection{public static void Start(){}public static void Stop(){}}public static class DisplayFood{public static void Tick(){}public static void Stop(){}}public static class ShopFixtures{public static void Bind(Sims3.Gameplay.Abstracts.GameObject o){}public static void Tick(){}}public static class SaleUse{public static void Bind(Sims3.Gameplay.Abstracts.GameObject o){}public static void RestoreAll(){}}'
 # 0.38.41: Bootstrap starts/stops the ordinary-conversation buy bar listener (modules/shared/customers/CustomerConversation.cs).
 if name=='BootstrapTests':code+='public static class CustomerConversation{public static void Start(){}public static void Stop(){}}'
 if name=='BootstrapTests':code+='public static class BusinessUseRules{public static void Restore(Sims3.Gameplay.Abstracts.GameObject o){}public static void Bind(Sims3.Gameplay.Abstracts.GameObject o){}public static void Refresh(){}public static void Stop(){}}public static class CommunityStaff{public static void Stop(){}}public static class OpenOwnedBusiness{public class Definition:Sims3.Gameplay.Interactions.InteractionDefinition{}public static Sims3.Gameplay.Interactions.InteractionDefinition Singleton=new Definition();}'
 if name=='BusinessLotScopeTests':code+='public static partial class BusinessUI{public static bool ConfirmCreation(Sims3.Gameplay.Actors.Sim a,Sims3.Gameplay.Core.Lot l){return true;}public static bool OpenOwnedCommunity(Sims3.Gameplay.Actors.Sim a){return true;}}'
 if name in ['RetailFlowTests','CommercialVehicleTests']:
  code+='public static class DisplayFood{public static void Sync(Sims3.Gameplay.Objects.CookingObjects.PreparedFood p){}}'
  extra+='namespace Sims3.Gameplay.Objects.CookingObjects{public class PreparedFood:Sims3.Gameplay.Abstracts.GameObject{}}'
 # 0.38.41: Market.Sell grants the TS2 First Simoleon Award (modules/shared/objects/first_simoleon).
 if name in ['RetailFlowTests','CommercialVehicleTests']:code+='public static class FirstSimoleonReward{public static int Calls;public static void Deliver(BusinessData b){Calls++;}}'
 # 0.38.41: CustomerBehaviour.Brain seeds the ordinary-conversation liking baseline (CustomerConversation.Track).
 if name=='CustomerRuntimeTests':code+='public static class CustomerConversation{public static int Tracked;public static void Track(VisitData v){Tracked++;}}'
 if name=='BrowseFlowTests':code+='public static class FixtureMotion{public static bool Pick(object action,VisitData visit,Sims3.Gameplay.Abstracts.GameObject target){return true;}}'
 if name=='BusinessLotScopeTests':code+='public class DisplayFoodHold{}'
 if name in ['RetailFlowTests','CommercialVehicleTests','BusinessLotScopeTests','MerchandiseEligibilityTests','MixedBusinessTests']:extra+='namespace Sims3.Gameplay.Objects.FoodObjects{public class Ingredient:Sims3.Gameplay.Abstracts.GameObject{}}'
 if name=='CommercialVehicleTests':code+='public static class ShopFixtures{public static bool Fixture(Sims3.Gameplay.Abstracts.GameObject obj){return false;}}public class ShopDisplay:Sims3.Gameplay.Abstracts.GameObject{}'
 if name=='MerchandiseEligibilityTests':code+='public static class CommercialBusiness{public static bool Fixture(Sims3.Gameplay.Abstracts.GameObject o){return false;}}public class Ingredient:Sims3.Gameplay.Abstracts.GameObject{}'
 if name=='MerchandiseEligibilityTests':extra+='namespace Sims3.Gameplay.Objects.ElanvrBusiness{public class CommercialAwning:Sims3.Gameplay.Abstracts.GameObject{}}namespace Sims3.Gameplay.Objects.CookingObjects{public class PreparedFood:Sims3.Gameplay.Abstracts.GameObject{}}'
 if not code and not extra:return None
 p=base/'build'/(name+'ShopFixtureBoundary.cs');p.write_text('namespace Elanvr.OpenForBusiness{'+code+'}'+extra,encoding='utf8');return p
