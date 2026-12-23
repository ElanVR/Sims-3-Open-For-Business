from pathlib import Path
import sys,subprocess,shutil,json,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_pet_buy_ui_0323 import O,BASEHASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==BASEHASH
 compile_proof();gate_proof();focused_proof()
 result=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert result.returncode==0,'Game must remain closed'
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.32.2'and lock['package_sha256']==BASEHASH
 previous={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']}
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/pet_buy_ui_0_32_3/';junction(B/prefix,O,views)
 rows=[];package=O/'candidate/Elanvr_OpenForBusiness_TS3.package'
 for e in read_index(package):
  k=e[:3];raw=read_resource(package,e)
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row=copy.deepcopy(previous.get(k,{}));row.update(type=k[0],group=k[1],instance=k[2],path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:
   row=copy.deepcopy(previous[k]);assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==m['resources'];lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.32.2'
 current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(package),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=m['resources'],in_game_tested=False,localization_status='23_additive_STBL_74_messages_original_TS2_22_languages',pet_buy_ui_status='original_FEEDBAA5_four_pages_native_TS3_customization_pending_visual_test',pet_arrival_status='beside_buyer_FGL_same_lot_room_separated_pending_game_test',pet_buy_ui_evidence=prefix+'tests/release_verification.json')
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views)
 dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=m['resources'],package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);s=s[:start]+'Entrega actual: **0.32.3 candidata instalada**, [compra y llegada de mascotas](docs/PET_BUY_UI_0_32_3.md). Port del panel original FEEDBAA5 de cuatro pasos: raza, pelaje, forma y personalidad; preview3D aceptado y modificaciones nativas de TS3 fuera de CAS. La mascota llega junto al comprador en espacio libre. Conserva4825recursos y todas las traducciones anteriores, añade74mensajes en23idiomas; falta validación visual en TS3.'+s[end:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde0.32.3 la compra dirigida usa FEEDBAA5 original774x548,4pasos,2x2miniaturas y UI privada Select; Breed0.32.1 permanece identica. PetCustomization conserva Template inmutable y recompone fuera de CAS conSimBuilder/GeneticsPet; las5opciones210..214 son forma del PELO (3para gatos), no filtros de manchas. Capas/morphs/personality usan recursos/reglas nativos TS3; perfiles de pelo son adaptaciones documentadas. Espera tanto BuildRunning==0 como PreviewClosed antes de descartar candidatos; capturar Selected antes de Dispose. No aceptar modelo anterior si falla la nueva generacion. Previewhumano intacto salvo AdjustPetView protegido solo mascotas. Finish busca FGL junto al comprador con reservas y separacion, difiere sin superponer y no mueve mascotas ya instanciadas.23STBL extienden74filas, preservan antiguas y prefijo seguro0303. Solo S3SA, SelectLAYO y23STBL se reemplazan;4825recursos originales intactos. Pruebas locales no prueban render/rutas/guardado nativos; ver docs/PET_BUY_UI_0_32_3.md.\n')
 print('Indexed0.32.3;native game test pending.')
if __name__=='__main__':main()
