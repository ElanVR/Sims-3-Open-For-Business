from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_laptop_policy_0314 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));assert m['status']=='PASS'and m['regression_suites']==59 and m['directed_checks']==56
 installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package']) and sha(installed['backup'])==m['baseline_sha256']
 backup=O/'metadata_before';backup.mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:
  assert not(backup/n).exists();shutil.copyfile(B/'.project'/n,backup/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/laptop_policy_0_31_4/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.31.3';patches={(p['type'],p['group'],p['instance']):p for p in m['patches']};changed=0
 for row in lock['resources']:
  k=row['type'],row['group'],row['instance']
  if k in patches:
   p=patches.pop(k);row.update(path=prefix+p['file'],size=(O/p['file']).stat().st_size,sha256=p['sha256']);changed+=1
 assert changed==1 and not patches and len(lock['resources'])==4735
 lock.update(version='0.31.4',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.31.3'
 current.update(version='0.31.4',assembly_version='0.31.4.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,localization_status='23_STBL_byte_identical_no_new_text',business_use_status='only_ComputerLaptop_restricted_desktop_native_behavior_restored_pending_native_test',laptop_policy_evidence=prefix+'tests/verification.json')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.31.4 candidata**, [restricción de laptops](docs/LAPTOPS_0_31_4.md). La prohibición general de computadoras afecta solo a ComputerLaptop; las de escritorio recuperan su comportamiento nativo. Conserva las demás reglas, 4734 recursos y 23 idiomas. Pasan 59 suites y 56 comprobaciones dirigidas. Pendiente la prueba nativa del usuario.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md';s=p.read_text(encoding='utf8')
 if 'Desde 0.31.4'not in s:
  with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.31.4 la restriccion general de computadoras en BusinessUseRules reconoce SOLO ComputerLaptop y derivadas por aclaracion del usuario. Computadoras de escritorio conservan Test/autonomia nativos; no extiendas el bloqueo a Computer. Conserva excepcion dirigida del hogar activo, guitarra/lectura/tareas, callbacks y reglas de trabajo. Solo clasificador y version cambian;4734recursos/23STBL identicos,59suites y56checks de restricciones/persistencia con limites nativos simulados. Ver docs/LAPTOPS_0_31_4.md.\n')
 shutil.copyfile(B/'docs/LAPTOPS_0_31_4.md',O/'candidate/LEEME.md');shutil.copyfile(B/'tools/install_laptop_policy_0314.ps1',O/'candidate/install_0.31.4.ps1')
 print('Installed 0.31.4 indexed; laptop-only policy, native game verification pending.')
if __name__=='__main__':main()
