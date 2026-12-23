from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_ticket_price_0314 import O,sha
from index_awning_0271 import junction
def main():
 m=json.loads((O/'candidate/manifest.json').read_text(encoding='utf8'));installed=json.loads((O/'candidate/installation.json').read_text(encoding='utf-8-sig'));assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])
 (O/'metadata_before').mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/n,O/'metadata_before'/n)
 plan=json.loads((B/'.project/asset_views.json').read_text(encoding='utf8'));prefix='resources/generated/overlays/ticket_price_0_30_14/';junction(B/prefix,O,plan);junction(B/'ui/pricing/ticket/generated',O/'assets',plan)
 lock=json.loads((B/'.project/current_resource_lock.json').read_text(encoding='utf8'));assert lock['version']=='0.30.13';patches={(p['type'],p['group'],p['instance']):p for p in m['patches']};changed=0
 for row in lock['resources']:
  key=(row['type'],row['group'],row['instance'])
  if key in patches:
   p=patches.pop(key);row.update(path=prefix+p['file'],size=p['size'],sha256=p['sha256']);changed+=1
 assert changed==24 and len(patches)==60
 for key,p in sorted(patches.items()):lock['resources'].append(dict(type=key[0],group=key[1],instance=key[2],size=p['size'],path=prefix+p['file'],sha256=p['sha256'],original_path=None))
 assert len(lock['resources'])==4716;lock.update(version='0.30.14',package_sha256=m['package_sha256'])
 (B/'.project/current_resource_lock.json').write_text(json.dumps(lock,ensure_ascii=False,indent=2),encoding='utf8');(B/'.project/asset_views.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf8')
 current=json.loads((B/'.project/current_release.json').read_text(encoding='utf8'));assert current['version']=='0.30.13'
 current.update(version='0.30.14',assembly_version='0.30.14.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,in_game_tested=False,ticket_status='user_confirmed_0.30.13_flow_preserved',ticket_price_ui_status='original_object_price_panel_pending_native_validation',ticket_price_evidence=prefix+'price_verification.json',localization_status='proven_0.30.3_numeric_algorithm_preserved_7_price_phrases_added_to_23_STBL')
 (B/'.project/current_release.json').write_text(json.dumps(current,ensure_ascii=False,indent=2),encoding='utf8')
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.30.14 candidata**, [Electrón-Ticket: panel original de precios](docs/ELECTRON_TICKET_PRECIOS_0_30_14.md). Integra franjas y precio personalizado, imagen de la máquina, flechas y confirmación/cancelación. Traducciones para los 23 idiomas. Flujo 0.30.13 confirmado por el usuario; el panel nuevo requiere prueba en TS3.'+s[z:];p.write_text(s,encoding='utf8')
 with (B/'AGENTS.md').open('a',encoding='utf8')as f:f.write('\n- Desde 0.30.14 Electrón-Ticket usa TicketPriceDialog y el panel de objeto ABBA3900 de 373x332, separado del panel porcentual anterior. Conserva geometría, atlas y máscaras alfa reales de las siete franjas; una prueba Button.Press sin coordenadas no detecta sus solapamientos. TicketPriceChoice es un borrador: confirmar aplica importe y AdmissionPriceMode (0 antiguo,1..7 franjas,8 personalizado), cancelar no muta nada y se revalida mundo/propiedad/solar/máquina al volver del modal. No cambies tarifas de suscripciones aceptadas. El selector numérico admite1..999999, conserva el cursor al escribir y libera miniatura/bloqueo al cerrar. Seis frases proceden de la tabla original D8 en22idiomas; griego y etiqueta corta Precio tienen traducción explícita. Mantén los métodos seguros de localización0.30.3 idénticos; solo crece su árbol numérico y se añaden7entradas por STBL. El flujo0.30.13 está confirmado por el usuario y permanece idéntico. Las114pruebas del controlador con XML/máscaras reales,50284comprobaciones numéricas y59suites no prueban dibujo, teclado o enfoque nativos. No uses el desensamblado del ejecutable TS2 almacenado como prueba del controlador C++: solo se identificó RTTI; las franjas reutilizan PriceBands existente. Solo se reemplazan S3SA/23STBL y se añaden60recursos UI; los4632restantes quedan idénticos. Ver docs/ELECTRON_TICKET_PRECIOS_0_30_14.md y tools/verify_ticket_price_0314.py.\n')
 p=B/'ui/pricing/README.md'
 with p.open('a',encoding='utf8')as f:f.write('\n## Electrón-Ticket 0.30.14\n\nEl [panel de objeto](ticket/README.md) es independiente del panel porcentual anterior y usa los recursos originales ABBA3900.\n')
 (B/'ui/pricing/ticket/README.md').write_text('# Precio de Electrón-Ticket\n\n- [Controlador](scripts/TicketPriceDialog.cs).\n- [Layout de autoría](layouts/source/Elanvr.OpenForBusiness.TicketPrice.xml).\n- `generated/` enlaza los 59 PNG privados y el XML exacto de la entrega.\n- [Fuentes, traducciones y límites de verificación](../../../docs/ELECTRON_TICKET_PRECIOS_0_30_14.md).\n\nLos textos se aplican desde el controlador con claves numéricas localizadas. Las imágenes proceden de los atlas originales de TS2; la miniatura de la máquina la proporciona TS3.\n',encoding='utf8')
 print('Indexed ticket price 0.30.14; 4716 resources, 23 locales, native UI validation pending')
if __name__=='__main__':main()
