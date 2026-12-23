"""Index the combined release after verified installation over 0.33.4."""
from pathlib import Path
import sys,subprocess,shutil,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_retail_service_0336 import O,INSTALLED_HASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction

def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==m['installed_baseline_sha256']==INSTALLED_HASH
 compile_proof();gate_proof();focused_proof();r=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert r.returncode==0
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.33.4'and lock['package_sha256']==INSTALLED_HASH
 old={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']};assert len(patches)==29 and set(patches)<=set(old)
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/retail_service_fixes_0_33_6/';junction(B/prefix,O,views);rows=[]
 for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e);row=copy.deepcopy(old[k])
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row.update(path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==len(old)==5122;lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.33.4';current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5122,sources=209,in_game_tested=False,customer_departure_status='checkout_before_routine_npc_departure_pending_game_validation',customer_departure_evidence=prefix+'tests/departure/session_audit.json',register_turn_status='two_original_modes_native_same_instance_requeue_pending_game_validation',bag_pickup_status='native_use_list_self_conflict_removed_pending_game_validation',rally_pose_status='original_mouth_prop_contacts_and_physical_feet_pending_visual_validation',retail_service_evidence=prefix+'tests/release_verification.json',localization_status='23_STBL_original_register_captions_numeric_lookup_preserved')
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views);dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5122,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.33.6 candidata instalada**, [caja, bolsas y postura de Rally](docs/RETAIL_Y_ESCENA_0_33_6.md). Incluye la salida hacia caja de la candidata 0.33.5 no instalada. Conserva la misma instancia del turno de caja hasta cancelar, separa las dos modalidades originales y corrige el conflicto de uso al recoger bolsas. Solo S3SA,23 STBL y5 CLIP cambian;5093 recursos intactos,209 fuentes. Prueba en TS3 pendiente.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde0.33.6 se integra CustomerDeparture0.33.5: diferir checkout del NPC retenido con cesta sin pagar, mismo recibo/solar/mundo; conservar destino nativo (incluido Autonomous=false), preferir trabajo y reanudar con instancia nueva tras liquidar/liberar rol. No reiniciar paciencia ni impedir emergencias, acciones no cancelables o familia activa. La caja distingue Ser personal de caja/Cobrar a estos clientes; este ultimo termina con cola vacia. Receiver adopta prioridad exacta del turno y DutyLoop cede solo con su CheckoutCycle receptor efectivamente en cola; ShouldReenque/Resume nativos conservan la MISMA instancia. Cancelled nunca se reanuda; no MustRun. Bind retira todas las definiciones compartidas antes de agregar ambas modalidades. CleanShoppingBag usa StandardEntry(false): PickUp nativo rechaza InUse antes de registrar uso. Rally corrige solo5 CLIP: boca/prop son contactos propios, resolver en escena fuente con megafono en grip derecho y conservar pies/rodillas fisicos cuando root_trans.ContactIk=0. No cambiar convertidor global ni modelos/grafos/eventos/clocks.23STBL con titulos originales de caja; prefijo localizador0.30.3 identico. Ver docs/RETAIL_Y_ESCENA_0_33_6.md y docs/SALIDA_CLIENTES_0_33_5.md; gate59 y6 informes especificos no prueban render, rutas ni serializacion binaria TS3.\n')
 print('Indexed 0.33.6; native game validation pending.')

if __name__=='__main__':main()
