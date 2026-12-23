"""Index the scoped animation revision without moving historical resources."""
from pathlib import Path
import json,os,subprocess
from build_clothing_choreography_0268 import B,O,sha,key
def junction(path,target,views):
 path.parent.mkdir(parents=True,exist_ok=True)
 if not path.exists():subprocess.run(['cmd','/c','mklink','/J',str(path),str(target)],capture_output=True,check=True)
 assert os.path.samefile(path,target)
 entry=dict(path=path.relative_to(B).as_posix(),target=str(target))
 if entry not in views['junctions']:views['junctions'].append(entry)
def main():
 release=O/'candidate';r=json.loads((release/'manifest.json').read_text());assert sha(release/'Elanvr_OpenForBusiness_TS3.package')==r['package_sha256']
 stage=json.loads((O/'manifest.json').read_text());views=json.loads((B/'.project/asset_views.json').read_text())
 prefix='resources/generated/overlays/clothing_choreography_0_26_8/';junction(B/prefix,O,views)
 rows=r['changed_assets']+[r['script_resource']];updates={key(row):row for row in rows}
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text());count=0
 for row in lock['resources']:
  if key(row)in updates:
   u=updates[key(row)];row.update(path=prefix+u['file'],sha256=u['sha256'],size=(O/u['file']).stat().st_size);count+=1
 assert count==33 and len(lock['resources'])==3942
 lock.update(version='0.26.8',package_sha256=r['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2))
 home=B/'modules/clothing/animations/revisions/0.26.8';home.mkdir(parents=True,exist_ok=True);target=O/'animation_views';target.mkdir(exist_ok=True);junction(home/'assets',target,views)
 records=[]
 for row in r['changed_assets']:
  source=O/row['file'];p=target/source.name
  if not p.exists():os.link(source,p)
  assert os.path.samefile(source,p)
  view=dict(path=str(p),target=str(source),sha256=row['sha256'])
  if view not in views['files']:views['files'].append(view)
  records.append(dict(tgi=f'{row["type"]:08X}:{row["group"]:08X}:{row["instance"]:016X}',file='assets/'+p.name,sha256=row['sha256']))
 (home/'manifest.json').write_text(json.dumps(dict(version='0.26.8',resources=records,role='active_clothing_choreography',historical_geometry_preserved=True),indent=2))
 (home/'README.md').write_text('# Coreografía de ropa 0.26.8\n\nGrafos y clips comunes de percheros, vestidores, espejo y banquito; rig del prop de prendas calibrado. [Diagnóstico y contrato](../../../../../docs/COREOGRAFIA_ROPA_0_26_8.md). Los modelos y las rutas de los muebles conservan la orientación 0.26.7.\n',encoding='utf8')
 (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2))
 current=dict(version='0.26.8',candidate=True,package=str(release/'Elanvr_OpenForBusiness_TS3.package'),sha256=r['package_sha256'],asset_manifest=str(O/'manifest.json'),assembly_version='0.26.8.0',embedded_3d_enabled=True,native_render_status='user_confirmed_0.26.5_renderer_unchanged',orientation_status='0.26.7_resources_preserved',choreography_status='awaiting_user_visual_validation',user_testing_preferred=True,in_game_tested=False,video_audit=str(O/'video_audit.json'))
 if(release/'installation.json').exists():current['installation']=json.loads((release/'installation.json').read_text(encoding='utf-8-sig'))
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2))
 page=B/'README.md';s=page.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);page.write_text(s[:a]+'Entrega actual: **0.26.8 candidata**, [continuidad de animaciones de ropa](docs/COREOGRAFIA_ROPA_0_26_8.md). `.project/current_release.json` registra instalación y validación.'+s[z:],encoding='utf8')
 page=B/'modules/clothing/README.md';s=page.read_text(encoding='utf8');link='[Coreografía 0.26.8](animations/revisions/0.26.8/README.md).'
 if link not in s:page.write_text(s+'\n'+link+'\n',encoding='utf8')
 print('0.26.8 indexed: 33 replacements, 32 asset links; furniture geometry, routes, materials, swatches and 3D retained.')
if __name__=='__main__':main()
