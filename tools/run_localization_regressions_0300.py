"""Run the existing 59 suites with explicit native localization boundaries.

Production compilation is separate and uses the real TS3 assemblies. This hook
only supplies missing native lookup and layout collaborators to the older small
test executables; all gameplay methods and the actual text formatter still run.
"""
from pathlib import Path
import os,subprocess,sys
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/localization_0_30_0')
def main():
 O.mkdir(exist_ok=True,parents=True);audit=O/'legacy_compiler_boundaries.jsonl'
 audit.write_text('',encoding='utf8');env=dict(os.environ)
 bootstrap=str(B/'tests/localization_bootstrap')
 env['PYTHONPATH']=bootstrap+(os.pathsep+env['PYTHONPATH']if env.get('PYTHONPATH')else'')
 env['OFB_LOCALIZATION_TEST_BOUNDARY']='1';env['OFB_LOCALIZATION_BOUNDARY_AUDIT']=str(audit)
 return subprocess.call([sys.executable,str(B/'tools/verify_ticket_0_21_2.py')],cwd=str(B),env=env)
if __name__=='__main__':raise SystemExit(main())
