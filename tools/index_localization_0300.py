"""Index the verified installed script/string overlay, keeping all other paths."""
import json
from prepare_localization_0300 import B,O,sha
from index_awning_0271 import junction
def main():
 release=O/'candidate';installed=json.loads((release/'installation.json').read_text(encoding='utf-8-sig'));package=json.loads((release/'manifest.json').read_text(encoding='utf8'))
 assert installed['version']=='0.30.0'and installed['game_was_closed']and sha(installed['installed_package'])==installed['installed_sha256']==package['package_sha256']
 assert sha(release/'Elanvr_OpenForBusiness_TS3.package')==package['package_sha256'],'Candidate changed after installation'
 for patch in package['patches']:
  path=O/patch['file'];assert path.stat().st_size==patch['size']and sha(path)==patch['sha256'],patch['file']
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/localization_0_30_0/';junction(B/prefix,O,plan);(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));patches={(p['type'],p['group'],p['instance']):p for p in package['patches']};removed={tuple(r[k]for k in('type','group','instance'))for r in package['removed_resources']};rows=[];found=set()
 for row in lock['resources']:
  key=(row['type'],row['group'],row['instance'])
  if key in removed:continue
  if key in patches:
   patch=patches[key];row.update(path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']);found.add(key)
  rows.append(row)
 for key,p in patches.items():
  if key in found:continue
  rows.append(dict(type=p['type'],group=p['group'],instance=p['instance'],path=prefix+p['file'],size=p['size'],sha256=p['sha256'],original_path=None))
 assert len(rows)==package['resources'];lock.update(version='0.30.0',package_sha256=package['package_sha256'],resources=rows);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((O/'baseline/current_release.json').read_text(encoding='utf8'));current.update(version='0.30.0',candidate=True,package=str(release/'Elanvr_OpenForBusiness_TS3.package'),sha256=package['package_sha256'],assembly_version='0.30.0.0',asset_manifest=str(O/'manifest.json'),installation=installed,localization_status='complete_23_native_locale_slots_original_terms_preserved_pending_visual_validation',localization_languages=23,in_game_tested=False)
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 page=B/'README.md';text=page.read_text(encoding='utf8');start=text.index('Entrega actual:');end=text.index('\n',start);text=text[:start]+'Entrega actual: **0.30.0 candidata**, [todos los idiomas y textos originales](docs/IDIOMAS_0_30_0.md). Verificación local completada; comprobación visual en TS3 pendiente. `.project/current_release.json` registra la instalación.'+text[end:];page.write_text(text,encoding='utf8');print('0.30.0 installation and script/string overlay indexed.')
if __name__=='__main__':main()
