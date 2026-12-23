"""Attach the new assets to each style and to its own UI component."""
from pathlib import Path
import sys,json,os,subprocess,collections
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_orientation_0_21_5 import digest
O=Path('D:/TS3_Modding_Build/OFB/awning_tool_0_22_0');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.22.0');PREFIX='resources/generated/overlays/awning_tool_0_22_0/'
def key(r):return r['type'],r['group'],r['instance']
def tgi(r):return f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}'
def junction(path,target,views):
 path.parent.mkdir(parents=True,exist_ok=True);target.mkdir(parents=True,exist_ok=True)
 if not path.exists():subprocess.run(['cmd','/c','mklink','/J',str(path),str(target)],capture_output=True,check=True)
 assert os.path.samefile(path,target)
 row=dict(path=path.relative_to(B).as_posix(),target=str(target))
 if row not in views['junctions']:views['junctions'].append(row)
def link(source,target,views):
 if not target.exists():os.link(source,target)
 assert os.path.samefile(source,target)
 row=dict(path=str(target),target=str(source),sha256=digest(source))
 if row not in views['files']:views['files'].append(row)
def main():
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));release=json.loads((R/'manifest.json').read_text(encoding='utf8'));objects=json.loads((B/'.project/objects.json').read_text());views=json.loads((B/'.project/asset_views.json').read_text());bylabel={o['label']:o for o in objects};owned=collections.defaultdict(list);ui=[]
 for r in manifest['resources']:
  if r['label'].startswith('AwningTool')and r['type']not in[0x2f7d0004,0x025c95b6]:owner='Awning'+str(int(r['label'][10:12])*7+5).zfill(3)
  elif r['label'].startswith('Awning')and r['type']==0x319e4f1d:owner=r['label']
  else:ui.append(r);continue
  owned[owner].append(r)
 for label,rows in owned.items():
  obj=bylabel[label];home=B/obj['folder'];folder=home/'revisions/0.22.0';folder.mkdir(parents=True,exist_ok=True);store=O/'object_views'/label;junction(folder/'assets',store,views);records=[]
  for r in rows:
   source=O/r['file'];target=store/Path(r['file']).name;link(source,target,views);records.append(dict(tgi=tgi(r),file='assets/'+target.name,sha256=r['sha256']))
  data=dict(version='0.22.0',role='awning_tool_catalog_and_internal_models',inherits='../0.21.7/manifest.json',resources=records,base_resources_unchanged_if_not_listed=True)
  (folder/'manifest.json').write_text(json.dumps(data,indent=2),encoding='utf8');(folder/'README.md').write_text('# '+label+' — herramienta de toldos 0.22.0\n\nEl catálogo se oculta y se conserva el objeto guardado. Las piezas internas nuevas del estilo se agrupan con su Tile. Los recursos no enumerados conservan la revisión anterior.\n\n'+ '\n'.join('- ['+r['file']+']('+r['file']+')'for r in records)+'\n',encoding='utf8')
  obj['active_revision']=dict(version='0.22.0',folder=folder.relative_to(B).as_posix(),manifest=(folder/'manifest.json').relative_to(B).as_posix())
  for source in ['modules/core/build_buy/AwningBuilder.cs','modules/core/build_buy/AwningGrid.cs','modules/shared/objects/awnings/scripts/AwningCatalog.cs','ui/awning_tool/scripts/AwningToolUI.cs']:
   if source not in obj['scripts']:obj['scripts'].append(source)
  (home/'object.json').write_text(json.dumps(obj,indent=2),encoding='utf8')
  readme=home/'README.md';text=readme.read_text(encoding='utf8');relative='revisions/0.22.0/README.md'
  if relative not in text:readme.write_text(text+'\n[Herramienta de toldos 0.22.0]('+relative+').\n',encoding='utf8')
 for kind,typ in [('textures',0x2f7d0004),('layouts',0x025c95b6)]:
  store=O/'ui_views'/kind;path=B/'ui/awning_tool'/kind/('ported'if kind=='textures'else'packaged');junction(path,store,views)
  for r in ui:
   if r['type']==typ:link(O/r['file'],store/Path(r['file']).name,views)
 (B/'ui/awning_tool/assets.json').write_text(json.dumps(dict(version='0.22.0',scripts=['scripts/AwningToolUI.cs'],layouts='layouts/',textures='textures/ported/',resources=ui),indent=2),encoding='utf8')
 (B/'ui/awning_tool/README.md').write_text('# Herramienta de toldos\n\nControlador, dos layouts privados y cuatro estados del icono original. Texturas exclusivas en `textures/ported/`; layouts empaquetados en `layouts/packaged/`. [Funcionamiento y límites](../../docs/TOLDOS_0_22_0.md).\n',encoding='utf8')
 (B/'.project/objects.json').write_text(json.dumps(objects,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
 lock=json.loads((O/'runtime_before/current_resource_lock.json').read_text());lookup={key(r):r for r in lock['resources']}
 for r in manifest['resources']:
  row=lookup.get(key(r));record=dict(type=r['type'],group=r['group'],instance=r['instance'],path=PREFIX+r['file'],sha256=r['sha256'],size=(O/r['file']).stat().st_size)
  if row is None:lock['resources'].append(record)
  else:row.update(record)
 for row in lock['resources']:
  if row['type']==0x073faa07:row.update(path=PREFIX+'Script_0.22.0.bin',sha256=digest(O/'Script_0.22.0.bin'),size=(O/'Script_0.22.0.bin').stat().st_size)
 lock.update(version='0.22.0',package_sha256=release['package_sha256']);assert len(lock['resources'])==3682
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8');(B/'.project/current_release.json').write_text(json.dumps(dict(version='0.22.0',package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(B/PREFIX/'manifest.json'),in_game_tested=False),indent=2),encoding='utf8')
 p=B/'README.md';text=p.read_text(encoding='utf8');start=text.index('Entrega actual:');end=text.index('\n',start);text=text[:start]+'Entrega actual: **0.22.0 candidata**, [herramienta de toldos en Construir](docs/TOLDOS_0_22_0.md). La revisión oculta los módulos individuales del catálogo y conserva los objetos de partidas anteriores. `.project/current_resource_lock.json` identifica esta entrega; `resource_lock.json` conserva el snapshot 0.21.4.'+text[end:];p.write_text(text,encoding='utf8')
 print('Indexed',len(manifest['resources']),'assets;',len(owned),'object revisions;',len(ui),'UI resources')
if __name__=='__main__':main()
