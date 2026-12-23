"""UI-only delta; keep every restaurant, clothing and retail resource intact."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools'),str(B/'tests')]
from package_mod import fnv,script_resource,write_dbpf
from dbpf import read_index,read_resource
from verify_badge_ui_0_17_3 import inputs
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.2/Elanvr_OpenForBusiness_TS3.package')
SHA='02d813af4d48467b674c54556efdcd270952cb1444e26b28ea6391dff82514a2'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.3')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 if sha(OLD)!=SHA:raise ValueError('Changed immutable 0.17.2 baseline')
 compiled=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/badge_ui_0_17_3_stamp.json').read_text());tests=json.loads((B/'build/badge_ui_0_17_3_tests.json').read_text());dll=B/'build/Elanvr_OpenForBusiness.dll'
 sources={p.relative_to(B).as_posix():sha(p)for p in sorted((B/'src').glob('*.cs'))}
 if compiled['version']!='0.17.3.0'or norm(compiled['sources'])!=sources or compiled['assembly_sha256']!=sha(dll):raise ValueError('Stale compiled inputs')
 if stamp['status']!='PASS'or stamp['assembly_sha256']!=sha(dll)or stamp['inputs']!=inputs()or stamp['report_sha256']!=sha(B/'build/badge_ui_0_17_3_tests.json'):raise ValueError('Stale focused verification')
 if len(tests)!=4 or any(t['exit_code']for t in tests)or{t['name']for t in tests}!={'BadgeRulesTests','BadgeRuntimeTests','MetadataChecks','BadgeAssetAudit'}:raise ValueError('Required focused suites missing/failed')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);changed={k for k in previous if previous[k]!=sources.get(k)}
 if changed!={'src/'+n+'.cs'for n in['Bootstrap','BadgeHeadlines','BadgeSkillsPanel','TalentBadges']}or previous.keys()!=sources.keys():raise ValueError('Unexpected source changes '+str(changed))
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};new=dict(old);scripts=[k for k in old if k[0]==0x073faa07]
 if len(scripts)!=1:raise ValueError('Unexpected script count')
 script=scripts[0];new[script]=script_resource(dll.read_bytes());layouts={}
 for name in['TalentTabs','TalentScroll','TalentRow','TalentEmpty','TalentHeadline']:
  file=B/'assets'/('Elanvr.OpenForBusiness.'+name+'.xml');key=(0x025c95b6,0,fnv('Elanvr.OpenForBusiness.'+name));new[key]=file.read_bytes();layouts[key]=file.relative_to(B).as_posix()
 if {layouts[k]:sha(B/layouts[k])for k in layouts}!=stamp['layouts']:raise ValueError('Changed layout after tests')
 delta={k for k in old if old[k]!=new[k]and k!=script};expected={'assets/Elanvr.OpenForBusiness.'+n+'.xml'for n in['TalentTabs','TalentRow','TalentEmpty','TalentHeadline']}
 if {layouts.get(k)for k in delta}!=expected or set(new)!=set(old):raise ValueError('Unexpected package delta')
 OUT.mkdir(parents=True,exist_ok=True);pkg=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(pkg,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(pkg,e)for e in read_index(pkg)}
 if actual!=new:raise ValueError('Packed resource readback failed')
 result=dict(version='0.17.3',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=sha(pkg),assembly_sha256=sha(dll),previous_sha256=SHA,resources=len(actual),test_suites=4,test_scope='Focused badge rules, production badge lifecycle with real native population algorithm, metadata and UI assets; unchanged 0.17.2 game flows not re-executed',changed_sources=sorted(changed),changed_layouts=sorted(expected),new_resources=0,changed_non_script_resources=4,previous_resources_byte_identical=sum(old[k]==new[k]for k in old),game_controlled=False,saves_changed=False,
  features=['Clear inherited monochrome native skill icon tint for original colored badge art','Restore skill ScrollWindow explicitly and call real native PopulateSkills without hiding whole panel','Align list/backdrop/border with the two tabs and restore native geometry on detach','Reuse exact eight-state art of lateral Skills/Badges tabs'],
  limitations=['Native UI rendering, click routing and final visual appearance require user verification in TS3','Original badge rule/port limitations from 0.16.0 remain'])
 (OUT/'manifest.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf8')
 for name in['compile_manifest.json','badge_ui_0_17_3_stamp.json','badge_ui_0_17_3_tests.json','badge_asset_audit.json']:shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/INSIGNIAS_UI_0_17_3.md',OUT/'LEEME.md')
 for name in['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  text=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('restaurant_0_17_2','badges_0_17_3').replace('0.17.2','0.17.3');(OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:result[k]for k in['version','sha256','assembly_sha256','resources','test_suites','new_resources','changed_non_script_resources','previous_resources_byte_identical']},indent=2))
if __name__=='__main__':main()
