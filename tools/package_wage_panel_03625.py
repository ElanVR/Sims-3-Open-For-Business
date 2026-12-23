"""0.36.25 on the EXACT 0.36.24 package: TS2 UI parity (wage panel, wage levels, hire confirmation, tracker puck).

- Change Wage opens the TS2 Wage Panel (EP3 ui ABBA3900 child 0x000B0000): seven
  levels, wage = fair wage x [25,50,75,100,125,150,175]/100 (Change Wage
  7FC66A2C:1004, BCON 7FD46CD0:015F), TS2 wage faces and names; replaces the
  free numeric text box;
- the tracker shows the seven TS2 wage level names (Update Wage Levels
  7FC67B8C:1008) instead of two;
- hiring Sims who already have jobs asks first (TS2 STR# 0xD8[43]/[44]);
- clicking the collapsed tracker puck cycles Rank / Value / Profit (ABBA8000
  0x0000A002-A004, STR# 0xDB[0..2]).

Replaces the DLL and the 23 main STBL (12 added keys each); adds the WagePanel
layout and the seven TS2 wage-face PNGs. Every other resource stays
byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource
from dbpf import read_resource
from build_localization_stbl_0300 import read_table
S=Path('D:/TS3_Modding_Build/OFB/wage_panel_0_36_25');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.25')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.36.24/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='e83d16a1cb1e4a0c5bc3f219d7fdb95669580ec970bdb10dfef77994ac102ff3'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','ui/business_management/scripts/BusinessDialog.cs','ui/business_hud/scripts/BusinessHud.cs','ui/business_hud/scripts/BusinessPresentation.cs','modules/shared/localization/OFBLocalization.cs','ui/pets/PetPriceDialog.cs','modules/shared/employees/EmployeeHire.cs','modules/shared/employees/EmployeeOrder.cs'}
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def main():
 assert sha(BASE)==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if prior.get(n)!=h);assert set(changed)==EXPECTED_CHANGED and set(sources)==set(prior),changed
 writer.BASE=BASE;writer.VERSION='0.36.25.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 proof=read(S/'wage_panel_results.json');assert proof['passed']
 extra={};loc=read(S/'localization_manifest.json')
 for row in loc['resources']:
  key=row['type'],row['group'],row['instance'];p=S/row['file'];assert key in original and sha(p)==row['sha256'];extra[key]=p.read_bytes()
  old=read_table(read_resource(BASE,original[key]));new=read_table(extra[key]);assert len(new)==len(old)+row['added']and all(new[k]==v for k,v in old.items())
 assert len(extra)==23
 added=0
 for row in read(S/'ui_manifest.json')['resources']:
  key=row['type'],row['group'],row['instance'];raw=(S/row['file']).read_bytes();assert sha(S/row['file'])==row['sha256']
  if key in original:assert read_resource(BASE,original[key])==raw,key;continue
  extra[key]=raw;added+=1
 assert added==8
 script,=[k for k in original if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 base={k:e for k,e in original.items()if k not in extra}
 writer.pack(base,extra,script,replacement,pending)
 count=writer.round_trip(pending,base,extra,script,replacement);assert count==len(original)+added
 report=dict(status='PASS',version='0.36.25',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.36.25.0',resources=count,replaced_resources=24,added_resources=added,
  unchanged_previous_resources=len(original)-24,base=str(BASE),base_sha256=BASEHASH,regression_suites=stamp['test_suites'],native_game_executed=False,
  changed_source_files=changed,added_source_files=[],production_source_hashes=sources,
  targeted_tests=dict(wage_panel=dict(file=str(S/'wage_panel_results.json'),sha256=sha(S/'wage_panel_results.json'))),
  localized_messages=len(loc['messages']),locale_tables_changed=23,
  ts2_reference=['Wage Panel ABBA3900/0x000B0000, Change Wage 7FC66A2C:1004, Update Wage Levels 7FC67B8C:1008, BCON 7FD46CD0:015F [25..175]','STR# 0xD8[43]/[44] hire confirmation','Tracker puck ABBA8000 0x0000A002-A004, STR# 0xDB[0..2]'],
  limits=['Wage panel, hire confirmation and puck cycle need in-game validation by the user.','TS2 has no Danish/Hungarian "Profit: %s"; those two are authored, like Greek.'])
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 doc=B/'docs/PARIDAD_UI_0_36_25.md'
 if doc.exists():shutil.copy2(doc,R/'LEEME.md')
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + 23 STBL replaced, 8 added; previous resources byte-identical');print(report['package_sha256'])
if __name__=='__main__':main()
