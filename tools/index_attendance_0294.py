"""Index the verified installation and its single script resource overlay."""
import json
from prepare_attendance_0294 import B,O,sha
from index_awning_0271 import junction
def main():
 release=O/'candidate';installed=json.loads((release/'installation.json').read_text(encoding='utf-8-sig'))
 package=json.loads((release/'manifest.json').read_text(encoding='utf-8'))
 assert installed['version']=='0.29.4' and installed['game_was_closed']
 assert sha(installed['installed_package'])==installed['installed_sha256']==package['package_sha256']
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf-8'));prefix='resources/generated/overlays/attendance_0_29_4/'
 junction(B/prefix,O,plan);(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf-8'));found=set()
 patches={(p['type'],p['group'],p['instance']):p for p in package['patches']};assert len(patches)==1
 for row in lock['resources']:
  key=(row['type'],row['group'],row['instance'])
  if key in patches:
   patch=patches[key];row.update(path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']);found.add(key)
 assert found==set(patches) and len(lock['resources'])==4161
 lock.update(version='0.29.4',package_sha256=package['package_sha256'])
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf-8')
 current=json.loads((O/'baseline/current_release.json').read_text(encoding='utf-8'))
 current.update(version='0.29.4',candidate=True,package=str(release/'Elanvr_OpenForBusiness_TS3.package'),sha256=package['package_sha256'],assembly_version='0.29.4.0',asset_manifest=str(O/'manifest.json'),installation=installed,debug_status='0.29.3_real_session_persistent_log_captured',attendance_status='autonomous_priority_distractions_fixed_pending_game_validation',in_game_tested=False)
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf-8')
 page=B/'README.md';text=page.read_text(encoding='utf8');start=text.index('Entrega actual:');end=text.index('\n',start)
 text=text[:start]+'Entrega actual: **0.29.4 candidata**, [asistencia y distracciones de empleados](docs/ASISTENCIA_0_29_4.md). Verificación local completada; comprobación en TS3 pendiente. `.project/current_release.json` registra la instalación.'+text[end:]
 page.write_text(text,encoding='utf8');print('0.29.4 installation and its script overlay indexed.')
if __name__=='__main__':main()
