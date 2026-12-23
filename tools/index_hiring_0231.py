from pathlib import Path
import hashlib,json,os,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_1');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.23.1');PREFIX='resources/generated/overlays/hiring_0_23_1/'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));release=json.loads((R/'manifest.json').read_text(encoding='utf8'));views=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));ui=B/'ui/employees/hiring'
 for path,target in [(B/PREFIX,O),(ui/'layouts/revisions/0.23.1/packaged',O/'ui_views/layouts')]:
  path.parent.mkdir(parents=True,exist_ok=True);target.mkdir(parents=True,exist_ok=True)
  if not path.exists():subprocess.run(['cmd','/c','mklink','/J',str(path),str(target)],capture_output=True,check=True)
  assert os.path.samefile(path,target);row=dict(path=path.relative_to(B).as_posix(),target=str(target))
  if row not in views['junctions']:views['junctions'].append(row)
 for row in manifest['resources']:
  source=O/row['file'];target=O/'ui_views/layouts'/source.name
  if not target.exists():os.link(source,target)
  assert os.path.samefile(source,target);link=dict(path=str(target),target=str(source),sha256=sha(source))
  if link not in views['files']:views['files'].append(link)
 (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
 p=ui/'assets.json';assets=json.loads(p.read_text(encoding='utf8'));assets.update(current_revision='0.23.1',active_layout='layouts/revisions/0.23.1/packaged/Elanvr.OpenForBusiness.Hire.xml',current_resources=manifest['resources'],generator='tools/build_hiring_ui_0231.py');p.write_text(json.dumps(assets,indent=2),encoding='utf8')
 (ui/'README.md').write_text('# Contratación de empleados\n\n[Correcciones, evidencia y prueba 0.23.1](../../../docs/CONTRATACION_0_23_1.md).\n\n- Controlador compartido: `ui/business_management/scripts/BusinessDialog.cs`.\n- Lógica: `modules/shared/employees/EmployeeRecruitment.cs`.\n- Layout actual: `layouts/revisions/0.23.1/packaged/`.\n- `layouts/source/` y `layouts/packaged/`: copias históricas conservadas.\n- `textures/`: arte original existente, sin cambios.\n- Generador del layout: `tools/build_hiring_ui_0231.py`.\n',encoding='utf8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'));bykey={(r['type'],r['group'],r['instance']):r for r in manifest['resources']}
 for row in lock['resources']:
  if row['type']==0x073faa07:row.update(path=PREFIX+'Script_0.23.1.bin',sha256=sha(O/'Script_0.23.1.bin'),size=(O/'Script_0.23.1.bin').stat().st_size)
  key=row['type'],row['group'],row['instance']
  if key in bykey:
   asset=bykey[key];row.update(path=PREFIX+asset['file'],sha256=asset['sha256'],size=(O/asset['file']).stat().st_size)
 assert len(lock['resources'])==3689;lock.update(version='0.23.1',package_sha256=release['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
 current=dict(version='0.23.1',package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(B/PREFIX/'manifest.json'),in_game_tested=False)
 if(R/'installation.json').exists():current['installation']=json.loads((R/'installation.json').read_text(encoding='utf-8-sig'))
 else:current['installed_version']='0.23.0'
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);p.write_text(s[:start]+'Entrega actual: **0.23.1 candidata**, [contratación, insignias iniciales y habilidades](docs/CONTRATACION_0_23_1.md). `.project/current_release.json` distingue la candidata de la versión instalada. Los toldos siguen en el estado pendiente de prueba de la 0.22.2; el snapshot 0.21.4 se conserva.'+s[end:],encoding='utf8')
 print('Hiring revision indexed; original UI assets preserved; 3689 resources')
if __name__=='__main__':main()
