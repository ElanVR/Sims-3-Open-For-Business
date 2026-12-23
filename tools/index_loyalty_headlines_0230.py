"""Register the isolated loyalty overlay and its own UI asset folders."""
from pathlib import Path
import hashlib,json,os,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/loyalty_headlines_0_23_0');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.23.0');PREFIX='resources/generated/overlays/loyalty_headlines_0_23_0/'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 manifest=json.loads((O/'manifest.json').read_text());release=json.loads((R/'manifest.json').read_text());views=json.loads((B/'.project/asset_views.json').read_text());ui=B/'ui/customer_loyalty'
 for path,target in [(B/PREFIX,O),(ui/'layouts/packaged',O/'ui_views/layouts'),(ui/'textures/ported',O/'ui_views/textures')]:
  path.parent.mkdir(parents=True,exist_ok=True);target.mkdir(parents=True,exist_ok=True)
  if not path.exists():subprocess.run(['cmd','/c','mklink','/J',str(path),str(target)],capture_output=True,check=True)
  assert os.path.samefile(path,target);row=dict(path=path.relative_to(B).as_posix(),target=str(target))
  if row not in views['junctions']:views['junctions'].append(row)
 for row in manifest['resources']:
  source=O/row['file'];target=O/'ui_views'/('layouts'if row['type']==0x025c95b6 else'textures')/source.name
  if not target.exists():os.link(source,target)
  assert os.path.samefile(source,target);link=dict(path=str(target),target=str(source),sha256=sha(source))
  if link not in views['files']:views['files'].append(link)
 (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
 (ui/'assets.json').write_text(json.dumps(dict(version='0.23.0',scripts=['scripts/CustomerLoyaltyHeadlines.cs'],resources=manifest['resources'],original_source_manifest=PREFIX+'manifest.json',documentation='../../docs/FIDELIDAD_0_23_0.md'),indent=2),encoding='utf8')
 (ui/'README.md').write_text('# Indicadores de fidelidad\n\n[Funcionamiento, evidencia y límites](../../docs/FIDELIDAD_0_23_0.md).\n\n- `scripts/`: presentación sobre clientes.\n- `layouts/`: layout privado y copia empaquetada.\n- `textures/ported/`: las cuatro imágenes originales, usadas solo aquí.\n- `assets.json`: TGIs, hashes y procedencia.\n- La selección de intensidad está en `modules/shared/customers/CustomerLoyaltyFeedback.cs`.\n',encoding='utf8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text())
 for row in lock['resources']:
  if row['type']==0x073faa07:row.update(path=PREFIX+'Script_0.23.0.bin',sha256=sha(O/'Script_0.23.0.bin'),size=(O/'Script_0.23.0.bin').stat().st_size)
 for row in manifest['resources']:lock['resources'].append(dict(type=row['type'],group=row['group'],instance=row['instance'],path=PREFIX+row['file'],sha256=row['sha256'],size=(O/row['file']).stat().st_size))
 assert len(lock['resources'])==3689;lock.update(version='0.23.0',package_sha256=release['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
 current=dict(version='0.23.0',package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(B/PREFIX/'manifest.json'),in_game_tested=False)
 if(R/'installation.json').exists():current['installation']=json.loads((R/'installation.json').read_text(encoding='utf-8-sig'))
 else:current['installed_version']='0.22.2'
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);p.write_text(s[:start]+'Entrega actual: **0.23.0 candidata**, [indicadores de fidelidad originales](docs/FIDELIDAD_0_23_0.md). `.project/current_release.json` distingue la candidata de la versión instalada. Los toldos conservan el estado pendiente de prueba de la 0.22.2. `resource_lock.json` conserva el snapshot 0.21.4.'+s[end:],encoding='utf8')
 print('Indexed loyalty UI separately; 3689 resources; existing object revisions preserved')
if __name__=='__main__':main()
