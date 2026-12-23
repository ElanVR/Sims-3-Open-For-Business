from pathlib import Path
import sys,subprocess,shutil,json,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_pet_resume_0322 import O,BASEHASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==BASEHASH
 compile_proof();gate_proof();focused_proof()
 result=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert result.returncode==0,'Game must remain closed'
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.32.1'and lock['package_sha256']==BASEHASH
 previous={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']}
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/pet_resume_0_32_2/';junction(B/prefix,O,views)
 rows=[];package=O/'candidate/Elanvr_OpenForBusiness_TS3.package'
 for e in read_index(package):
  k=e[:3];raw=read_resource(package,e)
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row=copy.deepcopy(previous.get(k,{}));row.update(type=k[0],group=k[1],instance=k[2],path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:
   row=copy.deepcopy(previous[k]);assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==4850;lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.32.1'
 current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(package),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=4850,in_game_tested=False,localization_status='23_STBL_byte_identical_to_0_32_1',pet_purchase_status='token_group0_typed_resume_scoped_display_autonomy_pending_game_test',pet_purchase_evidence=prefix+'tests/release_verification.json')
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views)
 dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=4850,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\n',start);s=s[:start]+'Entrega actual: **0.32.2 candidata instalada**, [compras de mascotas](docs/PET_PURCHASES_0_32_2.md). Corrige el grupo de recursos de la ficha de compra, la continuación tras pedir ayuda y la autonomía de animales técnicos. Conserva los otros 4849 recursos y las 23 STBL de 0.32.1; falta comprobar el recorrido en TS3.'+s[end:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.32.2 el token de mascota usa ProductVersion.BaseGame porque su OBJD esta en grupo0; vitrinas/animales conservan EP5. RetailConsideration.CreateBrowse centraliza mascota/ropa/retail en seleccion, ayuda y escaparate; conserva interes y bonus solo al llegar. Incluye PetShopBrowse al ceder a la conversacion. PetDisplayWait toma y libera su propio contador nativo de autonomia con propiedad persistente; retira solo acciones autonomas ajenas del animal tecnico retenido, sin callbacks ni cambios a mascotas adoptadas. PET_BROWSE_RESULT/PET_DISPLAY/PET_TOKEN_FACTORY_FAILED distinguen compra, rechazo y fallo. Solo S3SA cambia;4849recursos/23STBL identicos. Pruebas gestionadas no prueban render/rutas/serializacion TS3; ver docs/PET_PURCHASES_0_32_2.md.\n')
 print('Indexed0.32.2;4850resources;native game test pending.')
if __name__=='__main__':main()
