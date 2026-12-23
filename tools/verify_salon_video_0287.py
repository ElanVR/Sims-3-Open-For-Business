"""Run salon regressions in the current revision's staging, never old snapshots."""
import subprocess,sys
from prepare_salon_video_0287 import B,O

def main():
 commands=[
  ['tools/verify_salon_interactions_0287.py'],
  ['tools/verify_salon_offers_0286.py','--stage',str(O)],
  ['tools/verify_salon_appearance_0287.py'],
  ['tools/verify_salon_runtime_0280.py','--stage',str(O)],
  ['tools/verify_salon_acceptance_0287.py'],
  ['tools/verify_salon_dispatch_0287.py'],
 ]
 for command in commands:
  print('Running '+' '.join(command),flush=True)
  result=subprocess.run([sys.executable,*command],cwd=B)
  result.check_returncode()
 print('0.28.7 salon managed regressions PASS; full 59-suite gate and native game remain separate.')

if __name__=='__main__':main()
