"""Record the full installed candidate and exact source checkpoint."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/animation_priority_0_35_32');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.32');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.32',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.32.0',resources=7046,sources=282,installation=i,in_game_tested=False,servo_water_status='Inherited NormalPlus body priority matching salon/TattooChair; native visual test pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'trace_audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.32 candidata instalada**, [prioridad de los ciclos](docs/SERVO_REPARACION_0_35_32.md). Aplica el contrato aceptado del salón/TattooChair: las mesas, reparación y descontrol heredan NormalPlus en vez de forzar Normal. Cinco grafos cambian solo 65 bytes de flags corporales; todos los CLIP y accesorios idénticos. Dos fuentes productivas, 7040 recursos idénticos; pruebas dirigidas, nueve gates y 59 suites pasaron. La traza 8C063E5F confirma reparación manual terminada con31; continuidad visual de32 pendiente';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.32: el usuario confirma que31 mejora reparación pero NO los cortes. Traza8C063E5F: 27 ciclos de reparación manual avanzan hasta0 y SERVO_REPAIRED21403.387; no CRAFT_PHASE ni errorOFB. No atribuir los cortes a reparación bloqueada ni volver a cambiar sus tiempos, puntos o contacto. Referencia aceptada0.28.10/TattooChair: NormalPlus15000 + quitar OverridePriority0x4 de bodyPlay, StandingNormal10000 vivo por debajo. Mesas ya adquirían15000 pero65Playx/y de cinco grafos forzaban10000; SecondaryServo también adquiríaDefault. Quitar SOLO0x4 en x/y de ServoRepair/Fault y tres Workbench; Secondary adquiereNormalPlus solo para esos dos kinds, espectadoresDefault intactos. Conservar HoldPose32768, todos los demás flags/objetos/estados/transiciones, marcadores finales, CLIP completos, contacto, aprendizaje/medidor y recuperación de pose de31. 65bytes en5JAZZ + DLL;7040 recursos intactos/7046total/282fuentes. Dos fuentes: Bootstrap/Secondary. Base31 rechazada por tests de prioridad; lector independiente contrasta salón nativo. Los tests NO ejecutan arbitraje C++: esperar prueba visual nativa. Respaldo completo31. Ver docs/SERVO_REPARACION_0_35_32.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_REPARACION_0_35_32.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03532*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','trace_audit.json','installation.json','frozen_inputs.json','assets_manifest.json']:
  shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/n)
 shutil.copy2(ROOT/'docs/SERVO_REPARACION_0_35_32.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.32',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.32',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03532 candidate recorded; 282 canonical sources match checkpoint.')
if __name__=='__main__':main()
