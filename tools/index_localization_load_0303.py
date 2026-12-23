"""Index only a hash-verified installation of the 0.30.3 candidate."""
from pathlib import Path
import json,sys,hashlib,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/localization_load_0_30_3');sys.path[:0]=[str(B),str(B/'tools')]
from index_awning_0271 import junction
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 m=json.loads((O/'candidate/manifest.json').read_text());installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 (O/'metadata_before').mkdir(exist_ok=True)
 for name in ['current_release.json','current_resource_lock.json']:shutil.copyfile(B/'.project'/name,O/'metadata_before'/name)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/localization_load_0_30_3/';junction(B/prefix,O,plan);(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));strings=json.loads((O/'strings_manifest.json').read_text());patches={(r['type'],r['group'],r['instance']):Path(r['file'])for r in strings['resources']};n=0
 for row in lock['resources']:
  key=(row['type'],row['group'],row['instance']);p=O/'Script_0.30.3.bin'if row['type']==0x073faa07 else patches.get(key)
  if p is not None:row.update(path=prefix+p.relative_to(O).as_posix(),size=p.stat().st_size,sha256=sha(p));n+=1
 assert n==24 and len(lock['resources'])==4166
 lock.update(version='0.30.3',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));current.update(version='0.30.3',assembly_version='0.30.3.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,localization_status='numeric_STBL_generated_keys_23_markers_native_load_pending',load_crash_status='A_and_B_load_pass_new_numeric_helper_awaiting_native_load',retail_consideration_status='0.30.1_code_preserved_pending_behavior_validation',last_user_confirmed_working='0.30.2-diagnostic-B')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);s=s[:start]+'Entrega actual: **0.30.3 candidata**, [localización y reparación de carga](docs/LOCALIZACION_CARGA_0_30_3.md). Pruebas A/B cargan según el usuario; esta implementación numérica espera comprobación nativa.'+s[end:];p.write_text(s,encoding='utf8')
 shutil.copyfile(B/'docs/LOCALIZACION_CARGA_0_30_3.md',O/'candidate/LEEME.md')
 print('0.30.3 indexed: DLL and 23 locale markers; 4142 other resources preserved.')
if __name__=='__main__':main()
