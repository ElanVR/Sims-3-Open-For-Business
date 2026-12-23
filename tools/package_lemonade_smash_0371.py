"""0.37.1 on the EXACT 0.37.0 package: autonomous lemonade-stand smash by Mean-Spirited Sims.

TS2 (Interaction - Smash - TEST, 7F9C13A1:1019) lets only Immaturity Sims smash
the stand autonomously; the approved TS3 equivalent is the Mean-Spirited trait.
Same tests as TS2: not already smashed, never the operator, and an unattended
stand only while it is not being made. Replaces ONLY the DLL; every other
resource of 0.37.0 stays byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S0=Path('D:/TS3_Modding_Build/OFB/massage_lemonade_0_37_0');S=Path('D:/TS3_Modding_Build/OFB/lemonade_smash_0_37_1');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.37.1')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.37.0/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='28b3c8d5539e35d71581d02030e17a58fcc2409a23437827d8da9cf28d901877'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/services/massage_lemonade/LemonadeService.cs','modules/services/massage_lemonade/LemonadeInteractions.cs'}
EXPECTED_ADDED=set()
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
 writer.BASE=BASE;writer.VERSION='0.37.1.0';dll,dllhash,stamp=writer.check_build()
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
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(original,extra,script,replacement,pending)
 count=writer.round_trip(pending,original,extra,script,replacement);assert count==len(original)
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 anim=read(S0/'animations/manifest.json')
 report=dict(status='PASS',version='0.37.1',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.37.1.0',resources=count,replaced_resources=1,added_resources=0,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  change='Autonomous Smash! of the lemonade stand by Mean-Spirited Sims (TS2: Immaturity, Smash - TEST 7F9C13A1:1019); 2% per 10-minute stand tick per Mean-Spirited Sim within 5 m.',
  targeted_tests=dict(massage_lemonade='tools/verify_massage_lemonade_0370.py (now also checks the Mean-Spirited smash gate)',text_catalog='tools/verify_text_catalog_03626.py',salon_timeout='tools/verify_salon_timeout_03627.py',peer_yield='tools/verify_restaurant_peer_yield_03628.py',umbrella='tools/verify_restaurant_umbrella_03629.py',robot_pickup='tools/verify_robot_pickup_03630.py',uv_selectors='tools/verify_workbench_uv_selectors_03631.py',cutouts='tools/verify_workbench_cutouts_03632.py'),
  limits=anim.get('limitations',[])+['Not executed in game: NPC masseuse creation/uniform, scene sync of the two-Sim massage and the lemonade sale, cup handover, stand smash replacement, fresh lemonade lemon consumption, autonomous smash frequency (TS2 chance has no TS3 counterpart).'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/MASAJES_Y_LIMONADA_0_37_0.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced +',len(extra),'added',kinds,'; base resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
