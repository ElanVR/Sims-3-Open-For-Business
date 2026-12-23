from pathlib import Path
import sys,subprocess,shutil,json,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_compat_0324 import O,BASEHASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==BASEHASH
 compile_proof();gate_proof();focused_proof();r=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert r.returncode==0
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.32.3'and lock['package_sha256']==BASEHASH
 old={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']}
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/compat_0_32_4/';junction(B/prefix,O,views);rows=[]
 for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e);row=copy.deepcopy(old[k])
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row.update(path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==5094;lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.32.3';current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5094,in_game_tested=False,ui_compatibility_status='optional_Tiny_UI_Fix_integration_native_fonts_private_layouts_pending_game_test',ui_compatibility_evidence=prefix+'tests/release_verification.json',catalogue_fix_compatibility='exact_min_package_has_no_TGI_collision_reported_empty_collections_not_reproduced')
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views);dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5094,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.32.4 candidata instalada**, [compatibilidad de interfaz](docs/COMPATIBILIDAD_0_32_4.md). Fuentes nativas sin sustituir CSS global, integración opcional con Tiny UI Fix y conservación de rechazos nativos en los menús. Las 23 tablas de idiomas no cambian. El problema de colecciones del amigo sigue pendiente de reproducción; falta validación visual en sus instalaciones.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde0.32.4 no empaquetar CSS globales ni fuente convertida para estilos privados OFB. Seis LAYO usan90referencias nativas; UiFontGuard traduce solo IDs privados antiguos sin medir/cambiar estilos globales. TinyUIFixForTS3Integration.getUIScale es delegado publico estatico opcional predeterminado1; OFBUIScale escala solo coordenadas de diseno, no proyecciones/medidas/transformaciones ya reales; normalizar mascara HUD a unidades de diseno. Regenerar parche Tiny tras actualizar OFB. Guardas SaleUse/BusinessUseRules preservan primero resultado/tooltip nativo y solo bloquean Pass; no ocultar nombres por texto Common. CatalogueFix_min exacto conserva hotspot/3grupos/3Local y no colisiona TGI con OFB: retiro de iconos opcionales no demuestra fallo de colecciones; no inventar parche ni tocar colecciones sin reproduccion. S3SA+6LAYO cambian,8recursos de fuente retirados,5087intactos/23STBL identicas;59suites y gate compatibilidad local; render/interaccion real y conflicto de amigo pendientes. Ver docs/COMPATIBILIDAD_0_32_4.md.\n')
 print('Indexed 0.32.4; native game validation pending.')
if __name__=='__main__':main()
