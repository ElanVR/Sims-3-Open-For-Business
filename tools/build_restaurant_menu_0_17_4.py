"""Package a script-only reception repair against installed 0.17.3."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools'),str(B/'tests')]
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
from verify_restaurant_menu_0_17_4 import inputs
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.3/Elanvr_OpenForBusiness_TS3.package')
SHA='8cf709cca56ad2f4dd049ec3d348d5f2bb2fcdfa7e6bff5cea9f6d40d6096835'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.4')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=SHA:raise ValueError('Changed immutable 0.17.3 baseline')
 compiled=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/restaurant_menu_0_17_4_stamp.json').read_text());tests=json.loads((B/'build/restaurant_menu_0_17_4_tests.json').read_text());dll=B/'build/Elanvr_OpenForBusiness.dll'
 sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.17.4.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale compiled inputs')
 if stamp['status']!='PASS'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(B/'build/restaurant_menu_0_17_4_tests.json'):raise ValueError('Stale focused verification')
 if len(tests)!=7 or any(t['exit_code']for t in tests)or{t['name']for t in tests}!={'RestaurantCustomerTests','RestaurantFlowTests','RestaurantRulesTests','RestaurantDiagnosticsTests','MetadataChecks','RestaurantCourseProductionTests','RestaurantServiceCycleTests'}:raise ValueError('Required focused suites missing/failed')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);changed={k for k in previous if previous[k]!=sources.get(k)}
 if changed!={'src/'+n+'.cs'for n in['Bootstrap','RestaurantDiagnostics','RestaurantReception','RestaurantMenuDialog']}or previous.keys()!=sources.keys():raise ValueError('Unexpected source changes '+str(changed))
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};new=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script count')
 script=scripts[0];new[script]=script_resource(dll.read_bytes())
 OUT.mkdir(parents=True,exist_ok=True);pkg=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(pkg,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(pkg,e)for e in read_index(pkg)}
 if actual!=new or {k for k in old if actual[k]!=old[k]}!={script}:raise ValueError('Packed resource readback/delta failed')
 result=dict(version='0.17.4',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=sha(pkg),assembly_sha256=sha(dll),previous_sha256=SHA,resources=len(actual),test_suites=7,test_scope='Focused production reception decisions, modal selection commit/quote, controller, rules, observer, native metadata, additional courses and water/cooking cycles; engine boundaries simulated',changed_sources=sorted(changed),new_resources=0,changed_non_script_resources=0,previous_resources_byte_identical=len(old)-1,game_controlled=False,saves_changed=False,
  features=['Persist accepted food choice and reception acknowledgement independently of menu closing animation','Wait for menu wrapper release before host escort','Recover pre-fix retained food choice without another picker or price change','Cancellation waits for explicit later dish choice instead of automatic popup retry','Distinct modal choice and closing-phase diagnostic events'],
  limitations=['Native reason for the original post-selection interruption remains unconfirmed','No TS3 engine test executed; actual host escort and menu input still need user validation'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in['compile_manifest.json','restaurant_menu_0_17_4_stamp.json','restaurant_menu_0_17_4_tests.json']:shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/RESTAURANTE_MENU_0_17_4.md',OUT/'LEEME.md');shutil.copyfile(B/'research/restaurant_menu_0_17_4/findings.json',OUT/'observed_log_findings.json')
 for name in['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('badges_0_17_3','restaurant_0_17_4').replace('0.17.3','0.17.4');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in['version','sha256','assembly_sha256','resources','test_suites','new_resources','changed_non_script_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
