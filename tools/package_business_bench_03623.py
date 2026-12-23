"""0.36.23 on the EXACT 0.36.22 package: business bench (shop, clothing, salon, owned).

Bench runs 20261203_143022 and later (new shop/clothing/salon/owned scenarios):
- generated community staff were nameless (Genetics.MakeSim gives no name); in
  TS2 they are ordinary named townies -> CommunityStaff.Name;
- a customer on a car trip continued by NRaas GoHere (LeaderGoHereWith /
  Terrain.GoHere) lost the visit (arrival_no_longer_queued) and lingered ->
  VisitLifecycle keeps the visit while driving within the arrival grace;
- the mod's own club/loft counters let the cashier stop anywhere within 1.5 m
  of the top (any side), so the paired checkout spot fell on the counter and
  every customer failed RouteCustomer -> they now use the front working slot
  (RoutingSlotBase/Corner) like every TS3 counter; base-game counters were fine;
- WorkRegister refusals are now traced (REGISTER_CLAIM_REFUSED/ROUTE_FAIL).

Replaces only the DLL (compile.py + 59-suite gate). Every other resource stays
byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/business_bench_0_36_23');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.23')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.22/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='49ee10fec443a051aaeb7770aa0a4cf570ca87e896458bb918119bfbf501a3c6'
EXPECTED_CHANGED={'modules/core/business/MixedBusiness.cs','modules/pets/logic/PetShopInteraction.cs','modules/core/lifecycle/Bootstrap.cs','modules/shared/employees/CommunityStaff.cs','modules/clothing/logic/ClothingCommunity.cs','modules/shared/customers/VisitLifecycle.cs','modules/core/interactions/Interactions.cs','modules/retail/logic/displays/ShopFixtures.cs','modules/retail/logic/checkout/Checkout.cs','modules/core/business/BusinessSession.cs','modules/shared/customers/CustomerBehaviour.cs','modules/restaurant/logic/RestaurantPeers.cs'}
BEFORE='D:/TS3_Modding_Diagnostics/test_bench/20261203_143022'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.23.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base=dict(original);extra={}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.23',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.23.0',resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  ts2_reference=['TS2 community workers are ordinary named townies','TS2 customers keep their visit while travelling to the lot','TS2 cashier stands behind the register and the customer in front of it'],
  in_game_bench=dict(before=BEFORE),
  limits=['Player clothing/salon purchases open CAS dialogs: native validation by the user.','Arrival grace while driving is 180 sim minutes from admission.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; every other resource byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
