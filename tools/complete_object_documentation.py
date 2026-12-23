"""Add catalogue links from split datasets and actual embedded MATD readbacks."""
from pathlib import Path
import json,os,subprocess
from organize_project import B,META,STORE,sha,save
from index_project_assets import token,TYPES
def main():
 objects=json.loads((META/'objects.json').read_text());resources=json.loads((META/'resource_lock.json').read_text())['resources'];bykey={token(r):r for r in resources};views=json.loads((META/'asset_views.json').read_text());known={r['path'].casefold()for r in views['files']};commands=[];command_objects=[];additional=[]
 register=json.loads((B/'local_ts3_register/manifest.json').read_text());restaurant=json.loads((B/'local_ts3_restaurant/manifest.json').read_text());dining={o['label']:o for o in restaurant['objects']};sign=json.loads((B/'local_ts3_open_closed/manifest.json').read_text())
 for obj in objects:
  base=B/obj['folder'];keys=None
  if obj['folder']=='modules/retail/objects/cash_register':keys=register['keys']
  elif obj['label']in dining and obj['business']=='restaurant':keys=dining[obj['label']]['keys']
  elif obj['folder'].startswith('modules/shared/objects/open_closed_sign/variants/'):keys=sign['keys']
  if keys:
   for label,t in [('OBJD',0x319e4f1d),('OBJK',0x02dc343f)]:
    k=token(dict(type=t,group=0,instance=keys[label]));r=bykey[k];category,ext=TYPES[t];name=Path(r['path']).name;dest=base/category/name;target=(B/r['path']).resolve()
    assert dest.drive.casefold()==target.drive.casefold(),'Catalogue supplement unexpectedly crosses a volume'
    if dest.exists():assert os.path.samefile(dest,target)
    else:additional.append(dict(path=str(dest),target=str(target),sha256=r['sha256']))
    if str(dest).casefold()not in known:views['files'].append(dict(path=str(dest),target=str(target),sha256=r['sha256']));known.add(str(dest).casefold())
    if not any(a['tgi']==k for a in obj['resources']):obj['resources'].append(dict(tgi=k,category=category,sha256=r['sha256'],package_source=r['path']))
  models=[a for a in obj['resources']if a['tgi'].startswith('01661233:')]
  if models:
   r=bykey[models[0]['tgi']];commands.append(['dump',str(B/r['path'])]);command_objects.append((obj,r))
 save(META/'catalogue_supplements.json',dict(project=str(B),external_store=str(STORE),junctions=[],files=additional))
 command_file=STORE/'embedded_material_commands.json';save(command_file,commands)
 raw=subprocess.check_output([str(B/'build/object_tools/material_audit_0213_repair.exe'),'batch',str(command_file)],text=True);rows=[json.loads(line)for line in raw.splitlines()];assert len(rows)==len(command_objects)
 for (obj,r),data in zip(command_objects,rows):
  assert sha(B/r['path'])==r['sha256'];save(B/obj['folder']/'materials/native_materials.json',dict(role='documentation_index_only',model_tgi=token(r),model_sha256=r['sha256'],source_model=r['path'],embedded_materials=data['materials']))
 for obj in objects:
  save(B/obj['folder']/'object.json',obj)
  # Objects without custom meshes can inherit native game models.
  (B/obj['folder']/'materials').mkdir(exist_ok=True)
  p=B/obj['folder']/'materials/README.md';p.write_text('# Materiales\n\n`native_materials.json`, cuando existe, es una lectura de los MATD del modelo verificado, no una fuente que el juego cargue. Los MATD reales siguen dentro de MODL/MLOD. `source/` contiene propiedades originales disponibles y `compositors/` las recetas exportadas. Los objetos que heredan modelos del juego pueden no tener un modelo o material propio dentro del paquete.\n',encoding='utf8')
 save(META/'asset_views.json',views);save(META/'objects.json',objects)
 print('Native material indexes:',len(rows),'; supplemental catalogue links:',len(additional))
if __name__=='__main__':main()
