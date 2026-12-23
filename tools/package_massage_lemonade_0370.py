"""0.37.0 on the EXACT 0.36.32 package: TS2 massage table and lemonade stand.

Ports the EP9 (Open For Business) massage table (Swedish, Acupressure, Deep
Tissue, Hot Stone; purchase, learn, ask, give, sell, NPC masseuse) and the
lemonade stand (make & sell, fresh lemonade from TS3 lemons, buy, drink, clean,
smash, price, assign) with the original TS2 rules (BHAV/BCON), animations
(converted clips + 7 jazz graphs), models and strings.

Replaces the DLL and ADDS the staged resources of
D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0 (objects, clips, graphs and
23 private STBL overlays). No base resource other than the script changes; none
of the added keys exists in 0.36.32. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.37.0')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.32/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='386413bef6f45cdf517b631098d5f53739c91bfdf0c1392c0e4224194a5b2e14'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/core/business/BusinessModel.cs'}
EXPECTED_ADDED={'modules/services/massage_lemonade/'+n for n in['LemonadeInteractions.cs','LemonadeService.cs','MassageInteractions.cs','MassageLemonadeObjects.cs','MassageLemonadeScene.cs','MassageLemonadeText.cs','MassageService.cs']}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def staged():
 rows=[]
 for sub in('assets','animations','localization'):
  for r in read(S/sub/'manifest.json')['resources']:rows.append((sub,r))
 return rows
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and set(added)==EXPECTED_ADDED and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.37.0.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_salon_timeout_03627 as timeout_check
 assert timeout_check.main()==0,'Salon phase limit shorter than its clips'
 import verify_restaurant_peer_yield_03628 as peer_check
 assert peer_check.main()==0,'Table wait does not yield to the queued peer scene'
 import verify_restaurant_umbrella_03629 as umbrella_check
 assert umbrella_check.main()==0,'Restaurant work does not fold the umbrella'
 import verify_robot_pickup_03630 as robot_check
 assert robot_check.main()==0,'Switched-off robot still refuses Buy mode pickup'
 import verify_workbench_uv_selectors_03631 as uv_check
 assert uv_check.main()==0,'Workbench UV selector repair contract failed'
 import verify_workbench_cutouts_03632 as cut_check
 assert cut_check.main([])==0,'Composite cutout repair contract failed'
 import verify_massage_lemonade_0370 as ml_check
 assert ml_check.main([])==0,'Massage/lemonade contract failed'
 extra={};kinds={}
 for sub,r in staged():
  key=(r['type'],r['group'],r['instance']);raw=(S/sub/r['file']).read_bytes()
  assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file'];assert key not in original and key not in extra,key
  extra[key]=raw;kinds[sub]=kinds.get(sub,0)+1
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(original,extra,script,replacement,pending)
 count=writer.round_trip(pending,original,extra,script,replacement);assert count==len(original)+len(extra)
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 loc=read(S/'localization/manifest.json');anim=read(S/'animations/manifest.json');assets=read(S/'assets/manifest.json')
 report=dict(status='PASS',version='0.37.0',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.37.0.0',resources=count,replaced_resources=1,added_resources=len(extra),
  added_by_kind=kinds,unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  objects=[dict(label=o['label'],group=o['group'],price=o['price'],catalog=o['visible_in_catalog'])for o in assets['objects']],
  graphs=[g['name']for g in anim['graphs']],locale_tables_added=len(loc['resources']),locale_tables_changed=0,strings_per_locale=len(loc['records']),
  targeted_tests=dict(massage_lemonade='tools/verify_massage_lemonade_0370.py: staged hashes, unique keys absent from 0.36.32, driven graph states and completion markers, text keys in 23 STBLs, TS2 tuning',
   text_catalog='tools/verify_text_catalog_03626.py',salon_timeout='tools/verify_salon_timeout_03627.py',peer_yield='tools/verify_restaurant_peer_yield_03628.py',umbrella='tools/verify_restaurant_umbrella_03629.py',robot_pickup='tools/verify_robot_pickup_03630.py',uv_selectors='tools/verify_workbench_uv_selectors_03631.py',cutouts='tools/verify_workbench_cutouts_03632.py'),
  limits=anim.get('limitations',[])+['Not executed in game: NPC masseuse creation/uniform, scene sync of the two-Sim massage and the lemonade sale, cup handover, stand smash replacement, fresh lemonade lemon consumption.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/MASAJES_Y_LIMONADA_0_37_0.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced +',len(extra),'added',kinds,'; base resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
