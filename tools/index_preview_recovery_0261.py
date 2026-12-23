"""Keep the three new layouts in their own UI folders; preserve old revisions."""
from pathlib import Path
import json,os,subprocess
from verify_preview_recovery_0261 import B,O,sha,key
R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.26.1');PREFIX='resources/generated/overlays/sim_preview_0_26_1/'
def junction(p,target,views):
 p.parent.mkdir(parents=True,exist_ok=True)
 if not p.exists():subprocess.run(['cmd','/c','mklink','/J',str(p),str(target)],capture_output=True,check=True)
 assert os.path.samefile(p,target)
 r=dict(path=p.relative_to(B).as_posix(),target=str(target))
 if r not in views['junctions']:views['junctions'].append(r)
def main():
 release=json.loads((R/'manifest.json').read_text());stage=json.loads((O/'manifest.json').read_text());views=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));uis=json.loads((B/'.project/ui_assets.json').read_text(encoding='utf8'))
 junction(B/PREFIX,O,views)
 owners={'ClothingBuy':'clothing/buy','ClothingStyle':'clothing/change_style','Uniform':'employees/uniforms'}
 for r in stage['resources']:
  owner=owners[r['label']];revision=B/'ui'/owner/'revisions/0.26.1';target=O/'ui_views'/owner;target.mkdir(parents=True,exist_ok=True);junction(revision/'layouts',target,views)
  src=O/r['file'];dest=target/src.name
  if not dest.exists():os.link(src,dest)
  assert os.path.samefile(src,dest)
  row=dict(path=str(dest),target=str(src),sha256=r['sha256'])
  if row not in views['files']:views['files'].append(row)
  tgi=f'{r["type"]:08X}:{r["group"]:08X}:{r["instance"]:016X}'
  record=dict(path=(revision/'layouts'/src.name).relative_to(B).as_posix(),source=str(src),kind='packaged_layout',owners=[owner],sha256=r['sha256'],tgi=tgi,evidence=['Restored stable preview 0.26.1'])
  if record not in uis['assets']:uis['assets'].append(record)
  (revision/'manifest.json').write_text(json.dumps(dict(version='0.26.1',tgi=tgi,file='layouts/'+src.name,sha256=r['sha256'],inherits=r['previous_path']),indent=2))
  (revision/'README.md').write_text('# Vista previa restaurada â€” 0.26.1\n\nEl retrato grande usa el visor nativo; los controles y las miniaturas del catÃ¡logo conservan su contenido anterior. Controlador compartido: `ui/shared/sim_preview/scripts/ClothingSimPreview.cs`.\n',encoding='utf8')
  p=B/'ui'/owner/'README.md'
  if p.exists():
   s=p.read_text(encoding='utf8')
   if 'revisions/0.26.1/'not in s:p.write_text(s+'\n[Vista previa restaurada 0.26.1](revisions/0.26.1/README.md).\n',encoding='utf8')
 (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8');(B/'.project/ui_assets.json').write_text(json.dumps(uis,indent=2),encoding='utf8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));patches={key(r):r for r in stage['resources']};patches[key(release['script_resource'])]=release['script_resource']
 for r in lock['resources']:
  if key(r)in patches:
   u=patches[key(r)];r.update(path=PREFIX+u['file'],size=(O/u['file']).stat().st_size,sha256=u['sha256'])
 lock.update(version='0.26.1',package_sha256=release['package_sha256']);assert len(lock['resources'])==3942
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
 current=dict(version='0.26.1',package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(B/PREFIX/'manifest.json'),in_game_tested=False,assembly_version='0.26.1.0')
 if(R/'installation.json').exists():current['installation']=json.loads((R/'installation.json').read_text(encoding='utf-8-sig'))
 else:current['installed_version']='0.26.0'
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);p.write_text(s[:start]+'Entrega actual: **0.26.1**, [recuperación de las vistas previas](docs/RECUPERACION_PREVIEWS_0_26_1.md). Se retira el visor 3D experimental tras el cierre reportado. `.project/current_release.json` registra la instalación.'+s[end:],encoding='utf8')
 print('0.26.1 indexed: three restored UI layout revisions, 3942 resources; earlier objects preserved')
if __name__=='__main__':main()
