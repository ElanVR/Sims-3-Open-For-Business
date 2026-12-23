from pathlib import Path
import sys,subprocess,shutil,json,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_pet_fixes_0321 import O,BASEHASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==BASEHASH
 compile_proof();gate_proof();focused_proof()
 result=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert result.returncode==0,'Game must remain closed'
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.32.0'and lock['package_sha256']==BASEHASH
 previous={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']}
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/pet_fixes_0_32_1/';junction(B/prefix,O,views)
 rows=[];package=O/'candidate/Elanvr_OpenForBusiness_TS3.package'
 for e in read_index(package):
  k=e[:3];raw=read_resource(package,e)
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row=copy.deepcopy(previous.get(k,{}));row.update(type=k[0],group=k[1],instance=k[2],path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:
   row=copy.deepcopy(previous[k]);assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==4850;lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.32.0'
 current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(package),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=4850,in_game_tested=False,localization_status='23_STBL_byte_identical_to_0_32_0',pet_sale_policy='owned_explicit_mark_empty_until_marked_public_auto_migration',pet_breed_ui='TS2_FEEDA015_original_art_3x3_native_thumbnails_pending_game_test',catalog_identity_status='native_grid_events_no_idle_tree_polling_pending_game_test',pet_fixes_evidence=prefix+'tests/release_verification.json')
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views)
 dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=4850,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);s=s[:start]+'Entrega actual: **0.32.1 candidata instalada**, [correcciones de mascotas y catálogo](docs/PET_FIXES_0_32_1.md). Corrige interacciones duplicadas, portea Elegir una raza con miniaturas originales y exige marcar las vitrinas propias antes de poblarlas. El catálogo actualiza sus distintivos por eventos, sin recorrer continuamente todo el árbol de UI. Conserva 4811 recursos y las 23 STBL de la 0.32.0; falta comprobar render y rendimiento nativos.'+s[end:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.32.1 RemoveAll de PetShopInteraction conserva la eliminacion nativa de una sola coincidencia por llamada y retira todas las copias antes de agregar cada accion una vez. SaleStateVersion migra las vitrinas privadas0.32.0 implicitamente pobladas: quedan vacias/no-a-la-venta; Mark explicito prepara la mascota y persiste, Unmark la retira. PublicCommunity prepara automaticamente. PetBreedDialog portea FEEDA015 con arte y posiciones TS2, nueve miniaturas nativas CAP sin crear Sims al navegar, tres especies y slider; confirma antes de crear. LAYO guarda hijos frente-a-fondo; controladores establecen capas, imagenes ignoran raton y se liberan al cambiar pagina/cerrar. BusinessCatalogIdentity usa eventos ItemRowsChanged/VisibleSizeChanged/scroll por grid y no recorre el arbol UI en cada tick; conserva filtros, TGIs, union nativa y65 metodos. Sin filtro seleccionado no crea StackTrace. Todos los textos ya existen en23STBL identicas;4811recursos0.32.0 intactos. 59suites y4focos con limites nativos simulados; render y rendimiento TS3 pendientes. Ver docs/PET_FIXES_0_32_1.md.\n')
 print('Indexed0.32.1;4850resources;native game test pending.')
if __name__=='__main__':main()
