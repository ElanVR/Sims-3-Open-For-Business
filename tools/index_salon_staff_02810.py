"""Index the verified installation and its three resource overlays."""
import json
from prepare_salon_staff_02810 import B,O,sha
from index_awning_0271 import junction
def main():
 release=O/'candidate';installed=json.loads((release/'installation.json').read_text(encoding='utf-8-sig'))
 package=json.loads((release/'manifest.json').read_text())
 assert installed['version']=='0.28.10' and installed['game_was_closed']
 assert sha(installed['installed_package'])==installed['installed_sha256']==package['package_sha256']
 plan=json.loads((B/'.project/asset_views.json').read_text());prefix='resources/generated/overlays/salon_staff_0_28_10/'
 junction(B/prefix,O,plan);(B/'.project/asset_views.json').write_text(json.dumps(plan,indent=2))
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text());found=set()
 patches={(p['type'],p['group'],p['instance']):p for p in package['patches']};assert len(patches)==3
 for row in lock['resources']:
  key=(row['type'],row['group'],row['instance'])
  if key in patches:
   patch=patches[key];row.update(path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']);found.add(key)
 assert found==set(patches) and len(lock['resources'])==4161
 lock.update(version='0.28.10',package_sha256=package['package_sha256'])
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2))
 current=json.loads((O/'baseline/current_release.json').read_text())
 current.update(version='0.28.10',candidate=True,package=str(release/'Elanvr_OpenForBusiness_TS3.package'),sha256=package['package_sha256'],assembly_version='0.28.10.0',asset_manifest=str(O/'manifest.json'),installation=installed,salon_appearance_status='autonomous_success_uses_service_eligibility',salon_pose_status='normal_plus_inherited_by_both_bodies_pending_game_validation',in_game_tested=False)
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2))
 page=B/'README.md';text=page.read_text(encoding='utf8');start=text.index('Entrega actual:');end=text.index('\n',start)
 text=text[:start]+'Entrega actual: **0.28.10 candidata**, [continuidad de peluquería y validación de apariencia](docs/PELUQUERIA_0_28_10.md). Verificación local completada; comprobación en TS3 pendiente. `.project/current_release.json` registra la instalación.'+text[end:]
 page.write_text(text,encoding='utf8');print('0.28.10 installation and three resource overlays indexed.')
if __name__=='__main__':main()
