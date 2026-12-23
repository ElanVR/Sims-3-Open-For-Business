"""Index only a verified installation of the load repair."""
from pathlib import Path
import json,hashlib,sys,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/load_crash_0_30_2')
sys.path[:0]=[str(B),str(B/'tools')]
from index_awning_0271 import junction
from package_mod import script_resource
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 m=json.loads((O/'candidate/manifest.json').read_text());installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'))
 assert installed['version']==m['version']=='0.30.2' and sha(installed['installed_package'])==m['package_sha256']
 for name in ['current_release.json','current_resource_lock.json']:shutil.copyfile(B/'.project'/name,O/'before'/name)
 (O/'after').mkdir(exist_ok=True);p=O/'after/Script_0.30.2.bin';p.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()))
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/load_crash_0_30_2/'
 junction(B/prefix,O,plan);(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'))
 for row in lock['resources']:
  if row['type']==0x073faa07:row.update(path=prefix+'after/Script_0.30.2.bin',size=p.stat().st_size,sha256=sha(p))
 lock.update(version='0.30.2',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'))
 current.update(version='0.30.2',assembly_version='0.30.2.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,load_crash_status='named_culture_and_early_constructor_localization_removed_native_validation_pending',last_user_confirmed_working='0.29.5',in_game_tested=False)
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 page=B/'README.md';text=page.read_text(encoding='utf8');start=text.index('Entrega actual:');end=text.index('\n',start);text=text[:start]+'Entrega actual: **0.30.2 candidata**, [reparación de carga](docs/CARGA_0_30_2.md). Carga nativa pendiente de confirmar; última versión funcional según el usuario: 0.29.5.'+text[end:];page.write_text(text,encoding='utf8')
 shutil.copyfile(B/'docs/CARGA_0_30_2.md',O/'candidate/LEEME.md')
 print('0.30.2 indexed; saves untouched; native validation pending.')
if __name__=='__main__':main()
