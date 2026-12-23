from pathlib import Path
import sys,subprocess,shutil,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_perk_interactions_0334 import O,BASEHASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==BASEHASH
 compile_proof();gate_proof();focused_proof();r=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert r.returncode==0
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.33.3'and lock['package_sha256']==BASEHASH
 old={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']};views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/perk_interactions_0_33_4/';junction(B/prefix,O,views);rows=[]
 for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e);row=copy.deepcopy(old[k])if k in old else dict(type=k[0],group=k[1],instance=k[2],original_path=None)
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row.update(path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==5122;lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.33.3';current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5122,sources=208,in_game_tested=False,perk_interactions_status='original_scene_and_lesson_candidate_pending_native_validation',perk_interactions_evidence=prefix+'tests/release_verification.json',sales_retest_status='user_confirmed_0.33.3_preserved_by_replay')
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views);dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5122,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.33.4 candidata instalada**, [interacciones de extras](docs/INTERACCIONES_EXTRAS_0_33_4.md). Añade Transmitir con progreso persistente, escena y megáfono originales y corrige aceptación/árboles/evaluaciones. Conserva ventas 0.33.3. 5122 recursos/208 fuentes/23 idiomas; prueba visual TS3 pendiente.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.33.4 Transmitir guarda PerkStudies por profesor/rama/nivel: 100 intercambios completados, cuatro ramas, sin Cash ni gasto de puntos. Relación >25 aprobada; no contar fallos/cancelaciones/cambio de mundo. Social acceptance se captura antes de Chat; Red/Red de poder >25 y ánimo >-20, Animar >25, Discurso >0 y ánimo >-20. Evaluaciones usan clips originales sin receptor social; Deseo comparte token con NeedHelp. Rally 23BE nodo23 es finito: tres clips aleatorios, luego beneficio único en habitación/alcance5; preservar costes y riesgo, seis necesidades aprobadas. Aliases Loop4..6 permiten repetir clips sin redundancia SACS; HoldAllPoses9 y eventos100/101/102 del megáfono. Dispose no cede ejecución ni roba manos/medidores ajenos. Resaltado de Buscar objetivo nativo aprobado. Conservar Test de ventas 0.33.3 y localizador numérico seguro. Ver docs/INTERACCIONES_EXTRAS_0_33_4.md; gate59 y fronteras simuladas no prueban render ni guardado binario TS3.\n')
 print('Indexed 0.33.4; native scene verification pending.')
if __name__=='__main__':main()
