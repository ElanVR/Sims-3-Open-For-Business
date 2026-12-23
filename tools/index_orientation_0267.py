"""Index exact active resources and link the new revision beside each fixture."""
from pathlib import Path
import json,os,subprocess
from prepare_orientation_0267 import B,O,sha
def key(r):return r['type'],r['group'],r['instance']
def main():
 r=O/'candidate';release=json.loads((r/'manifest.json').read_text());assert sha(r/'Elanvr_OpenForBusiness_TS3.package')==release['package_sha256'];stage=json.loads((O/'manifest.json').read_text())
 prefix='resources/generated/overlays/clothing_orientation_0_26_7/';p=B/prefix;p.parent.mkdir(parents=True,exist_ok=True)
 if not p.exists():subprocess.run(['cmd','/c','mklink','/J',str(p),str(O)],capture_output=True,check=True)
 assert os.path.samefile(p,O);views=json.loads((B/'.project/asset_views.json').read_text());entry=dict(path=p.relative_to(B).as_posix(),target=str(O))
 if entry not in views['junctions']:views['junctions'].append(entry)
 updates={key(row):row for row in release['changed_assets']+[release['script_resource']]};lock=json.loads((O/'baseline/current_resource_lock.json').read_text());count=0
 for row in lock['resources']:
  if key(row)in updates:
   u=updates[key(row)];row.update(path=prefix+u['file'],sha256=u['sha256'],size=(O/u['file']).stat().st_size);count+=1
 assert count==253 and len(lock['resources'])==3942;lock.update(version='0.26.7',package_sha256=release['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
 objects=json.loads((B/'.project/objects.json').read_text());bylabel={obj['label']:obj for obj in objects}
 for asset in stage['objects']:
  obj=bylabel[asset['label']];home=B/obj['folder'];revision=home/'revisions/0.26.7';revision.mkdir(parents=True,exist_ok=True);target=O/'object_views'/obj['folder']/'0.26.7';target.mkdir(parents=True,exist_ok=True);link=revision/'assets'
  if not link.exists():subprocess.run(['cmd','/c','mklink','/J',str(link),str(target)],capture_output=True,check=True)
  assert os.path.samefile(link,target);junction=dict(path=link.relative_to(B).as_posix(),target=str(target))
  if junction not in views['junctions']:views['junctions'].append(junction)
  rows=[row for row in stage['resources']if row['label']==asset['label']or row['label'].startswith(asset['label']+'_')];records=[]
  for row in rows:
   source=O/row['file'];name=f'{row["type"]:08X}_{row["group"]:08X}_{row["instance"]:016X}'+source.suffix;path=target/name
   if not path.exists():os.link(source,path)
   assert os.path.samefile(source,path);view=dict(path=str(path),target=str(source),sha256=row['sha256'])
   if view not in views['files']:views['files'].append(view)
   records.append(dict(tgi=f'{row["type"]:08X}:{row["group"]:08X}:{row["instance"]:016X}',file='assets/'+name,sha256=row['sha256']))
  (revision/'manifest.json').write_text(json.dumps(dict(version='0.26.7',role='active_clothing_orientation_override',resources=records,base_resources_unchanged_if_not_listed=True),indent=2),encoding='utf8');(revision/'README.md').write_text('# '+asset['label']+' — orientación 0.26.7\n\nFrente nativo como el frigorífico y la registradora. Modelos, rig, accesos y animación del mueble comparten ese marco. Recursos anteriores conservados; materiales y swatches sin cambios.\n',encoding='utf8');obj['active_revision']=dict(version='0.26.7',folder=revision.relative_to(B).as_posix(),manifest=(revision/'manifest.json').relative_to(B).as_posix());(home/'object.json').write_text(json.dumps(obj,indent=2),encoding='utf8');page=home/'README.md';s=page.read_text(encoding='utf8')
  if 'revisions/0.26.7/README.md'not in s:page.write_text(s+'\n[Frente nativo 0.26.7](revisions/0.26.7/README.md).\n',encoding='utf8')
 (B/'.project/objects.json').write_text(json.dumps(objects,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
 current=dict(version='0.26.7',candidate=True,package=str(r/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(O/'manifest.json'),assembly_version='0.26.7.0',embedded_3d_enabled=True,native_render_status='user_confirmed_0.26.5_renderer_unchanged',orientation_status='awaiting_user_validation',user_testing_preferred=True,in_game_tested=False)
 if(r/'installation.json').exists():current['installation']=json.loads((r/'installation.json').read_text(encoding='utf-8-sig'))
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8');page=B/'README.md';s=page.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);page.write_text(s[:a]+'Entrega actual: **0.26.7 candidata**, [frente nativo de probadores y percheros](docs/ORIENTACION_ROPA_0_26_7.md). `.project/current_release.json` registra instalación y validación.'+s[z:],encoding='utf8');print('0.26.7 indexed: 253 replacements, 10 fixture revisions, accepted wardrobe and 3D unchanged.')
if __name__=='__main__':main()
