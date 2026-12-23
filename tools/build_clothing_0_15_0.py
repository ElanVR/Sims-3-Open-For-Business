"""Clothing store candidate, preserving all 0.14.4 non-script resources."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
PREVIOUS=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.4/Elanvr_OpenForBusiness_TS3.package')
SHA='e6acdf8e2a9f8f1e2b7ddd79da6c0fe38abbe201f156ea704cb692b073d427ba'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.0')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def normal(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if digest(PREVIOUS)!=SHA:raise ValueError('Previous tested build changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compile=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/verification_stamp.json').read_text(encoding='utf8'));reports=json.loads((B/'build/test_report.json').read_text(encoding='utf8'))
 sources={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'src').glob('*.cs'))};tests={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
 if compile['version']!='0.15.0.0' or normal(compile['sources'])!=sources or compile['assembly_sha256']!=digest(dll) or stamp['assembly_sha256']!=digest(dll) or normal(stamp['tests'])!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json') or len(reports)<60 or any(r['exit_code']for r in reports):raise ValueError('Changed or unverified build')
 original=normal(json.loads((PREVIOUS.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);allowed={'src/Bootstrap.cs','src/Market.cs','src/Registry.cs','src/BusinessSession.cs','src/CustomerBehaviour.cs'}
 changed={k for k in original if original[k]!=sources.get(k)}
 if changed!=allowed:raise ValueError('Unexpected changes to existing source '+str(changed))
 for file in ('Checkout.cs','CheckoutScene.cs','CheckoutResult.cs','ShoppingBagPosture.cs','TradeAnimationSession.cs'):
  if original['src/'+file]!=sources['src/'+file]:raise ValueError('Protected retail source changed '+file)
 old={e[:3]:read_resource(PREVIOUS,e)for e in read_index(PREVIOUS)}
 if len(old)!=953:raise ValueError('Unexpected previous resource table')
 script=next(k for k in old if k[0]==0x073faa07);new=dict(old);new[script]=script_resource(dll.read_bytes())
 assets=[]
 for folder,audit_name in [('local_ts3_clothing_objects','clothing_objects_audit.json'),('local_ts3_clothing_animations','clothing_animation_audit.json')]:
  manifest=json.loads((B/folder/'manifest.json').read_text(encoding='utf8'));audit=json.loads((B/'build'/audit_name).read_text(encoding='utf8'))
  if audit['status']!='PASS' or audit.get('native_game_executed')!=False:raise ValueError('Missing offline audit '+folder)
  for r in manifest['resources']:
   key=(r['type'],r['group'],r['instance']);p=B/folder/r['file']
   if key in new or digest(p)!=r['sha256']:raise ValueError('Private asset collision or stale input '+str(p))
   new[key]=p.read_bytes()
  assets.append(dict(folder=folder,manifest_sha256=digest(B/folder/'manifest.json'),resources=len(manifest['resources']),checks=audit['checks']))
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new or {k for k in old if actual[k]!=old[k]}!={script}:raise ValueError('Package modified unrelated resource')
 manifest=dict(version='0.15.0',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(reports),previous_resources_byte_identical=952,changed_sources=sorted(changed),new_sources=sorted(sources.keys()-original.keys()),added_resources=len(new)-len(old),assets=assets,game_controlled=False,saves_changed=False,
  features=['Four original clothing racks with full/empty models; ten/fifteen units and partial restocking','Colonial and designer booths, original curtains with converted morph channels','Original adult/child browse, garments, stool, fitting, changing and public WooHoo phases','Multi-garment real purchase/gifts and suggested outfit; ordinary NPC fake token distinction','Existing validated checkout; atomic wardrobe delivery and rollback before funds commit','Booth WooHoo, TryForBaby, direct Join handoff, native relationship/pregnancy/jealousy effects','Persisted visibility/preview recovery; bounded animation markers and passive ofbcloth diagnostics'],
  limitations=['Candidate has not been run in TS3; user performs in-game validation','TS3 CAS and wardrobe picker replace TS2 native compiled clothing dialog; TS2 clothing itself is not imported','TS2 Underwear uses TS3 Sleepwear; personalities/short-term relationship/memories use native TS3 adapters','Original facial and audio tracks are not converted','Morph geometry retains original displacement; animated morph normals and designer bulb UV pulse are approximations','Clothing selling is integrated into registered OFB retail businesses; legacy unowned TS2 community-register shopping is not implemented'])
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ('compile_manifest.json','verification_stamp.json','test_report.json','clothing_objects_audit.json','clothing_animation_audit.json','clothing_dds_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/ROPA_PROBADORES_0_15_0.md',OUT/'LEEME.md')
 for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  content=(PREVIOUS.parent/name).read_text(encoding='utf-8-sig').replace('business_0_14_4','clothing_0_15_0').replace('0.14.4','0.15.0').replace('ejecuta ofbdine dump','ejecuta ofbcloth dump');(OUT/name).write_text(content,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:v for k,v in manifest.items()if k not in('features','limitations','new_sources')},indent=2))
if __name__=='__main__':main()
