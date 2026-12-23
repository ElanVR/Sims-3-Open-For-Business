"""Mirror ownership, category pie menus and clothing transition regression."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B/'tests'),str(B)]
import verify_clothing_0_19_3 as regression
FEATURES=[('ClothingExtensionTransitions','tests/verify_clothing_transitions_0_19_4.py')]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def inputs():
 result=regression.inputs();paths=[B/'tools'/n for n in ['verify_clothing_0_19_4.py','build_clothing_0_19_4.py','build_clothing_transitions_0_19_4.py']]
 paths += [B/'docs/ROPA_ESPEJO_TRANSICIONES_0_19_4.md',B/'research/clothing/native/Sims3.Gameplay.Objects.Decorations.Mirror.decompiled.cs',B/'research/restaurant_native/InteractionInstance.cs',B/'research/animation_transitions_0_17_5/NativeBridgeOrigin.cs',B/'local_ts3_clothing_transitions_0_19_4/manifest.json']
 paths += [B/'local_ts3_clothing_transitions_0_19_4'/r['file']for r in json.loads((B/'local_ts3_clothing_transitions_0_19_4/manifest.json').read_text(encoding='utf8'))['resources']]
 result.update({p.relative_to(B).as_posix():sha(p)for p in paths});return result
def main():
 before=inputs();regression.main();reports=json.loads((B/'build/clothing_0_19_3_tests.json').read_text(encoding='utf8'))
 for name,file in FEATURES:
  p=subprocess.run([sys.executable,str(B/file)],capture_output=True,text=True);reports.append(dict(name=name,exit_code=p.returncode,output=p.stdout,stderr=p.stderr));print(name,p.returncode,p.stdout,p.stderr,flush=True)
 report=B/'build/clothing_0_19_4_tests.json';report.write_text(json.dumps(reports,indent=2),encoding='utf8')
 if any(r['exit_code']for r in reports)or before!=inputs():raise ValueError('Failed regression or changed verification inputs')
 (B/'build/clothing_0_19_4_stamp.json').write_text(json.dumps(dict(status='PASS',version='0.19.4',assembly_sha256=sha(B/'build/Elanvr_OpenForBusiness.dll'),report_sha256=sha(report),inputs=before,test_suites=len(reports),native_game_executed=False),indent=2),encoding='utf8');print('Clothing mirror/category/transitions gate PASS; suites=',len(reports))
if __name__=='__main__':main()
