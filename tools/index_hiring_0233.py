from pathlib import Path
import hashlib,json,os,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_3');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.23.3');PREFIX='resources/generated/overlays/hiring_0_23_3/'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 release=json.loads((R/'manifest.json').read_text(encoding='utf8'));views=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));path=B/PREFIX;path.parent.mkdir(parents=True,exist_ok=True)
 if not path.exists():subprocess.run(['cmd','/c','mklink','/J',str(path),str(O)],capture_output=True,check=True)
 assert os.path.samefile(path,O);row=dict(path=path.relative_to(B).as_posix(),target=str(O))
 if row not in views['junctions']:views['junctions'].append(row)
 (B/'.project/asset_views.json').write_text(json.dumps(views,indent=2),encoding='utf8')
 lock=json.loads((O/'baseline/current_resource_lock.json').read_text(encoding='utf8'))
 for row in lock['resources']:
  if row['type']==0x073faa07:row.update(path=PREFIX+'Script_0.23.3.bin',sha256=sha(O/'Script_0.23.3.bin'),size=(O/'Script_0.23.3.bin').stat().st_size)
 assert len(lock['resources'])==3689;lock.update(version='0.23.3',package_sha256=release['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,indent=2),encoding='utf8')
 current=dict(version='0.23.3',package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=release['package_sha256'],asset_manifest=str(B/PREFIX/'manifest.json'),in_game_tested=False)
 if(R/'installation.json').exists():current['installation']=json.loads((R/'installation.json').read_text(encoding='utf-8-sig'))
 else:current['installed_version']='0.23.2'
 (B/'.project/current_release.json').write_text(json.dumps(current,indent=2),encoding='utf8')
 p=B/'ui/employees/hiring/assets.json';assets=json.loads(p.read_text(encoding='utf8'));assets['logic_revision']='0.23.3';assets['logic_documentation']='docs/CONTRATACION_0_23_3.md';p.write_text(json.dumps(assets,indent=2),encoding='utf8')
 p=B/'ui/employees/hiring/README.md';s=p.read_text(encoding='utf8');s=s.replace('Vivienda real y sorteo por apertura 0.23.2','Candidatos residentes y renuncia nativa 0.23.3').replace('CONTRATACION_0_23_2.md','CONTRATACION_0_23_3.md');p.write_text(s,encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);p.write_text(s[:start]+'Entrega actual: **0.23.3 candidata**, [contratación de residentes visibles y renuncia nativa](docs/CONTRATACION_0_23_3.md). `.project/current_release.json` distingue la candidata de la versión instalada. Los toldos siguen pendientes de prueba de la 0.22.2; el snapshot 0.21.4 se conserva.'+s[end:],encoding='utf8')
 print('0.23.3 indexed; prior hiring layout and all assets preserved')
if __name__=='__main__':main()
