"""0.37.2 on the EXACT 0.37.1 package: massage table and lemonade stand fixes found in game.

In-game test bench (0.37.1) findings, all fixed here:
- Give massage: the masseuse's autonomous action (phone) kept the follower queued
  until the start sync timed out; it is now cancelled first and the follower is
  queued once she is free. Terrain.RouteAway (clearing the partner's path) is never cut.
- A townie that bought a massage on its own had its 'go home' cancelled and
  re-bought it in a loop; only player-controlled Sims drop an autonomous action,
  leaving customers are not picked, and an NPC that left the lot does not come back.
- Hot stones / oil bottle left in hand at the end reset the masseuse (props released).
- NPC masseuse spawned on the street: attends from wherever she is.
- Lemonade customers (buy, clean, smash) failed to route: the TS2 customer spot is
  inside the stand's own footprint; the route to it ignores only the stand.
- Fresh lemonade asked for a 'Lemon' ingredient that TS3 does not have: two limes
  (base game) are used instead, or a Lemon ingredient if other content adds one.
- Lemonade choreography rebuilt (tools/fix_lemonade_anims_0372.py): seated clips in
  the crate slot rotated 90 degrees (operator faced sideways); hands follow the
  pitcher/lemon/sugar and the cup to the mouth (TS2 arm chains share one control
  bone, tools/ik_targets_0372.py); a looped 'Seated' state keeps the waiting
  operator on the crate (he stood up beside the stand between clips); the bought
  cup takes the TS2 grip pose (o2a-lemonadeStand-rhCup-pose) in the sale and drink.
- Table stones floated above the board at rest and showed on the back in every
  massage: rig, skin and stone geometry bound to the TS2 hidden pose inside the board,
  shadows rebuilt (tools/fix_massage_stones_0372.py; a rig-only change had no effect in game).

Replaces the DLL and the staged resources (same keys), adds the new lemonade clips;
every other resource of 0.37.1 stays byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/massage_fixes_0_37_2');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.37.2')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.37.1/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='e53317a6f8d96c5d9c2723fecd5bacfd297aa305d94c59be5333d9169ece0f08'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs'}|{'modules/services/massage_lemonade/'+n for n in['MassageInteractions.cs','MassageService.cs','MassageLemonadeScene.cs','LemonadeService.cs','LemonadeInteractions.cs']}
EXPECTED_ADDED=set()
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def staged():
 rows=[]
 for sub in('assets','animations'):
  for r in read(S/sub/'manifest.json')['resources']:rows.append((sub,r))
 return rows
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and set(added)==EXPECTED_ADDED and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.37.2.0';dll,dllhash,stamp=writer.check_build()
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
 import verify_massage_fixes_0372 as fix_check
 assert fix_check.main([])==0,'0.37.2 massage/lemonade fix contract failed'
 # Replaced resources: same key as in 0.37.1, staged with their hashes and the hash they replace.
 replaced={};kinds={};added=[]
 with BASE.open('rb')as src:
  for sub,r in staged():
   key=(r['type'],r['group'],r['instance']);raw=(S/sub/r['file']).read_bytes()
   assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file'];assert key not in replaced,key
   if r['replaces_sha256']is None:
    assert sub=='animations'and key not in original,key;replaced[key]=raw;added.append(key);kinds[sub+'_added']=kinds.get(sub+'_added',0)+1;continue
   assert key in original,key;entry=original[key];src.seek(entry[3]);old=src.read(entry[4])
   assert entry[5]==entry[4],('compressed base resource',key);assert hashlib.sha256(old).hexdigest()==r['replaces_sha256'],('0.37.1 resource differs from the fix base',r['file'])
   replaced[key]=raw;kinds[sub]=kinds.get(sub,0)+1
 anim=read(S/'animations/manifest.json')['resources']
 assert kinds=={'assets':5,'animations':sum(1 for r in anim if r['replaces_sha256']),'animations_added':sum(1 for r in anim if not r['replaces_sha256'])},kinds
 assert kinds['animations_added']==10 and kinds['animations']>=12,kinds
 kept={k:v for k,v in original.items()if k not in replaced}
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,replaced,script,replacement,pending)
 count=writer.round_trip(pending,kept,replaced,script,replacement);assert count==len(original)+len(added)
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.37.2',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.37.2.0',resources=count,replaced_resources=1+len(replaced)-len(added),added_resources=len(added),
  replaced_by_kind=dict(kinds,script=1),unchanged_previous_resources=len(original)-1-(len(replaced)-len(added)),base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],
  native_game_executed=True,native_game_evidence='OFB Test Bench runs 20261205_062149 (massage), 20261205_075153 and 20261205_084038 (lemonade), 0.37.1 + lab DLL/resources, video reviewed frame by frame; see docs/MASAJES_Y_LIMONADA_0_37_0.md',
  changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  replaced_resources_detail=[dict(file=r['file'],kind=sub,sha256=r['sha256'],replaces_sha256=r['replaces_sha256'])for sub,r in staged()],
  targeted_tests=dict(massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',stones='tools/fix_massage_stones_0372.py (rig+skin+stone geometry at the TS2 hidden pose; stones inside the board at rest; only stone VBUF/SKIN chunks changed)',lemonade='tools/fix_lemonade_anims_0372.py (seat contract, hand contacts < 12 cm, Seated state, cup grip; IK tools/ik_targets_0372.py)',
   text_catalog='tools/verify_text_catalog_03626.py',salon_timeout='tools/verify_salon_timeout_03627.py',peer_yield='tools/verify_restaurant_peer_yield_03628.py',umbrella='tools/verify_restaurant_umbrella_03629.py',robot_pickup='tools/verify_robot_pickup_03630.py',uv_selectors='tools/verify_workbench_uv_selectors_03631.py',cutouts='tools/verify_workbench_cutouts_03632.py'))
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/MASAJES_Y_LIMONADA_0_37_0.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL +',len(replaced)-len(added),'replaced +',len(added),'added',kinds,'; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
