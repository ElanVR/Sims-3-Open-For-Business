from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_player_purchase_0313 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));assert m['status']=='PASS'and m['regression_suites']==59 and m['directed_checks']==145
 installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package']) and sha(installed['backup'])==m['baseline_sha256']
 backup=O/'metadata_before';backup.mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:
  assert not(backup/n).exists();shutil.copyfile(B/'.project'/n,backup/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/player_purchase_0_31_3/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.31.2';patches={(p['type'],p['group'],p['instance']):p for p in m['patches']};changed=0
 for row in lock['resources']:
  k=row['type'],row['group'],row['instance']
  if k in patches:
   p=patches.pop(k);row.update(path=prefix+p['file'],size=(O/p['file']).stat().st_size,sha256=p['sha256']);changed+=1
 assert changed==1 and not patches and len(lock['resources'])==4735
 lock.update(version='0.31.3',package_sha256=m['package_sha256']);(B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.31.2'
 current.update(version='0.31.3',assembly_version='0.31.3.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,player_purchase_status='directed_purchase_without_interest_auto_queue_pending_native_test',inventory_delivery_status='existing_transaction_125_cases_passed_user_paid_purchase_trace_pending',localization_status='23_STBL_byte_identical_uses_existing_Comprar_label',player_purchase_evidence=prefix+'tests/verification.json')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.31.3 candidata**, [compra dirigida](docs/COMPRA_DIRIGIDA_0_31_3.md). Comprar omite el interés para órdenes del jugador y entra a caja automáticamente; el código NPC queda idéntico. Conserva inventarios transaccionales, 4734 recursos y 23 idiomas. Pasan 59 suites y 145 comprobaciones de compra y entrega. Pendiente la prueba nativa del usuario.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md';s=p.read_text(encoding='utf8')
 if 'Desde 0.31.3'not in s:
  with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.31.3 Browse.Run distingue Actor.IsSelectable&&!Autonomous despues de la ruta: compra dirigida sin ViewObjects, interes ni dialogo; revalida antes de TakeForBasket y solicita BeginCheckout en finally tras preparar bolsa. Conserva la rama NPC/autonoma byte por byte salvo etiqueta Comprar ya traducida. La entrega del original sigue al cobro por Transaction; portatiles personales, resto inventario familiar. No inventes un fallo de transferencia sin traza pagada/objeto concreto. Solo Bootstrap/Interactions cambian,4734recursos/23STBL identicos;59suites y145casos de compra/entrega con limites nativos simulados. Ver docs/COMPRA_DIRIGIDA_0_31_3.md.\n')
 shutil.copyfile(B/'docs/COMPRA_DIRIGIDA_0_31_3.md',O/'candidate/LEEME.md');shutil.copyfile(B/'tools/install_player_purchase_0313.ps1',O/'candidate/install_0.31.3.ps1')
 print('Installed 0.31.3 indexed; native directed purchase and inventory test pending.')
if __name__=='__main__':main()
