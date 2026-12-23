from pathlib import Path
import sys,subprocess,shutil,json,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_perks_0330 import O,BASEHASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==BASEHASH
 compile_proof();gate_proof();focused_proof();r=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert r.returncode==0
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.32.4'and lock['package_sha256']==BASEHASH
 old={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']}
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/perks_0_33_0/';junction(B/prefix,O,views);rows=[]
 for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e);row=copy.deepcopy(old[k])
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row.update(path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==5094;lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.32.4';current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5094,sources=205,in_game_tested=False,perks_status='personal_effects_persistent_influence_original_tuning_pending_native_validation',perks_evidence=prefix+'tests/release_verification.json',localization_status='23_additive_STBL_original_TS2_perks_numeric_lookup_preserved',localization_languages=23)
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views);dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5094,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.33.0 candidata instalada**, [extras e influencia](docs/EXTRAS_E_INFLUENCIA_0_33_0.md). Efectos personales, influencia persistente y traducciones originales de TS2 en 23 idiomas. Conserva los demás recursos de 0.32.4; falta validación de juego de los flujos nuevos.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde0.33.0 los extras personales se coordinan en BusinessPerkRuntime/BusinessInfluence. No restaurar reputacion por visitas, caps/enfriamiento de Red ni satisfaccion laboral como sustituto de influencia. Separar InfluencePoints de felicidad; kPromisedDreamCompleted una vez por nodo. Discurso eleva rango180min sin XP permanente y aprendizaje usa BaseBadge. Animar usa moodlet+50/180min con plazo persistente. Conservar solo seis costes equivalentes autorizados; la Comodidad de TS2 no existe. Influencia usa tareas nativas y callbacks tipados persistentes; un rechazo de cola inicial reembolsa, un fallo posterior termina sin repetir. ModRemoval espera tambien acciones nativas que conserven callbacks propios. No variar localizacion numerica0.30.3 ni recursos previos: S3SA+23STBL,5070recursos intactos,205fuentes. Pruebas locales no prueban escenas, rutas ni persistencia binaria reales. Ver docs/EXTRAS_E_INFLUENCIA_0_33_0.md.\n')
 print('Indexed 0.33.0; native game validation pending.')
if __name__=='__main__':main()
