from pathlib import Path
import sys,subprocess,shutil,json,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_customer_departure_0335 import O,BASEHASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==BASEHASH
 compile_proof();gate_proof();focused_proof();r=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert r.returncode==0
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.33.4'and lock['package_sha256']==BASEHASH
 old={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']}
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/customer_departure_0_33_5/';junction(B/prefix,O,views);rows=[]
 for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e);row=copy.deepcopy(old[k])
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row.update(path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==5122;lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.33.4';current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5122,sources=209,in_game_tested=False,customer_departure_status='checkout_before_routine_npc_departure_pending_game_validation',customer_departure_evidence=prefix+'tests/release_verification.json')
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views);dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5094,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.33.5 candidata instalada**, [salidas de clientes](docs/SALIDA_CLIENTES_0_33_5.md). Los NPC con compras pendientes pasan por caja antes de retomar su salida. Conserva paciencia y abandono originales. Solo S3SA cambia;5121 recursos/23 idiomas intactos,209 fuentes. Prueba en TS3 pendiente.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde0.33.5 CustomerDeparture observa la cola nativa desde BusinessUseRules: GoHome/GoToLot/VisitCommunityLot pueden ser Autonomous=false y UserDirected sin orden del jugador. Solo NPC retenido, mismo solar/recibo y cesta sin pagar; conservar destino/definición y priorizar trabajo. Diferir BeginCheckout fuera del callback, no reiniciar paciencia ni reservar/cobrar dos veces. Tras liquidar y liberar el rol crear una instancia nativa nueva; no reutilizar la cancelada. Respetar emergencias/no cancelables/unidad activa y abandono original. VisitData.Departure persiste intención; Queued/Busy transitorios. No alterar ventas, extras, bolsas o inventarios. Ver docs/SALIDA_CLIENTES_0_33_5.md; fronteras simuladas y gate59 no prueban rutas/serialización TS3.\n')
 print('Indexed 0.33.5; native game validation pending.')
if __name__=='__main__':main()
