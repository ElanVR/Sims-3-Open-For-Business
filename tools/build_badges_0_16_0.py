"""Verified incremental release: new badge logic, private artwork and layouts."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import script_resource,write_dbpf,fnv
from dbpf import read_index,read_resource
OLD=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.5/Elanvr_OpenForBusiness_TS3.package')
SHA='1e43d486c107171009aa0c00467afb515f9c3d1408816d79a8b4a8391b25949d'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.16.0')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if digest(OLD)!=SHA:raise ValueError('Baseline package changed')
 compile=json.loads((B/'build/compile_manifest.json').read_text());stamp=json.loads((B/'build/verification_stamp.json').read_text());reports=json.loads((B/'build/test_report.json').read_text())
 sources={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'src').glob('*.cs'))}
 tests={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in ('.cs','.py','.tsv')}
 dll=B/'build/Elanvr_OpenForBusiness.dll'
 if compile['version']!='0.16.0.0' or norm(compile['sources'])!=sources or compile['assembly_sha256']!=digest(dll):raise ValueError('Source/assembly mismatch')
 if stamp['assembly_sha256']!=digest(dll) or norm(stamp['tests'])!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json'):raise ValueError('Changed verification inputs')
 if len(reports)!=68 or any(r['exit_code']for r in reports):raise ValueError('Required 68 suites did not pass')
 previous=norm(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources'])
 allowed={'src/'+n+'.cs'for n in ['Bootstrap','BusinessModel','Market','Crafting','CustomerAttention','RestaurantCustomers','Interactions','ClothingRetail','ClothingInteractions','BusinessSocial','RestaurantHostDuty']}
 changed={k for k in previous if previous[k]!=sources.get(k)};added=sources.keys()-previous.keys()
 if not changed<=allowed or added!={'src/TalentBadges.cs','src/BadgeHeadlines.cs','src/BadgeSkillsPanel.cs'}:raise ValueError('Unexpected source scope '+str(changed|added))
 protected=['Checkout.cs','CheckoutScene.cs','CheckoutResult.cs','ShoppingBagPosture.cs','TradeAnimationSession.cs']
 for n in protected:
  if sources['src/'+n]!=previous['src/'+n]:raise ValueError('Protected source changed '+n)
 old={e[:3]:read_resource(OLD,e)for e in read_index(OLD)};new=dict(old);script=next(k for k in old if k[0]==0x073faa07);new[script]=script_resource(dll.read_bytes())
 assets=json.loads((B/'local_ts3_badges/manifest.json').read_text());badge_keys=set()
 for r in assets['resources']:
  p=B/'local_ts3_badges'/r['file']
  if digest(p)!=r['sha256']:raise ValueError('Badge asset changed')
  key=r['type'],r['group'],r['instance'];new[key]=p.read_bytes();badge_keys.add(key)
 layouts=[]
 for suffix in ('TalentTabs','TalentScroll','TalentRow','TalentEmpty','TalentHeadline'):
  label='Elanvr.OpenForBusiness.'+suffix;p=B/'assets'/(label+'.xml');key=(0x025c95b6,0,fnv(label));new[key]=p.read_bytes();badge_keys.add(key);layouts.append(dict(file=p.relative_to(B).as_posix(),key=key,sha256=digest(p)))
 if {k for k in old if new[k]!=old[k]}-{script}-badge_keys:raise ValueError('Unrelated resource changed')
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in new.items()])
 actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new:raise ValueError('Packed resource verification failed')
 manifest=dict(version='0.16.0',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,
  resources=len(actual),test_suites=len(reports),original_oracle_cases=976,badge_rule_checks=1363,badge_runtime_checks=28,badge_asset_checks=361,badge_images=56,badge_layouts=5,
  previous_resources_byte_identical=sum(new[k]==v for k,v in old.items()),changed_non_script_resources=sum(new[k]!=v for k,v in old.items()if k!=script),new_resources=len(new.keys()-old.keys()),
  changed_sources=sorted(changed),new_sources=sorted(added),protected_sources=protected,layouts=layouts,game_controlled=False,saves_changed=False,
  features=['Seven persistent talent badges with original rank thresholds and integer practice controller',
   'Original sale outcome/Charisma lookup and committed cashier/sign awards',
   'Separate original fixed-rate rack restock and receptionist sales practice',
   '56 original PNG assets including +/++ and bronze/silver/gold headlines',
   'Skills/Badges left tabs attached to native Skills panel and selected HUD Sim',
   'One-time migration preserves existing badge levels',
   'Passive ofbbadge diagnostics and non-yielding world cleanup'],
  limitations=['Not executed in TS3; actual UI widgets, positions and activity hooks need user testing',
   'Native TS3 activities/recipes and skills are equivalents rather than original TS2 workstations',
   'Native activity sampling uses half a Sim minute',
   'Headline projection/fade is a TS3 HUD adapter, without full original effect/audio sequencer',
   'TS2 badge booster tokens, memories/wants and instruction system are not fully ported'])
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ('compile_manifest.json','verification_stamp.json','test_report.json','badge_asset_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'local_ts3_badges/manifest.json',OUT/'badge_asset_manifest.json')
 shutil.copyfile(B/'docs/INSIGNIAS_0_16_0.md',OUT/'LEEME.md');shutil.copyfile(B/'docs/INVESTIGACION_INSIGNIAS_TS2.md',OUT/'INVESTIGACION.md')
 for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  content=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('clothing_0_15_5','badges_0_16_0').replace('0.15.5','0.16.0')
  (OUT/name).write_text(content,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:manifest[k]for k in ('version','sha256','resources','test_suites','new_resources','changed_non_script_resources','previous_resources_byte_identical')},indent=2))
if __name__=='__main__':main()
