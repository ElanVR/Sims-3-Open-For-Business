"""Describe and verify a lossless, compatibility-preserving project layout.

Moves/links are executed by apply_project_structure.ps1 using native cmdlets.
Historical exporters remain at tools/: their __file__ based roots stay valid.
"""
from pathlib import Path
import argparse,hashlib,json,os,re,shutil,sys,time
from concurrent.futures import ThreadPoolExecutor
B=Path(__file__).resolve().parents[1]
META=B/'.project';PLAN=META/'structure.json'
STORE=Path('D:/TS3_Modding_Build/OFB/project_organization_0_21_4')
INSTALLED=Path('D:/Sims 3 Saves/Los Sims 3/Mods/Packages/Elanvr_OpenForBusiness_TS3.package')
def sha(p):
 h=hashlib.sha256()
 with p.open('rb')as f:
  for block in iter(lambda:f.read(65536),b''):h.update(block)
 return h.hexdigest()
def rel(p):return p.relative_to(B).as_posix()
def save(p,obj):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(obj,indent=2,ensure_ascii=False),encoding='utf8')
def source_home(name):
 stem=Path(name).stem
 exact={
 'Bootstrap':'modules/core/lifecycle','Registry':'modules/core/persistence','ModRemoval':'modules/core/lifecycle',
 'BusinessContext':'modules/core/business','BusinessModel':'modules/core/business','BusinessSession':'modules/core/business','MixedBusiness':'modules/core/business','MixedBusinessRules':'modules/core/business',
 'BusinessBuildModelProxy':'modules/core/build_buy','BusinessBuildTools':'modules/core/build_buy','SaleTool':'modules/core/build_buy','WholesaleCatalog':'modules/core/build_buy',
 'BusinessRegister':'modules/retail/objects/cash_register/scripts','RegisterInteractions':'modules/retail/objects/cash_register/scripts','RegisterRouting':'modules/retail/objects/cash_register/scripts','RegisterRules':'modules/retail/objects/cash_register/scripts',
 'RestaurantHostStand':'modules/restaurant/objects/host_stand/scripts','RestaurantHostDuty':'modules/restaurant/objects/host_stand/scripts','RestaurantReception':'modules/restaurant/objects/host_stand/scripts',
 'RestaurantStove':'modules/restaurant/objects/stove/scripts','RestaurantChefDuty':'modules/restaurant/objects/stove/scripts','RestaurantMenu':'modules/restaurant/objects/menu/scripts',
 'ClothingRackUse':'modules/clothing/objects/clothing_racks/scripts','ClothingTryOn':'modules/clothing/objects/fitting_booth/scripts','ClothingBoothRouting':'modules/clothing/objects/fitting_booth/scripts','ClothingBoothSocials':'modules/clothing/objects/fitting_booth/scripts','ClothingChildStool':'modules/clothing/objects/step_stool/scripts',
 'OpenClosedSign':'modules/shared/objects/open_closed_sign/scripts','SignRules':'modules/shared/objects/open_closed_sign/scripts','RestockSign':'modules/shared/objects/restock_sign/scripts',
 'CustomerBagModels':'modules/shared/objects/shopping_bag/scripts','CustomerBasket':'modules/shared/objects/shopping_bag/scripts','ShoppingBagPosture':'modules/shared/objects/shopping_bag/scripts','BasketItem':'modules/shared/objects/shopping_bag/scripts','CustomerAward':'modules/shared/objects/customer_award/scripts',
 'BusinessHud':'ui/business_hud/scripts','BusinessPresentation':'ui/business_hud/scripts','BusinessUI':'ui/business_hud/scripts','BusinessDialog':'ui/business_management/scripts','BusinessPerksDialog':'ui/perks/scripts','BusinessCatalogCollection':'ui/catalog_collection/scripts',
 'BadgeHeadlines':'ui/badges/scripts','BadgeSkillsPanel':'ui/badges/scripts','EmployeeMarkers':'ui/employees/scripts','EmployeePresentation':'ui/employees/scripts','ClothingCollectionDialog':'ui/clothing/scripts','ClothingCategoryMenu':'ui/clothing/scripts','RestaurantMenuDialog':'ui/restaurant/scripts',
 'PurchaseInterestMeter':'ui/purchase_interest/scripts','CustomerIndicators':'ui/purchase_interest/scripts','PurchaseInterestDiagnostics':'ui/purchase_interest/diagnostics','Ts2Skin':'ui/shared/scripts','UiFontGuard':'ui/shared/scripts',
 'TalentBadges':'modules/shared/badges','CatalogDiagnostics':'modules/core/diagnostics','ClothingDiagnostics':'modules/clothing/diagnostics','RestaurantDiagnostics':'modules/restaurant/diagnostics','RestaurantTableDiagnostics':'modules/restaurant/diagnostics',
 'FixtureCatalog':'modules/retail/generated','FixtureMotion':'modules/retail/logic/displays','ShopFixtures':'modules/retail/logic/displays','DisplayFood':'modules/retail/logic/displays','CommercialObjects':'modules/shared/object_adapters','ClothingObjects':'modules/clothing/object_adapters',
 'Crafting':'modules/services/logic','Services':'modules/restaurant/logic/native_services','Interactions':'modules/core/interactions','BusinessSocial':'modules/shared/socials','PerkSelection':'modules/shared/perks',
 'Market':'modules/core/business','Transaction':'modules/retail/logic','TradeAnimationSession':'modules/retail/logic/animations','OriginalCustomerTuning':'modules/shared/customers',
 }
 if stem in exact:return exact[stem]
 for prefix,folder in [('Checkout','modules/retail/logic/checkout'),('Restaurant','modules/restaurant/logic'),('Clothing','modules/clothing/logic'),('Ticket','modules/ticket_venues/logic'),('Customer','modules/shared/customers'),('Employee','modules/shared/employees'),('Commercial','modules/retail/logic')]:
  if stem.startswith(prefix):return folder
 raise ValueError('Unclassified production source: '+name)
def ui_home(name):
 if 'Clothing'in name:return'ui/clothing'
 if 'Talent'in name:return'ui/badges'
 if 'Employee'in name or '.Hire.'in name:return'ui/employees'
 if '.Tracker.'in name:return'ui/purchase_interest'
 if '.Price.'in name:return'ui/pricing'
 if '.Panel.'in name:return'ui/business_hud'
 raise ValueError('Unclassified authored UI: '+name)
def dataset_home(name):
 if name=='local_refs':return'infrastructure/references/ts3'
 if name=='local_ts2_ui':return'resources/original/ts2_ui'
 if name=='build_restos_verificados_0_10_3':return'resources/archive/restaurant/verified_0_10_3'
 suffix=name.removeprefix('local_ts3_')
 if suffix.startswith('clothing_ui'):return'resources/generated/ui/'+suffix
 if suffix.startswith('clothing'):return'resources/generated/clothing/'+suffix
 if suffix.startswith('restaurant'):return'resources/generated/restaurant/'+suffix
 if suffix in ['trade_objects','trade_animations','register','shop_fixtures','fixture_motion','car_display_fix','commercial_objects','commercial_animations']:return'resources/generated/retail/'+suffix
 if suffix.startswith(('catalog_repairs','surface_repairs','ticket_0')):return'resources/generated/overlays/'+suffix
 if suffix=='badges':return'resources/generated/ui/badges'
 return'resources/generated/shared/'+suffix
def files_under(folder):
 # Walk each data root, including its intentionally external junctions, once.
 seen=set()
 for root,dirs,files in os.walk(folder,followlinks=True):
  actual=os.path.normcase(os.path.realpath(root))
  if actual in seen:dirs[:]=[];continue
  seen.add(actual)
  for name in files:yield Path(root)/name
def plan():
 if PLAN.exists():raise RuntimeError('Organization plan already exists; use status/verify')
 META.mkdir(exist_ok=True);STORE.mkdir(parents=True,exist_ok=True)
 owner=STORE/'owner.json'
 if owner.exists():assert json.loads(owner.read_text())['project']==str(B)
 else:save(owner,dict(project=str(B)))
 sources=[dict(old=rel(p),new=source_home(p.name)+'/'+p.name)for p in sorted((B/'src').glob('*.cs'))]
 layouts=[dict(old=rel(p),new=ui_home(p.name)+('/textures/'if p.suffix=='.png'else'/layouts/')+p.name)for p in sorted((B/'assets').iterdir())if p.is_file()]
 roots=sorted([p for p in B.iterdir()if p.is_dir()and(p.name.startswith('local_ts3_')or p.name in ['local_refs','local_ts2_ui','build_restos_verificados_0_10_3'])])
 directories=[dict(old=rel(p),new=dataset_home(p.name),existing_junction=p.is_junction(),resolved=str(p.resolve()))for p in roots]
 paths=set(B/x['old']for x in sources+layouts)
 for p in roots:paths.update(files_under(p))
 paths.update(p for folder in ['tools','tests']for p in(B/folder).iterdir()if p.is_file()and p.suffix in['.py','.cs','.ps1','.tsv']and p.name not in['organize_project.py','apply_project_structure.ps1'])
 paths.update([B/'compile.py',B/'package_mod.py'])
 ordered=sorted(paths);print('Hashing',len(ordered),'protected files',flush=True)
 def fingerprint(p):return dict(path=rel(p),sha256=sha(p),size=p.stat().st_size)
 with ThreadPoolExecutor(max_workers=2)as pool:protected=list(pool.map(fingerprint,ordered))
 save(STORE/'protected_files.json',protected)
 for p in [B/'build/Elanvr_OpenForBusiness.dll',B/'build/compile_manifest.json']:
  shutil.copyfile(p,STORE/('before_'+p.name))
 installed=dict(path=str(INSTALLED),sha256=sha(INSTALLED))
 manifest=dict(schema=1,project=str(B),external_store=str(STORE),sources=sources,ui_sources=layouts,directories=directories,protected=protected,installed=installed,created_at=time.strftime('%Y-%m-%dT%H:%M:%S'),status='PLANNED')
 save(PLAN,manifest);save(STORE/'structure_before.json',manifest)
 print('Plan ready:',len(sources),'C# files;',len(layouts),'UI sources;',len(directories),'data roots',flush=True)
def verify(content=False):
 m=json.loads(PLAN.read_text());checks=0
 for row in m['sources']+m['ui_sources']:
  a,b=B/row['old'],B/row['new'];assert a.exists()and b.exists()and os.path.samefile(a,b),(row,'Hard link identity changed');checks+=1
 for row in m['directories']:
  a,b=B/row['old'],B/row['new'];assert a.exists()and b.exists()and os.path.samefile(a,b),(row,'Directory compatibility link changed');checks+=1
 if content:
  def check(row):
   p=B/row['path'];assert p.is_file()and p.stat().st_size==row['size']and sha(p)==row['sha256'],row['path'];return 1
  with ThreadPoolExecutor(max_workers=2)as pool:checks+=sum(pool.map(check,m['protected']))
  assert sha(Path(m['installed']['path']))==m['installed']['sha256'],'Installed mod changed';checks+=1
 print(json.dumps(dict(status='PASS',checks=checks,content_compared=content,installed_mod_changed=False if content else None)))
 if content:save(META/'migration_audit.json',dict(status='PASS',checks=checks,protected_files=len(m['protected']),installed_sha256=m['installed']['sha256'],game_executed=False))
def main():
 p=argparse.ArgumentParser();p.add_argument('command',choices=['plan','verify','audit','status']);a=p.parse_args()
 if a.command=='plan':plan()
 elif a.command in['verify','audit']:verify(a.command=='audit')
 else:
  m=json.loads(PLAN.read_text());print(json.dumps({k:m[k]for k in['status','project','external_store']}));verify()
if __name__=='__main__':main()
