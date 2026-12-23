"""Add the restaurant candidate to the exact approved 0.11.7 resource table."""
import hashlib,json,shutil,struct,sys
from pathlib import Path
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from package_mod import script_resource,string_table,fnv,write_dbpf
from dbpf import read_index,read_resource
BASELINE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.7/Elanvr_OpenForBusiness_TS3.package')
SHA='bdbf56e00faf4602e1442a0ca6667cf1d0b5c2e116a4aeed72f9a3c4945615ad'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.13.1')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 if digest(BASELINE)!=SHA:raise ValueError('Approved baseline changed')
 dll=B/'build/Elanvr_OpenForBusiness.dll';compile=json.loads((B/'build/compile_manifest.json').read_text());tests=json.loads((B/'build/verification_stamp.json').read_text());reports=json.loads((B/'build/test_report.json').read_text())
 sources={str(p.relative_to(B)):digest(p)for p in sorted((B/'src').glob('*.cs'))}
 testfiles={str(p.relative_to(B)):digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
 if compile['version']!='0.13.1.0' or compile['sources']!=sources or compile['assembly_sha256']!=digest(dll) or tests['assembly_sha256']!=digest(dll) or tests['tests']!=testfiles or tests['report_sha256']!=digest(B/'build/test_report.json') or any(r['exit_code']for r in reports):raise ValueError('Changed or unverified production build')
 old={e[:3]:read_resource(BASELINE,e)for e in read_index(BASELINE)}
 if len(old)!=434:raise ValueError('Unexpected baseline table')
 script=next(k for k in old if k[0]==0x073faa07);new=dict(old);new[script]=script_resource(dll.read_bytes());added=[]
 for directory in(B/'local_ts3_restaurant',B/'local_ts3_restaurant/ui',B/'local_ts3_restaurant_order',B/'local_ts3_restaurant_models',B/'local_ts3_restaurant_reception',B/'local_ts3_restaurant_pass'):
  manifest=json.loads((directory/'manifest.json').read_text(encoding='utf8'))
  for r in manifest['resources']:
   key=r['type'],r['group'],r['instance'];raw=(directory/r['file']).read_bytes()
   override=r.get('override',False)
   model=fnv('Elanvr.OpenForBusiness.Restaurant.Stove.Model');allowed_overrides={(0x8eaf13de,0,model),(0x736884f1,0x18000001,model)}
   if hashlib.sha256(raw).hexdigest()!=r['sha256'] or key in new and not(override and directory==B/'local_ts3_restaurant_pass'and key in allowed_overrides):raise ValueError('Resource conflict or checksum: '+r['file'])
   new[key]=raw;added.append(dict(tgi=list(key),file=r['file'],sha256=r['sha256']))
 strings=json.loads((B/'local_ts3_restaurant/manifest.json').read_text(encoding='utf8'))['strings'];table=fnv('Elanvr.OpenForBusiness.Restaurant.Strings')&0x00ffffffffffffff
 for language in(0,0x13,0x14):
  key=0x220557da,0,(language<<56)|table
  if key in new:raise ValueError('STBL collision')
  new[key]=string_table(strings);added.append(dict(tgi=list(key),file='Restaurant strings '+str(language),sha256=hashlib.sha256(new[key]).hexdigest()))
 OUT.mkdir(exist_ok=True,parents=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,[(*key,value)for key,value in new.items()])
 actual={e[:3]:read_resource(package,e)for e in read_index(package)}
 if actual!=new or {k for k in old if old[k]!=actual[k]}!={script}:raise ValueError('Packaged resources differ from verified inputs')
 previous=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.13.0/Elanvr_OpenForBusiness_TS3.package')
 if digest(previous)!='d0193fc84a6d5ecbbb291fd6e7c37286598b0c96a6a9dab9225eaf57d2e70be1':raise ValueError('Previous restaurant package changed')
 prior={e[:3]:read_resource(previous,e)for e in read_index(previous)}
 changed={k for k in prior if prior[k]!=actual[k]};added_keys=actual.keys()-prior.keys()
 if prior.keys()!=actual.keys() or changed!={script}:raise ValueError('0.13.1 must preserve all 539 previous non-script resources')
 motion_report=json.loads((B/'build/restaurant_motion_audit.json').read_text(encoding='utf8'))
 if motion_report['status']!='PASS' or any(digest(B/file)!=sha for file,sha in motion_report['resources'].items()):raise ValueError('Restaurant motion resources changed after verification')
 unchanged=sum(k[0]!=0x073faa07 and prior[k]==actual[k]for k in prior)


 payload=actual[script];blocks=struct.unpack_from('<H',payload,69)[0];offset=71+blocks*8
 if payload[offset:offset+dll.stat().st_size]!=dll.read_bytes() or any(payload[offset+dll.stat().st_size:]):raise ValueError('Script wrapper mismatch')
 if len(new)!=540:raise ValueError('Unexpected resource count')
 manifest=dict(version='0.13.1',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,baseline_sha256=SHA,sha256=digest(package),assembly_sha256=digest(dll),resources=len(new),baseline_assets_byte_identical=433,new_resources=len(new)-len(old),test_suites=len(reports),previous_restaurant_assets_byte_identical=unchanged,overridden_stove_assets=0,added_since_previous=len(added_keys),changed_since_previous=len(changed),restaurant_motion_audit_sha256=digest(B/'build/restaurant_motion_audit.json'),added=added,
  features=['Live business tracker rebinds on physical lot changes, reset of row/page state and no ownership-based sticky fallback', 'Local scene and deferred HUD actions require the same current world and lot at commit', 'Explicit remote management names selected business/lot without changing the live tracker', 'Customer lookup prefers current lot; register, social and review adapters use target-business lookup', 'Multi-lot production regression tests for same household, worlds, stocks, registers, sessions, loyalty and pending actions', 'Restaurant traces identify business world/lot separately from local party IDs', 'Restaurant NPC decision reuses original dining hunger, shopping, loyalty and podium tariff/value100 rules', 'Shared native overhead interest meter, request-help signals and protected ownership', 'Existing sales techniques influence menu decision with per-customer percentage discount and diminishing history', 'Accepted meal chosen before escort; refused customer exits after native scene disposal without table or charge', 'Shared CustomerReview activities for restaurant decisions, wait, meal and bill', 'Persisted idempotent decisions, explicit player/group choice preserved and existing service isolated', 'Bone-relative reading hand goals and elbow poles resolved against animated spine2; restaurant-only exporter preserves approved retail motion', 'Child standing reading adapts adult goals around child shoulders without stretching joints', 'Original TS2 dining pad accessoryRestaurantCheck and shared pen imported with private restaurant IDs; original waiter prop animations', 'Only new queued native meal cleanup continuations for the exact plate are withdrawn before the customer meal returns', 'Waiter role enforced both at table-clean assignment and execution; no customer/chef/cleaner fallback', 'Host following ends at the exact reserved chair rather than the host waiting point; physical route/refusal diagnostics', 'Explicit seated posture contracts for dining wait, eat wrapper and native child', 'Seat and eat tasks mutually exclusive; no forced reseat during native eating', 'Exact consumed original dish can recover after native final refusal', 'Silent model heartbeat and bounded recent diagnostic event ring', 'Dedicated service worktop RSLT/rig and waiter route, isolated from cooking burner', 'Physical pass acknowledgement overrides ambiguous native return; no requeue or pickup of ready food', 'Chef station idle yields for work/urgent need and returns without blocking waiter surface use', 'Diagnostic console posts managed requests; simulator maintenance executes them', 'Minimal start acknowledgement before snapshots; cached table diagnostics instead of native rescans', 'Automatic passive observer starts with first real dining group; safe shutdown without snapshots', 'Physical customer arrival at podium before table reservation','Original TS2 held menu mesh/texture and standing browse animations, with choice before escort','Host remains reserved through physical group following, seating and podium return','Persisted reception progress and choice recovery','Host station idle at native podium route, yielding and returning for service','Exclusive effective employee/owner roles prevent chefs inheriting waiter duty','Prepared food survives a failed pass placement; retry same plate with original chef, never recook it','Waiter alone collects confirmed pass food and places it in the reserved customer slot','Running native child interactions retain the dining task owner; dining waits end normally before eating','Per-stage actor/role/plate/parent/hand/exit diagnostics','Separate persisted dining groups and exact native table/chair/plate identities','TS2 menu GUIDs, tariff/skill/cook-failure/wait/comp/tip/bill rules reconstructed from installed EP9 routines','Original TS2 host podium and commercial stove meshes/textures, private hybrid rigs and two-tile stove footprint','Original menu-planner artwork and low/upscale take-order body/prop scenes','Native seated eating, physical pass, service, plate cleanup and mailbox invoices','Native dining chairs/stools detected through SittingHelpers and exact table slot pairs','Structural restaurant setup separated from free-seat availability','Diagnostics identify unattached, occupied, unsupported or food-blocked seats','Home creation chooses the business kind, existing retail businesses can convert without losing staff/accounts','Podium registration is available before creating a business; staff can be summoned from the podium','Spanish ES/MX catalog strings use native TS3 language ids','Passive ofbdine diagnostics include registered kind, setup and employee availability'],
  limitations=['Crash exact managed call is not recoverable from the limited minidump; diagnostic hardening requires runtime confirmation', '0.13.1 multi-lot UI and explicit remote integration has not been executed in TS3; native UI/routing and save/load require user testing','Original host greeting/handing/pointing social gestures, facial/sound channels remain pending; child browse adapted from adult standing motion','Original model skin/rest pose verified from packed resources; original object animations and TS2 reflection cube are pending','Kitchen prepares and waiter serves individual native plates; original TS2 group serving tray/dome and batch choreography remain pending','Physical water glasses, seated menu-reading, tipping and tray-drop choreography are not yet ported; drop gameplay uses native floor placement','Dine-and-dash score/memory integration and host catch scene remain pending','Customer dish picker adapts the menu-planner layout, not certified identical to the original customer chooser','TS3 food models are explicit installed native equivalents; TS2 Comfort is mapped to current TS3 mood'],
  game_controlled=False,automatic_fixture_driver=False,commands=['ofbdine start 3','ofbdine status','ofbdine dump','ofbdine stop','ofbdine help','ofbtest start 3'])
 shutil.copyfile(B/'build/restaurant_reading_preview.png',OUT/'lectura_carta.png')
 shutil.copyfile(B/'build/restaurant_menu_preview.png',OUT/'carta_original.png')
 shutil.copyfile(B/'build/restaurant_models_preview.png',OUT/'modelos_restaurante.png')
 (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
 for name in('compile_manifest.json','verification_stamp.json','test_report.json','restaurant_native_audit.json','restaurant_models_audit.json','restaurant_reception_audit.json','restaurant_pass_audit.json','restaurant_motion_audit.json'):shutil.copyfile(B/'build'/name,OUT/name)
 shutil.copyfile(B/'research/restaurant_objects/asset_verification.json',OUT/'restaurant_assets_audit.json')
 shutil.copyfile(B/'docs/RESTAURANTE_0_13_0.md',OUT/'LEEME_RESTAURANTE.md')
 for name,target in[('NEGOCIOS_POR_SOLAR_0_13_1.md','LEEME_NEGOCIOS.md'),('COBERTURA_RESTAURANTE_0_13_1.md','COBERTURA_Y_PENDIENTES.md')]:shutil.copyfile(B/'docs'/name,OUT/target)
 for name in('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
  text=(B/'diagnostics'/name).read_text(encoding='utf-8-sig').replace('manual_0_11_7','restaurant_0_13_1').replace("candidate='0.11.7'","candidate='0.13.1'").replace('ofbtest dump','ofbdine dump')
  (OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print(json.dumps({k:v for k,v in manifest.items()if k not in('added','features','limitations')},indent=2))
if __name__=='__main__':main()
