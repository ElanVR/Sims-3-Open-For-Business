"""Explicit compiler inputs for the existing isolated feature test assemblies.

The full production compilation never uses this hook. New localization tests
provide their own native lookup and execute actual locale/control behavior.
"""
from pathlib import Path
import json,os,re
B=Path(__file__).resolve().parents[1]
def compiler_args(arguments):
 if not isinstance(arguments,(list,tuple))or not arguments:return arguments
 if Path(str(arguments[0])).name.lower()!='csc.exe':return arguments
 sources=[]
 for value in arguments[1:]:
  path=Path(str(value))
  if path.suffix.lower()=='.cs'and path.is_file():sources.append((path,path.read_text(encoding='utf-8-sig')))
 text='\n'.join(s for _,s in sources);extra=[]
 if 'RetailConsideration.CreateBrowse('in text:arguments=list(arguments)+['/define:OFB_LEGACY_BROWSE_FACTORY']
 defines=lambda name:bool(re.search(r'\bclass\s+'+name+r'\b',text))
 if 'OFBLocalization.'in text and not defines('OFBLocalization'):
  extra.append(B/'modules/shared/localization/OFBLocalization.cs')
  if not defines('StringTable'):extra.append(B/'tests/LocalizationLegacyNativeBoundary0300.cs')
 if 'BusinessCatalogIdentity.'in text and not defines('BusinessCatalogIdentity'):
  extra.append(B/'tests/CatalogIdentityLegacyBoundary0320.cs')
 if 'OFBLayoutLocalization.'in text and not defines('OFBLayoutLocalization'):
  extra.append(B/'tests/LocalizationLegacyLayoutBoundary0300.cs')
 if 'LedgerText'in text and not defines('LedgerText'):
  extra.append(B/'tests/LocalizationLegacyLedgerBoundary0300.cs')
 if 'RetailConsideration.'in text and not defines('RetailConsideration'):
  extra.append(B/'tests/RetailLegacyBoundary0301.cs')
 if 'EmployeeRouting.'in text and not defines('EmployeeRouting'):
  extra.append(B/'tests/EmployeeRoutingLegacyBoundary0315.cs')
 if 'PublicRetail.'in text and not defines('PublicRetail'):
  extra.append(B/'tests/PublicRetailLegacyBoundary0316.cs')
 # Legacy feature executables omit the new recovery collaborators. Dedicated
 # 0311 tests execute their actual controllers and native-boundary failures.
 recovery=[]
 # 0330 collaborators omitted by the older startup/removal fixtures. The
 # dedicated perk harness compiles the actual controllers without this hook.
 if 'BusinessPerkRuntime.'in text and not defines('BusinessPerkRuntime'):recovery.append('public static class BusinessPerkRuntime{public static void Start(){}public static void Stop(){}public static void Tick(){}public static void PrepareRemoval(){}public static void Acquired(object sim){}}')
 if 'BusinessInfluence.Owns('in text and not defines('BusinessInfluence'):recovery.append('public static class BusinessInfluence{public static bool Owns(object action){return false;}}')
 if 'VisitLifecycle.'in text and not defines('VisitLifecycle'):recovery.append('public static class VisitLifecycle{public static bool Prune(object s,object v,bool recovering){return false;}public static bool OtherBusiness(object s,object sim){return false;}}')
 if 'EmployeeEmployment.'in text and not defines('EmployeeEmployment'):recovery.append('public static class EmployeeEmployment{public static bool Ensure(object b,object e){return true;}public static void Maintain(object b){}public static void Stop(){}}')
 if 'EmployeeBreaks.'in text and not defines('EmployeeBreaks'):recovery.append('public static class EmployeeBreaks{public static void Clear(ulong id){}public static bool Unrecoverable(object b,object e,object sim,double now){return false;}public static void Stop(){}}')
 # 0312 integration facades for legacy suites; directed tests execute the real helpers.
 if 'BusinessIdlePolicy.'in text and not defines('BusinessIdlePolicy'):recovery.append('public static class BusinessIdlePolicy{public static void Hold(object sim){}public static void Tick(){}public static void Stop(){}}')
 if 'StaffArrival.'in text and not defines('StaffArrival'):
  recovery.append('public static class StaffArrival{public static void Stop(){}'+('public static Sims3.Gameplay.Actors.Sim Instantiate(Sims3.Gameplay.CAS.SimDescription d,Sims3.Gameplay.Core.Lot lot){return d.Instantiate(lot);}'if 'StaffArrival.Instantiate('in text else '')+'}')
 # 0320 pet integration boundaries for LEGACY suites only. They contain no
 # pet cases; the dedicated 0320 suites compile the real pet controllers.
 # Keep these dependencies disabled instead of pulling full pet production
 # into ordinary retail, lifecycle and clothing fixture assemblies.
 if 'PetShop.'in text and not defines('PetShop'):recovery.append('public static class PetShop{public static bool Fixture(object o){return false;}public static bool IsDisplayPet(object o){return false;}public static void Bind(object o){}public static void Refresh(){}public static void Stop(){}public static void RecoverStock(object s){}public static bool Restock(object s,object worker){return false;}public static bool Return(object item){return false;}public static void CommitNpc(object items){}public static void PrepareRemoval(){}public static void RemoveReferences(){}}')
 if 'PetShopCheckout.'in text and not defines('PetShopCheckout'):recovery.append('public static class PetShopCheckout{public static bool Validate(object items,object buyer){return true;}}')
 if 'PetShopBrowse.'in text and not defines('PetShopBrowse'):recovery.append('public static class PetShopBrowse{public sealed class Definition:Sims3.Gameplay.Interactions.InteractionDefinition{public Definition(object stock){}}}')
 if 'List<PetPurchaseData>'in text and not defines('PetPurchaseData'):recovery.append('public class PetPurchaseData{public int World;public bool Done,Refunded;}')
 pet_types=''
 if 'PetShopDisplay'in text and not defines('PetShopDisplay'):pet_types+='public class PetShopDisplay:Sims3.Gameplay.Abstracts.GameObject{}'
 if 'PetSaleToken'in text and not defines('PetSaleToken'):pet_types+='public class PetSaleToken:Sims3.Gameplay.Abstracts.GameObject{public bool Paid;}'
 if pet_types:recovery.append('}namespace Sims3.Gameplay.Objects.ElanvrBusiness{'+pet_types+'}namespace Elanvr.OpenForBusiness{')
 if recovery:
  import hashlib
  name=hashlib.sha256(('\n'.join(str(p)for p,_ in sources)+str(recovery)).encode('utf8')).hexdigest()[:12]
  boundary=B/'build'/('StabilityLegacyBoundary0311_'+name+'.cs');boundary.write_text('namespace Elanvr.OpenForBusiness{'+''.join(recovery)+'}',encoding='utf8');extra.append(boundary)
 if 'Sims3.SimIFace.Objects.EnableDropShadow'in text and not defines('Objects'):
  extra.append(B/'tests/DropShadowLegacyBoundary0316.cs')
 if extra:
  target=os.environ.get('OFB_LOCALIZATION_BOUNDARY_AUDIT')
  if target:
   with open(target,'a',encoding='utf8')as stream:stream.write(json.dumps(dict(sources=[str(p)for p,_ in sources],added=[str(p)for p in extra]))+'\n')
 return list(arguments)+[str(p)for p in extra]
