"""Prepare the versioned integrated buyer UI and arrival release tooling."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'modules/core/lifecycle/Bootstrap.cs';s=p.read_text(encoding='utf8');assert s.count('0.32.2')==2;p.write_text(s.replace('0.32.2','0.32.3'),encoding='utf8')
 old='e0076a3071ef7fabe8e4d4f9e4dca42fec2514e95d1eb0049d19fcf3e7ceaa1b';new='6e7bf93416e15e32102c0b960cdf50e947fb1419376e35837cdd503b52f1f73d'
 s=(B/'tools/package_pet_resume_0322.py').read_text(encoding='utf8').replace('pet_resume_0_32_2','pet_buy_ui_0_32_3').replace('0.32.2','0.32.3').replace(old,new)
 a=s.index('CHANGED=');z=s.index('\ndef sha',a)
 s=s[:a]+'''CHANGED={'Bootstrap.cs','PetSelectionDialog.cs','ClothingSimPreview.cs','PetOwnership.cs','PetShop.cs','OFBLocalization.cs'}
FOCUSED=[('tools/verify_pet_arrival_0323.py','tests/spawn/verification.json'),('tools/verify_pet_customization_0323.py','tests/customization/verification.json'),('tools/verify_pet_buyer_ui_0323.py','tests/buyer_ui/verification.json'),('tools/verify_pet_buy_localization_0323.py','tests/localization/verification.json'),('tools/verify_pet_fur_resource_contract_0323.py','research/marking_names/fur_resource_contract.json')]
'''+s[z:]
 a=s.index('def inputs():');z=s.index('\ndef focused():',a)
 s=s[:a]+'''def inputs():
 c=compile_proof();paths={B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll',B/'docs/PET_BUY_UI_0_32_3.md',O/'ui/manifest.json',O/'ui/contract.json',O/'localization_manifest.json',O/'key_manifest.json'}|{B/p for p in c['sources']}
 paths.update((B/'tools').glob('*0323*'));paths.update((B/'tests').glob('*0323*'));paths.update((B/'resources/localization').rglob('*.json'))
 for manifest,folder in [(O/'ui/manifest.json',O/'ui'),(O/'localization_manifest.json',O)]:paths.update(folder/r['file']for r in load(manifest)['resources'])
 return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}
'''+s[z:]
 s=s.replace('three frozen focused repair suites','five frozen focused repair suites')
 a=s.index(' patches={}');z=s.index('\n output=',a)
 s=s[:a]+''' patches={}
 for manifest,folder in [(O/'ui/manifest.json',O/'ui'),(O/'localization_manifest.json',O)]:
  for r in load(manifest)['resources']:
   k=tuple(r[n]for n in ['type','group','instance']);p=folder/r['file'];assert k not in patches and sha(p)==r['sha256'];patches[k]=p
 scriptkey,=[k for k in original if k[0]==0x073faa07];script=O/'Script_0.32.3.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[scriptkey]=script
 added=set(patches)-set(original);replaced=set(patches)&set(original);assert len(replaced)==25 and len(added)==len(load(O/'ui/manifest.json')['resources'])-1
 assert sum(k[0]==0x220557da for k in replaced)==23 and all(k[0]==0x2f7d0004 for k in added)
'''+s[z:]
 s=s.replace('len(actual)==4850','len(actual)==4850+len(added)').replace('resources=4850,changed_existing_resources=1,added_resources=0,unchanged_resources=4849,locale_tables_preserved=23','resources=4850+len(added),changed_existing_resources=25,added_resources=len(added),unchanged_resources=4825,locale_tables_preserved=23,locale_tables_extended=23').replace('focused_suites=3','focused_suites=5').replace('PET_PURCHASES_0_32_2.md','PET_BUY_UI_0_32_3.md').replace("print('PASS:0.32.3 candidate,4850 resources;4849 original resources and23STBL byte-identical.')","print('PASS:0.32.3 integrated candidate;',4850+len(added),'resources;4825 original resources unchanged;23 additive locale tables.')")
 (B/'tools/package_pet_buy_ui_0323.py').write_text(s,encoding='utf8')
 s=(B/'tools/install_pet_resume_0322.ps1').read_text(encoding='utf8').replace('pet_resume_0_32_2','pet_buy_ui_0_32_3').replace('0.32.2','0.32.3').replace('0.32.1','0.32.2').replace('.0322.pending','.0323.pending').replace(old,new).replace('focused_suites -ne 3','focused_suites -ne 5').replace('resources -ne 4850','resources -lt 4850')
 (B/'tools/install_pet_buy_ui_0323.ps1').write_text(s,encoding='utf8')
 s=(B/'tools/index_pet_resume_0322.py').read_text(encoding='utf8').replace('package_pet_resume_0322','package_pet_buy_ui_0323').replace('pet_resume_0_32_2','pet_buy_ui_0_32_3').replace("=='0.32.1'","=='0.32.2'").replace('assert len(rows)==4850','assert len(rows)==m[\'resources\']').replace('resources=4850','resources=m[\'resources\']')
 a=s.index(' current.update(');z=s.index('\n dump(B/',a)
 s=s[:a]+''' current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(package),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=m['resources'],in_game_tested=False,localization_status='23_additive_STBL_74_messages_original_TS2_22_languages',pet_buy_ui_status='original_FEEDBAA5_four_pages_native_TS3_customization_pending_visual_test',pet_arrival_status='beside_buyer_FGL_same_lot_room_separated_pending_game_test',pet_buy_ui_evidence=prefix+'tests/release_verification.json')'''+s[z:]
 a=s.index(" p=B/'README.md'")
 s=s[:a]+''' p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\\n',start);s=s[:start]+'Entrega actual: **0.32.3 candidata instalada**, [compra y llegada de mascotas](docs/PET_BUY_UI_0_32_3.md). Port del panel original FEEDBAA5 de cuatro pasos: raza, pelaje, forma y personalidad; preview3D aceptado y modificaciones nativas de TS3 fuera de CAS. La mascota llega junto al comprador en espacio libre. Conserva4825recursos y todas las traducciones anteriores, añade74mensajes en23idiomas; falta validación visual en TS3.'+s[end:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\\n- Desde0.32.3 la compra dirigida usa FEEDBAA5 original774x548,4pasos,2x2miniaturas y UI privada Select; Breed0.32.1 permanece identica. PetCustomization conserva Template inmutable y recompone fuera de CAS conSimBuilder/GeneticsPet; las5opciones210..214 son forma del PELO (3para gatos), no filtros de manchas. Capas/morphs/personality usan recursos/reglas nativos TS3; perfiles de pelo son adaptaciones documentadas. Espera tanto BuildRunning==0 como PreviewClosed antes de descartar candidatos; capturar Selected antes de Dispose. No aceptar modelo anterior si falla la nueva generacion. Previewhumano intacto salvo AdjustPetView protegido solo mascotas. Finish busca FGL junto al comprador con reservas y separacion, difiere sin superponer y no mueve mascotas ya instanciadas.23STBL extienden74filas, preservan antiguas y prefijo seguro0303. Solo S3SA, SelectLAYO y23STBL se reemplazan;4825recursos originales intactos. Pruebas locales no prueban render/rutas/guardado nativos; ver docs/PET_BUY_UI_0_32_3.md.\\n')
 print('Indexed0.32.3;native game test pending.')
if __name__=='__main__':main()
'''
 (B/'tools/index_pet_buy_ui_0323.py').write_text(s,encoding='utf8')
 print('0323 integrated version,packager,installer andindexer prepared.')
if __name__=='__main__':main()
