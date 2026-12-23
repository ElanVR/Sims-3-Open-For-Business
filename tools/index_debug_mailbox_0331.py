from pathlib import Path
import sys,subprocess,shutil,json,copy
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_debug_mailbox_0331 import O,BASEHASH,VERSION,sha,load,dump,compile_proof,gate_proof,focused_proof
from dbpf import read_index,read_resource
from index_pet_shops_0320 import junction
def main():
 m=load(O/'candidate/manifest.json');installed=load(O/'candidate/installation.json');assert m['status']=='PASS'and installed['installed_sha256']==m['package_sha256']==sha(installed['installed_package'])and sha(installed['backup'])==BASEHASH
 compile_proof();gate_proof();focused_proof();r=subprocess.run(['powershell','-NoProfile','-NonInteractive','-Command','if (@(Get-Process TS3,TS3W -ErrorAction SilentlyContinue).Count) { exit 1 }'],capture_output=True);assert r.returncode==0
 backup=O/'metadata_before';assert not backup.exists();backup.mkdir()
 for name in ['current_release.json','current_resource_lock.json','asset_views.json']:shutil.copyfile(B/'.project'/name,backup/name)
 lock=load(B/'.project/current_resource_lock.json');assert lock['version']=='0.33.0'and lock['package_sha256']==BASEHASH
 old={tuple(r[k]for k in ['type','group','instance']):r for r in lock['resources']};patches={tuple(r[k]for k in ['type','group','instance']):r for r in m['patches']}
 views=load(B/'.project/asset_views.json');prefix='resources/generated/overlays/debug_mailbox_0_33_1/';junction(B/prefix,O,views);rows=[]
 for e in read_index(O/'candidate/Elanvr_OpenForBusiness_TS3.package'):
  k=e[:3];raw=read_resource(O/'candidate/Elanvr_OpenForBusiness_TS3.package',e);row=copy.deepcopy(old[k])
  if k in patches:
   p=patches[k];assert raw==(O/p['file']).read_bytes()and sha(O/p['file'])==p['sha256'];row.update(path=prefix+p['file'],sha256=p['sha256'],size=len(raw))
  else:assert row['sha256']==sha(B/row['path'])and row['size']==len(raw)
  rows.append(row)
 assert len(rows)==5094;lock.update(version=VERSION,package_sha256=m['package_sha256'],resources=rows)
 current=load(B/'.project/current_release.json');assert current['version']=='0.33.0';current.update(version=VERSION,assembly_version=VERSION+'.0',candidate=True,package=str(O/'candidate/Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(O/'candidate/manifest.json'),installation=installed,resources=5094,sources=206,in_game_tested=False,mailbox_debug_status='local_business_owner_points_numeric_modal_pending_native_validation',mailbox_debug_evidence=prefix+'tests/release_verification.json',localization_status='23_additive_STBL_4_debug_messages_numeric_lookup_preserved',localization_languages=23)
 dump(B/'.project/current_release.json',current);dump(B/'.project/current_resource_lock.json',lock);dump(B/'.project/asset_views.json',views);dump(O/'indexed.json',dict(status='PASS',version=VERSION,resources=5094,package_sha256=m['package_sha256'],native_game_tested=False,saves_changed=False))
 p=B/'README.md';s=p.read_text(encoding='utf8');a=s.index('Entrega actual:');z=s.index('\n',a);s=s[:a]+'Entrega actual: **0.33.1 candidata instalada**, [OFBDEBUG del buzón](docs/DEBUG_BUZON_0_33_1.md). Diálogo numérico para añadir puntos de extras al propietario del negocio del solar del buzón, visible solo con debug y contexto válidos. Cuatro mensajes nuevos en23idiomas; se conservan las mecánicas y demás recursos de0.33.0. Falta prueba de juego.'+s[z:];p.write_text(s,encoding='utf8')
 p=B/'AGENTS.md'
 with p.open('a',encoding='utf8')as f:f.write('\n- Desde0.33.1 DebugMailboxInteractions vive bajo OFBDEBUG y solo con OFBDebug.Enabled/Bootstrap.Ready, negocio del Mailbox.LotCurrent y OwnerSimId no cero. Suma PerkPoints al propietario registrado, nunca al actor/camara ni al ID0 compartido. Dialogo numerico nativo, positivo y sin desbordamiento; revalidar generacion, debug, negocio, buzón y propietario tras el modal. Bind idempotente al cargar y Bootstrap.Bind; preservar interacciones ajenas y retirada generica. SoloBootstrap/localizacion/nueva fuente cambian;206fuentes,23STBL añaden4cadenas,5070recursos intactos. Ver docs/DEBUG_BUZON_0_33_1.md; las pruebas no ejecutan UI/persistencia TS3.\n')
 print('Indexed 0.33.1; native game validation pending.')
if __name__=='__main__':main()
