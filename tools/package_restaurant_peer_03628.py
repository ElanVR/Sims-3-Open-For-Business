"""0.36.28 on the EXACT 0.36.27 package: the table wait yields to the tray drop.

Bench run 20261204_095553 (hired_restaurant): after DropTray dispatch released
the diner's RestaurantDiningWait, MaintainWait queued a fresh wait while the
waiter was still at the stove. The receiver RestaurantPeerAction (AddNext) sat
behind it for 75 sim minutes until DropTray failed; NPC parties paid unserved.
RestaurantDiningWait now ends when a RestaurantPeerAction of its party is queued
(TS2 206C also yields through Subqueue - Check 2032; its drop needs no diner action).
tools/verify_restaurant_peer_yield_03628.py checks it.

Replaces only the DLL. Every other resource stays byte-identical.
One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/restaurant_peer_0_36_28');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.28')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.27/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='751e85cfc464d0dc2e8beaa160c70a356c8457780336ae3b90162e6b554054f3'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/restaurant/logic/RestaurantNative.cs'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.28.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_salon_timeout_03627 as timeout_check
 assert timeout_check.main()==0,'Salon phase limit shorter than its clips'
 import verify_restaurant_peer_yield_03628 as peer_check
 assert peer_check.main()==0,'Table wait does not yield to the queued peer scene'
 extra={}
 added=0
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)
 report=dict(status='PASS',version='0.36.28',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.28.0',resources=count,replaced_resources=1,added_resources=added,
  unchanged_previous_resources=len(original)-1,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  targeted_tests=dict(text_catalog='tools/verify_text_catalog_03626.py',salon_timeout='tools/verify_salon_timeout_03627.py',peer_yield='tools/verify_restaurant_peer_yield_03628.py: wait yields to queued RestaurantPeerAction; old rule control fails'),
  locale_tables_changed=0,
  evidence=['Bench 20261204_095553 OFBDebug_Export_A98052D0.xml: Carla RestaurantDiningWait queue[0], RestaurantPeerAction queue[1] from 3691 to 3768; FAIL DropTray SynchronizationFailed; npcFed=1/3','TS2 7FDFFE55:206C Dining - Small Loop -> 2032 Subqueue - Check (Food - Social 0x6F4D7D09, Booth - Social 0xAF6C1193)'],
  limits=['Confirm with the hired_restaurant bench that every NPC party is served.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/RESTAURANTE_BANDEJA_0_36_28.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced; previous resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
