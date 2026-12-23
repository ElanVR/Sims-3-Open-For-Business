"""Booth correction: preserve all previous resources except script/pair graphs."""
from pathlib import Path
import hashlib,json,shutil,sys
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import script_resource,write_dbpf,fnv
from dbpf import read_index,read_resource
PREVIOUS=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.0/Elanvr_OpenForBusiness_TS3.package')
SHA='aab9ac9efbee4dd8e0b56777fab6d0f3ab72b9e14f0f7cb4f2b5c435f6daa387'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.15.1')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def normal(d):return {k.replace('\\','/'):v for k,v in d.items()}
def main():
 if digest(PREVIOUS)!=SHA:raise ValueError('Previous installed build changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compile=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));stamp=json.loads((B/'build/verification_stamp.json').read_text(encoding='utf8'));reports=json.loads((B/'build/test_report.json').read_text(encoding='utf8'))
 sources={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'src').glob('*.cs'))};tests={p.relative_to(B).as_posix():digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
 if compile['version']!='0.15.1.0' or normal(compile['sources'])!=sources or compile['assembly_sha256']!=digest(dll) or stamp['assembly_sha256']!=digest(dll) or normal(stamp['tests'])!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json') or len(reports)!=62 or any(r['exit_code']for r in reports):raise ValueError('Changed or unverified build')
 original=normal(json.loads((PREVIOUS.parent/'compile_manifest.json').read_text(encoding='utf8'))['sources']);allowed={'src/'+n+'.cs'for n in ['Bootstrap','ClothingAnimationSession','ClothingBoothSocials','ClothingDiagnostics','ClothingObjects','ClothingTryOn','ClothingWardrobe']};changed={k for k in original if original[k]!=sources.get(k)}
 if changed!=allowed or sources.keys()-original.keys()!={'src/ClothingBoothRouting.cs'}:raise ValueError('Unexpected source changes '+str(changed))
 for file in ('Checkout.cs','CheckoutScene.cs','CheckoutResult.cs','ShoppingBagPosture.cs','TradeAnimationSession.cs'):
  if original['src/'+file]!=sources['src/'+file]:raise ValueError('Protected retail source changed '+file)
 old={e[:3]:read_resource(PREVIOUS,e)for e in read_index(PREVIOUS)}
 if len(old)!=1330:raise ValueError('Unexpected previous resource table')
 script=next(k for k in old if k[0]==0x073faa07);new=dict(old);new[script]=script_resource(dll.read_bytes());graph_names={'ElanvrOFBFittingBoothPair','ElanvrOFBFittingBoothPairModern'};graph_keys={(0x02d5df13,0,fnv(n))for n in graph_names}
 for folder,audit_name in [('local_ts3_clothing_objects','clothing_objects_audit.json'),('local_ts3_clothing_animations','clothing_animation_audit.json')]:
  manifest=json.loads((B/folder/'manifest.json').read_text(encoding='utf8'));audit=json.loads((B/'build'/audit_name).read_text(encoding='utf8'))
  if audit['status']!='PASS' or audit.get('native_game_executed')!=False:raise ValueError('Missing offline audit '+folder)
  for r in manifest['resources']:
   key=(r['type'],r['group'],r['instance']);p=B/folder/r['file']
   if key not in old or digest(p)!=r['sha256']:raise ValueError('Stale input '+str(p))
   if key in graph_keys:new[key]=p.read_bytes()
   elif old[key]!=p.read_bytes():raise ValueError('Unrelated asset changed '+str(p))
 OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*k,v)for k,v in new.items()]);actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new or {k for k in old if actual[k]!=old[k]}!=({script}|graph_keys):raise ValueError('Package changed unrelated resource')
 manifest=dict(version='0.15.1',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(reports),booth_flow_checks=133,previous_resources_byte_identical=1327,changed_sources=sorted(changed),new_sources=['src/ClothingBoothRouting.cs'],changed_graphs=sorted(graph_names),added_resources=0,meshes_rigs_textures_clips_unchanged=True,game_controlled=False,saves_changed=False,
  features=['Exact reserved-pair activation tickets, including already-inside handoff','Separate staging for duplicate original entry/exit routing slots','Native bounded phase and exit completion, outfit101 applied outside SACS event','Public reactions activate for current booth witnesses','Booth stage history and failures survive native log ring and ordinary quit'],
  limitations=['Not executed inside TS3; concurrent native sync/collision/appearance requires user validation','Existing clothing-port limitations documented in 0.15.0 remain'])
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False),encoding='utf8')
 for name in ('compile_manifest.json','verification_stamp.json','test_report.json','clothing_objects_audit.json','clothing_animation_audit.json','clothing_graph_topology_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'docs/CORRECCION_PROBADORES_0_15_1.md',OUT/'LEEME.md');shutil.copyfile(B/'docs/ROPA_PROBADORES_0_15_0.md',OUT/'LIMITES_ROPA.md')
 for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  content=(PREVIOUS.parent/name).read_text(encoding='utf-8-sig').replace('clothing_0_15_0','clothing_0_15_1').replace('0.15.0','0.15.1');(OUT/name).write_text(content,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps(manifest,indent=2))
if __name__=='__main__':main()
