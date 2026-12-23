"""Record the full installed candidate and exact source checkpoint."""
from pathlib import Path
import sys,json,hashlib,shutil
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/servo_running_0_35_36');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.36');C=S/'checkpoint'
def read(p):return json.loads(p.read_text(encoding='utf8'))
def write(p,d):p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 i=read(S/'installation.json');m=read(R/'Elanvr_OpenForBusiness_TS3.manifest.json');assert i['installed_sha256']==m['package_sha256']and i['game_was_closed']and not i['saves_changed']
 for n,h in read(S/'frozen_inputs.json').items():assert sha(ROOT/n)==h,n
 p=ROOT/'.project/current_release.json';d=read(p);d.update(version='0.35.36',candidate=True,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),sha256=m['package_sha256'],asset_manifest=str(R/'Elanvr_OpenForBusiness_TS3.manifest.json'),assembly_version='0.35.36.0',resources=7055,sources=283,installation=i,in_game_tested=False,servo_water_status='Original sparse run overlays and native routing; visual engine blend validation pending',servo_water_report=str(S/'verification.json'),servo_trace_audit=str(S/'audit.json'),servo_rollback_package=m['base'],servo_rollback_sha256=m['base_sha256']);write(p,d)
 p=ROOT/'README.md';lines=p.read_text(encoding='utf8').splitlines();n=next(i for i,l in enumerate(lines)if l.startswith('Entrega actual:'));lines[n]='Entrega actual: **0.35.36 candidata instalada**, [descontrol de Servo al correr](docs/SERVO_DESCONTROL_0_35_36.md). Revisados1189cuadros: superposiciones originales de brazos/cabeza durante la ruta nativa, sin pistas de pelvis/piernas ni idle forzado. Reparación/apagado y recursos anteriores intactos.283fuentes,7055recursos;59suites y nueve gates pasaron. Validación visual en TS3 pendiente';p.write_text('\n'.join(lines)+'\n',encoding='utf8')
 p=ROOT/'AGENTS.md';t=p.read_text(encoding='utf8');rule='- 0.35.36: revisar1189cuadros completos del video26nov10-30-40. Original7F79182B:1018 inicia dos overlays independientes50% antes de ruta y los detiene después. Los dos CLIP0352 de500ms/16frames tenían57huesos y pose retenida; Spin fijaba brazos/raíz/piernas en bind. No volver a ejecutar Flail/Spin con SecondaryScene/Idle después de ruta. WorkbenchServoRunOverlay privado inicia LoopFlail/Spin/Both sin bloquear, acompaña ruta EA y sale al llegar; sin Idle ni lease de reparación, Dispose no-yield. Seis recursos privados:2clips con34/2huesos conservando valores empaquetados exactos,3máscaras (Body excluye cuello/cabeza cuando actúan ambos),1grafo conLoopAsNeeded/blend0.15, prioridad heredada15000 sinHoldPose/HoldAllPoses. Raíz/pelvis/piernas nunca ponderadas. OriginalFault solo Break intacto. TrazasAMOK_ROUTE_BEGIN/END, propietario/generación/modo cancelan limpiamente.283fuentes;Bootstrap/Fault y fuente nuevaRunOverlay, DLLmás6adiciones/7055total/7048anteriores idénticos. Mantener reparación35,poses,CAS,talleres/robots completos.131casos agua/ruta más pruebas dirigidas/9gates/59suites no prueban mezclador C++; respaldo35 y prueba visual pendiente. Ver docs/SERVO_DESCONTROL_0_35_36.md.\n\n';assert rule not in t;p.write_text(t.replace('# Trabajo en este proyecto\n\n','# Trabajo en este proyecto\n\n'+rule,1),encoding='utf8')
 sources={}
 for row in project.current_sources():
  n=row['new'];assert sha(ROOT/n)==m['production_source_hashes'][n]==sha(C/'sources'/n);sources[n]=sha(ROOT/n)
 files=['AGENTS.md','README.md','.project/current_release.json','.project/current_sources.json','docs/SERVO_DESCONTROL_0_35_36.md','build/Elanvr_OpenForBusiness.dll','build/compile_manifest.json','build/ticket_0_21_2_stamp.json','build/ticket_0_21_2_tests.json',*[str(p.relative_to(ROOT))for folder in ['tools','tests']for p in(ROOT/folder).glob('*03536*')]];extra={}
 for n in files:
  dest=C/n;dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(ROOT/n,dest);extra[n]=sha(dest)
 for n in ['verification.json','regression.json','audit.json','installation.json','frozen_inputs.json','assets_manifest.json','video/frames.json']:
  (C/n).parent.mkdir(parents=True,exist_ok=True);shutil.copy2(S/n,C/n);shutil.copy2(S/n,R/Path(n).name)
 shutil.copy2(ROOT/'docs/SERVO_DESCONTROL_0_35_36.md',R/'PRUEBA_Y_REVERSION.md')
 write(C/'checkpoint.json',dict(version='0.35.36',sources=sources,files=extra,package=str(R/'Elanvr_OpenForBusiness_TS3.package'),package_sha256=m['package_sha256'],native_game_executed=False))
 write(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/checkpoints/current_development.json'),dict(version='0.35.36',checkpoint=str(C),installed_package=i['installed_package'],sha256=i['installed_sha256']))
 print('Installed 03536 candidate recorded; 283 canonical sources match checkpoint.')
if __name__=='__main__':main()
