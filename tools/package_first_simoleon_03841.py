"""0.38.41 on the EXACT 0.38.40 package (four TS2 gaps, 14/12/2026). User: «Implementa lo siguiente: Recompensa del
primer simoleón ... Estado de la mercancía ... Conversaciones normales ... Bolsas abandonadas ...».
- First Simoleon Award (TS2 BHAV 7FD46CD0:04FE, object 7F1CB141): the original framed first simoleon, private TS3 wall
  object (tools/build_first_simoleon_03841.py), delivered to the owner's inventory at the first sale (FirstSimoleonReward).
- Merchandise condition: TS2 «Crapness Score» (BHAV 0142 per family) from the live item (MerchandiseCondition).
- Ordinary conversations: TS2 STRtoBuyBar on the liking change of every native social with a customer (CustomerConversation).
- Abandoned bags: TS2 bag pile lifetime 32000 ticks (1066.67 sim minutes), items back to stock (CustomerBasket.ExpireAbandoned).
Resources: replaces the DLL and the 23 main STBL (+4 rows each); adds the 10 award resources (model, rig, texture,
footprint, slots, proxy, OBJD/OBJK, NGMP alias); every other resource of 0.38.40 stays byte-identical.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
S=Path('D:/TS3_Modding_Build/OFB/first_simoleon_0_38_41');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.41')
AWARD=S/'assets/manifest.json'
DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.40/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='1087ea96f641a02c93494c310f9109976ef947df158f8ef7819412aad6ec31a7'
EXPECTED_CHANGED={'modules/core/business/BusinessModel.cs','modules/core/business/Market.cs','modules/core/lifecycle/Bootstrap.cs','modules/shared/customers/CustomerBehaviour.cs','modules/shared/localization/OFBLocalization.cs','modules/shared/objects/shopping_bag/scripts/CustomerBasket.cs'}
EXPECTED_ADDED={'modules/shared/customers/CustomerConversation.cs','modules/shared/customers/MerchandiseCondition.cs','modules/shared/objects/first_simoleon/scripts/FirstSimoleonAward.cs'}
EVIDENCE=os.environ.get('OFB_BENCH_EVIDENCE')or'bench pending; offline: compile, 59-suite gate, clothing booth managed flow (tests/run_clothing_booth_tests.py)'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 basehash=sha(BASE);assert basehash==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and set(added)==EXPECTED_ADDED and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.38.41.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_massage_lemonade_0370 as ml_check
 assert ml_check.main([])==0,'Massage/lemonade contract failed'
 import verify_massage_fixes_0372 as fix_check
 assert fix_check.main([])==0,'0.37.2 massage/lemonade fix contract failed'
 import verify_workbench_uv_selectors_03631 as uv_check
 import verify_workbench_cutouts_03632 as cut_check
 import subprocess
 booth=subprocess.run([sys.executable,str(B/'tests/run_clothing_booth_tests.py')],capture_output=True,text=True,cwd=str(B))
 assert booth.returncode==0 and 'managed flow PASS' in booth.stdout,booth.stdout[-2000:]+booth.stderr[-2000:]
 booth_line=booth.stdout.strip().splitlines()[-1]
 kept=dict(original);extra={}
 base=open(BASE,'rb')
 def raw_of(key):e=original[key];base.seek(e[3]);return base.read(e[4])
 st=read(S/'strings_manifest.json');assert st['base_sha256']==BASEHASH and len(st['resources'])==23
 import localize_first_simoleon_03841
 assert st['version']=='0.38.41' and set(st['added_keys'])==set(localize_first_simoleon_03841.strings()),st['added_keys']
 for r in st['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file']
  assert r['type']==0x220557da and key in original and hashlib.sha256(raw_of(key)).hexdigest()==r['replaces_sha256'],('STBL differs from 0.38.40',key)
  del kept[key];extra[key]=raw
 # First Simoleon Award (tools/build_first_simoleon_03841.py): new private resources, never present in 0.38.40.
 award=read(AWARD);assert award['version']=='0.38.41';added=0
 for r in award['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(AWARD.parent/r['file']).read_bytes();assert hashlib.sha256(raw).hexdigest()==r['sha256'],r['file']
  assert key not in original and key not in extra,('award resource already in 0.38.40',key);extra[key]=raw;added+=1
 assert added==10,added
 base.close()
 assert st['runtime_sha256']==sha(B/'modules/shared/localization/OFBLocalization.cs'),'key tree changed after the strings step'
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original)+added,(count,len(original),added)
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.41',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.41.0',resources=count,
  replaced_resources=24,replaced=dict(dll=1,stbl=23),added_resources=added,removed_resources=0,unchanged_previous_resources=len(original)-24,
  base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],booth_flow_tests=booth_line,
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,strings=dict(added=st['added_keys'],tables_changed=23),
  fixes=['First Simoleon Award: the original TS2 framed first simoleon, delivered to the owner inventory at the first sale (also to businesses that already sold), wall object with «Ver»','Merchandise condition: TS2 crapness from the live item (broken, dirty, spoiled) lowers the buy bar','Ordinary conversations: TS2 STRtoBuyBar on the liking change of every native social with a browsing customer','Abandoned bags expire after the TS2 lifetime (1066.67 sim minutes), never in use; their items return to stock'],
  native_game_executed='test bench (lab DLL)' if os.environ.get('OFB_BENCH_EVIDENCE') else 'not yet (bench pending)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if DRY:print('DRY RUN PASS:',count,'resources;',report['package_sha256']);return
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 prev=BASE.parent
 for f in prev.iterdir():
  if f.is_file()and f.suffix=='.md'and f.name!='LEEME.md':shutil.copy2(f,R/f.name)
 shutil.copy2(prev/'LEEME.md',R/'SIN_LIMITE_EMPLEADOS.md')
 doc=B/'docs/HUECOS_TS2_0_38_41.md'
 shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL replaced, 10 award resources added; all other resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
