"""0.37.3 on the EXACT 0.37.2 package: toes of every mod animation pointed down.

User report (5/12/2026): in every animation of the mod the tips of the feet
point down. tools/fix_toes_0373.py measured it (toe ~93-110 degrees off its TS3
rest rotation in 1220 clips; native TS3 standing clips keep it at rest), fixed
the cause in tools/animation_retarget.py and corrected only the two toe curves
of every shipped clip (all other bytes of each clip identical).

Also found by the 0.37.3 bench (20261205_094400): when the masseuse and the massagee
routed to the table at the same time and one stood in the other's path, the route
failed and the massage was dropped (MidRoutePushRequested); it is now retried up to
three times, as the fitting booth route does (not when the player cancels).

Replaces the DLL (version 0.37.3) and the staged clips (same keys); every other
resource of 0.37.2 stays byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/toe_fix_0_37_3');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.37.3')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.37.2/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='04118c058ca0a9d14917f4e88197c0935f68b8036f81579d057721678e5420e6'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','modules/services/massage_lemonade/MassageInteractions.cs'}
EVIDENCE='OFB Test Bench runs 20261205_094400 (massage+lemonade, toes compared with 20261205_062149) and 20261205_110951 (massage PASS incl. route retry path); 0.37.2 + lab DLL/clips, video reviewed; see docs/PIES_0_37_3.md'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and not added and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.37.3.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_workbench_uv_selectors_03631 as uv_check
 import verify_workbench_cutouts_03632 as cut_check
 import verify_massage_lemonade_0370 as ml_check
 assert ml_check.main([])==0,'Massage/lemonade contract failed'
 import verify_massage_fixes_0372 as fix_check
 assert fix_check.main([])==0,'0.37.2 massage/lemonade fix contract failed'
 man=read(S/'manifest.json');assert man['source_sha256']==BASEHASH and man['stats']['max_quant_deg']<0.6
 replaced={}
 with BASE.open('rb')as src:
  for r in man['resources']:
   key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes()
   assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file'];assert key in original and key not in replaced,key
   entry=original[key];src.seek(entry[3]);old=src.read(entry[4])
   assert entry[5]==entry[4],('compressed base resource',key);assert hashlib.sha256(old).hexdigest()==r['replaces_sha256'],('0.37.2 clip differs from the fix base',r['name'])
   replaced[key]=raw
 assert len(replaced)==len(man['resources'])>=1200,len(replaced)
 kept={k:v for k,v in original.items()if k not in replaced}
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,replaced,script,replacement,pending)
 count=writer.round_trip(pending,kept,replaced,script,replacement);assert count==len(original)
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.37.3',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.37.3.0',resources=count,replaced_resources=1+len(replaced),
  replaced_by_kind=dict(clips_toe_curves=len(replaced),script=1),unchanged_previous_resources=len(original)-1-len(replaced),base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,toe_stats=man['stats'],
  targeted_tests=dict(toes='tools/fix_toes_0373.py (only toe curve bytes changed per clip; decoded toes = fixed retarget within the 12-bit codec)',retarget='tools/animation_retarget.py toe_local',
   massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',text_catalog='tools/verify_text_catalog_03626.py',uv_selectors='tools/verify_workbench_uv_selectors_03631.py',cutouts='tools/verify_workbench_cutouts_03632.py'))
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/PIES_0_37_3.md','LEEME.md'),(B/'docs/MASAJES_Y_LIMONADA_0_37_0.md','MASAJES_Y_LIMONADA.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL +',len(replaced),'clips (toe curves only); all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
