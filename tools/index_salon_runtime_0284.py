import json,os
from prepare_salon_runtime_0284 import B,O,sha
from index_awning_0271 import junction
def key(r):return r['type'],r['group'],r['instance']
def main():
 release=O/'candidate';installed=json.loads((release/'installation.json').read_text(encoding='utf-8-sig'));package=json.loads((release/'manifest.json').read_text(encoding='utf8'));assert installed['version']=='0.28.4'and installed['game_was_closed'];assert sha(installed['installed_package'])==installed['installed_sha256']==package['package_sha256']
 views=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/salon_runtime_0_28_4/';junction(B/prefix,O,views)
 junction(B/'ui/salon/textures',O/'ui/textures',views)
 layout=B/'ui/salon/layouts';layout.mkdir(exist_ok=True);path=layout/'Elanvr.OpenForBusiness.SalonAppearance.xml';source=O/'ui'/path.name
 if not path.exists():os.link(source,path)
 assert os.path.samefile(path,source)
 row=dict(path=str(path),target=str(source),sha256=sha(source))
 if row not in views['files']:views['files'].append(row)
 junction(B/'modules/services/objects/salon_chair/animations/service_0_28_4',O/'animations',views)
 (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));patches={key(r):r for r in package['patches']};seen=set()
 for r in lock['resources']:
  if key(r)in patches:
   patch=patches[key(r)];r.update(path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']);seen.add(key(r))
 assert len(seen)==3
 for k,patch in patches.items():
  if k not in seen:lock['resources'].append(dict(type=k[0],group=k[1],instance=k[2],path=prefix+patch['file'],size=patch['size'],sha256=patch['sha256']))
 assert len(lock['resources'])==4161;lock.update(version='0.28.4',package_sha256=package['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
 current=json.loads((O/'baseline/current_release.json').read_text(encoding='utf8'));current.update(version='0.28.4',candidate=True,package=str(release/'Elanvr_OpenForBusiness_TS3.package'),sha256=package['package_sha256'],assembly_version='0.28.4.0',asset_manifest=str(O/'manifest.json'),installation=installed,salon_completion_status='ported_modal_and_distinct_work_states_pending_game_validation',salon_within_service_repeat_status='runtime_0283_failed_at_selection_and_second_work_candidate_pending',in_game_tested=False);(B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
 page=B/'README.md';text=page.read_text(encoding='utf8');start=text.index('Entrega actual:');end=text.index('\n',start);page.write_text(text[:start]+'Entrega actual: **0.28.4 candidata**, [editor y ciclos de peluquería](docs/PELUQUERIA_0_28_4.md). Verificación local completada; servicio en TS3 pendiente. `.project/current_release.json` registra la instalación.'+text[end:],encoding='utf8')
 (B/'ui/salon/assets.json').write_text(json.dumps(json.loads((O/'assets_manifest.json').read_text(encoding='utf8')),indent=2),encoding='utf8')
 (B/'ui/salon/README.md').write_text('# Apariencia de peluquería\n\nModal portado del layout EP3 `8C159280`; arte propio en `textures/`, layout en `layouts/` y controlador en `scripts/`. Reutiliza el visor 3D compartido aceptado. No entra en CAS.\n\n[Flujo, evidencia y límites](../../docs/PELUQUERIA_0_28_4.md).\n',encoding='utf8')
 uis=json.loads((B/'.project/ui_assets.json').read_text(encoding='utf8'))
 for r in package['patches']:
  if r['type']not in [0x2f7d0004,0x025c95b6]:continue
  path=B/'ui/salon'/('layouts'if r['type']==0x025c95b6 else'textures')/(O/r['file']).name
  record=dict(path=path.relative_to(B).as_posix(),source=str(O/r['file']),kind='packaged_layout'if r['type']==0x025c95b6 else'texture',owners=['salon'],sha256=r['sha256'],tgi=f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}',evidence=['EP3 8C159280, salon 0.28.4'])
  if record not in uis['assets']:uis['assets'].append(record)
 (B/'.project/ui_assets.json').write_text(json.dumps(uis,indent=2),encoding='utf8');print('0.28.4 indexed: private salon UI, two finite-work graphs and DLL; previous objects preserved')
if __name__=='__main__':main()
