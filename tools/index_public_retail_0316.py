from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_public_retail_0316 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));assert m['status']=='PASS'
 installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 backup=O/'metadata_before';backup.mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:
  dst=backup/n
  if not dst.exists():shutil.copyfile(B/'.project'/n,dst)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/public_retail_0_30_16/';junction(B/prefix,O,plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.30.15';patches={(p['type'],p['group'],p['instance']):p for p in m['patches']};changed=0
 for row in lock['resources']:
  key=(row['type'],row['group'],row['instance'])
  if key in patches:p=patches.pop(key);row.update(path=prefix+p['file'],size=p['size'],sha256=p['sha256']);changed+=1
 assert changed==2 and not patches and len(lock['resources'])==4716;lock.update(version='0.30.16',package_sha256=m['package_sha256'])
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.30.15'
 current.update(version='0.30.16',assembly_version='0.30.16.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,employee_yield_status='user_confirmed_0.30.15_preserved',public_retail_status='automatic_mark_and_paid_hourly_or_reload_restock_pending_native_validation',public_retail_evidence=prefix+'public_retail_verification.json',shadow_status='solar_resources_preserved_flat_shadow_disabled_on_start_model_swap_placement_pending_native_validation',flat_shadow_evidence=prefix+'shadow_verification.json',ticket_price_ui_status='legacy_band_and_native_numeric_field_pending_native_validation',ticket_price_evidence=prefix+'price_verification.json')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.30.16 candidata**, [mercancía pública, precio y sombras planas](docs/PUBLICO_PRECIOS_SOMBRAS_0_30_16.md). Marca contenidos de expositores públicos sin dueño y repone tras el pago a la hora simulada o al recargar; retira las sombras cuadradas y corrige el modo inicial y campo numérico del precio. Conserva sombras solares, 23 idiomas y la cesión de paso 0.30.15 confirmada por el usuario. Pendiente la prueba nativa de los cambios nuevos.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md';s=p.read_text(encoding='utf8')
 if 'Desde 0.30.16'not in s:
  with p.open('a',encoding='utf8')as f:f.write('\n- Desde 0.30.16 PublicRetail detecta mercancía dentro de ShopDisplay/ShopCounter/CarDisplay, incluidos expositores anidados, solo en solares comunitarios sin propietario pleno. BusinessData.PublicRetail forma parte de PublicCommunity y habilita el cajero comunitario sin perchero. Conserva Mark/escrow/cobro/Place; la plantilla pública permite preparados con sus props y pausa su deterioro fuera del mundo. PublicRestockAt se guarda al confirmar el artículo pagado para Now+60 minutos simulados. Startup, post-load nativo y ActiveLotChanged anotan recarga; el mantenimiento repone sin cobrar al hogar NPC ni premiar insignias, revalidando propiedad y bloqueando cestas/devoluciones impagadas. Conserva ranuras/señales ante fallos; no reconstruyas muebles borrados ni dupliques IDoNotDuplicateOnClone. La sombra cuadrada invalida la activación física de DropShadow0.30.10: usa false en los 25 lugares previos y ClearFlatShadow desde Bind y la colocación mediante BusinessBuildTools.Defer, también en Construir/Comprar. Esto supersede SOLO esa activación: conserva todos los MODL/MLOD solares, rangos y buffers0.30.11 idénticos. El IL contiene 26 desactivaciones físicas y ninguna activación. Precio: solo modo8 explícito abre personalizado; modo0 antiguo se clasifica sin alterar el importe. TextEdit usa fuente nativa062eae00, altura25 y BorderWidth/ClipBorders explícitos; conserva borrador, cursor y validación. Sin textos nuevos y23STBL idénticos. 37casos de público,119del precio,50284numéricos,52comunitarios,39startup y59suites son pruebas locales con límites nativos simulados; falta render/rutas/serialización TS3. Solo S3SA y LAYO de precio cambian; 4714recursos restantes idénticos. Cesión de paso0.30.15 confirmada por el usuario. Ver docs/PUBLICO_PRECIOS_SOMBRAS_0_30_16.md y los verificadores0316.\n')
 print('Indexed public retail 0.30.16; 4716 resources; 23 locales and 0.30.15 yielding preserved')
if __name__=='__main__':main()
