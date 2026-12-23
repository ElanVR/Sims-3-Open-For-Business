import json
from pathlib import Path
from package_hud_0288 import B,O,sha
from index_awning_0271 import junction
def main():
 report=json.loads((O/'candidate/manifest.json').read_text());installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'))
 assert installed['version']=='0.28.8' and sha(installed['installed_package'])==report['package_sha256']==installed['installed_sha256']
 plan=json.loads((B/'.project/asset_views.json').read_text());prefix='resources/generated/overlays/hud_0_28_8/';junction(B/prefix,O,plan);(B/'.project/asset_views.json').write_text(json.dumps(plan,indent=2))
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text());patches={(r['type'],r['group'],r['instance']):r for r in report['patches']};count=0
 for r in lock['resources']:
  key=r['type'],r['group'],r['instance']
  if key in patches:
   p=patches[key];r.update(path=prefix+Path(p['file']).relative_to(O).as_posix(),size=p['size'],sha256=p['sha256']);count+=1
 assert count==5
 lock.update(version='0.28.8',package_sha256=report['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2))
 release=json.loads((O/'baseline/current_release.json').read_text());release.update(version='0.28.8',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=report['package_sha256'],assembly_version='0.28.8.0',installation=installed,in_game_tested=False,asset_manifest=str(O/'manifest.json'),hud_status='auxiliary_images_hidden_unwrapped_skills_single_glyph_wholesale_pending_visual_validation')
 (B/'.project/current_release.json').write_text(json.dumps(release,indent=2))
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);p.write_text(s[:start]+'Entrega actual: **0.28.8 candidata**, [correcciones del HUD de empleados y mayorista](docs/HUD_0_28_8.md). Verificación local completada; comprobación visual en TS3 pendiente.'+s[end:],encoding='utf8')
 print('HUD0.28.8 installation indexed; five resource references updated.')
if __name__=='__main__':main()
