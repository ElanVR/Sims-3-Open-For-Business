"""Create the versioned S3SA-only release tooling; does not install anything."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 old='e4291e6dc4b37b6bed80a7606e08c9752b51b9a64b9c0fdcb75d5c66b9ba1e76';new='e0076a3071ef7fabe8e4d4f9e4dca42fec2514e95d1eb0049d19fcf3e7ceaa1b'
 p=B/'tools/package_pet_fixes_0321.py';s=p.read_text(encoding='utf8')
 s=s.replace('pet_fixes_0_32_1','pet_resume_0_32_2').replace('0.32.1','0.32.2').replace(old,new)
 a=s.index('CHANGED=');z=s.index('\ndef sha',a)
 s=s[:a]+'''CHANGED={'Bootstrap.cs','CustomerBehaviour.cs','CustomerWindowShopping.cs','RetailConsideration.cs','BusinessSocial.cs','PetShop.cs','PetShopInteraction.cs','OFBDebug.cs'}
FOCUSED=[('tools/verify_pet_policy_0322.py','tests/checkout/verification.json'),('tools/verify_pet_flow_0322.py','tests/flow/verification.json'),('tools/verify_pet_dispatch_0322.py','tests/dispatch/verification.json')]
'''+s[z:]
 a=s.index('def inputs():');z=s.index('\ndef focused():',a)
 s=s[:a]+'''def inputs():
 c=compile_proof();paths={B/'build/compile_manifest.json',B/'build/Elanvr_OpenForBusiness.dll',O/'GlobalFunctions.cs',B/'tests/PetCheckoutTests0321.cs',B/'tests/RetailConsiderationBoundary0301.cs',B/'tests/RetailConsiderationTests0301.cs',B/'docs/PET_PURCHASES_0_32_2.md'}|{B/p for p in c['sources']}
 paths.update((B/'tools').glob('*0322*'));paths.update((B/'tests').glob('*0322*'))
 return {str(p.resolve()):sha(p)for p in sorted(paths,key=str)if p.is_file()}
'''+s[z:]
 s=s.replace('four frozen focused repair suites','three frozen focused repair suites')
 a=s.index(' patches={};ui=');z=s.index('\n output=',a)
 s=s[:a]+''' patches={}
 scriptkey,=[k for k in original if k[0]==0x073faa07];script=O/'Script_0.32.2.bin';script.write_bytes(script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes()));patches[scriptkey]=script
 added=set();replaced=set(patches);assert len(replaced)==1
'''+s[z:]
 s=s.replace('len(original)==4813','len(original)==4850').replace('PET_FIXES_0_32_1.md','PET_PURCHASES_0_32_2.md')
 s=s.replace('changed_existing_resources=2,added_resources=37,unchanged_resources=4811','changed_existing_resources=1,added_resources=0,unchanged_resources=4849').replace('focused_suites=4','focused_suites=3').replace('4811 original resources','4849 original resources')
 (B/'tools/package_pet_resume_0322.py').write_text(s,encoding='utf8')
 s=(B/'tools/install_pet_fixes_0321.ps1').read_text(encoding='utf8').replace('pet_fixes_0_32_1','pet_resume_0_32_2').replace('0.32.1','0.32.2').replace('0.32.0','0.32.1').replace('.0321.pending','.0322.pending').replace(old,new).replace('focused_suites -ne 4','focused_suites -ne 3')
 (B/'tools/install_pet_resume_0322.ps1').write_text(s,encoding='utf8')
 s=(B/'tools/index_pet_fixes_0321.py').read_text(encoding='utf8').replace('package_pet_fixes_0321','package_pet_resume_0322').replace('pet_fixes_0_32_1','pet_resume_0_32_2').replace("=='0.32.0'","=='0.32.1'")
 a=s.index(' current.update(');z=s.index('\n dump(B/',a)
 s=s[:a]+''' current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(package),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=4850,in_game_tested=False,localization_status='23_STBL_byte_identical_to_0_32_1',pet_purchase_status='token_group0_typed_resume_scoped_display_autonomy_pending_game_test',pet_purchase_evidence=prefix+'tests/release_verification.json')'''+s[z:]
 a=s.index(" p=B/'README.md'")
 s=s[:a]+''' p=B/'README.md';s=p.read_text(encoding='utf8');start=s.index('Entrega actual:');end=s.index('\\n',start);s=s[:start]+'Entrega actual: **0.32.2 candidata instalada**, [compras de mascotas](docs/PET_PURCHASES_0_32_2.md). Corrige el grupo de recursos de la ficha de compra, la continuación tras pedir ayuda y la autonomía de animales técnicos. Conserva los otros 4849 recursos y las 23 STBL de 0.32.1; falta comprobar el recorrido en TS3.'+s[end:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\\n- Desde 0.32.2 el token de mascota usa ProductVersion.BaseGame porque su OBJD esta en grupo0; vitrinas/animales conservan EP5. RetailConsideration.CreateBrowse centraliza mascota/ropa/retail en seleccion, ayuda y escaparate; conserva interes y bonus solo al llegar. Incluye PetShopBrowse al ceder a la conversacion. PetDisplayWait toma y libera su propio contador nativo de autonomia con propiedad persistente; retira solo acciones autonomas ajenas del animal tecnico retenido, sin callbacks ni cambios a mascotas adoptadas. PET_BROWSE_RESULT/PET_DISPLAY/PET_TOKEN_FACTORY_FAILED distinguen compra, rechazo y fallo. Solo S3SA cambia;4849recursos/23STBL identicos. Pruebas gestionadas no prueban render/rutas/serializacion TS3; ver docs/PET_PURCHASES_0_32_2.md.\\n')
 print('Indexed0.32.2;4850resources;native game test pending.')
if __name__=='__main__':main()
'''
 (B/'tools/index_pet_resume_0322.py').write_text(s,encoding='utf8')
 print('0322 packager, installer and indexer prepared.')
if __name__=='__main__':main()
