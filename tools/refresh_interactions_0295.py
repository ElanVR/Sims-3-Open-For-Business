"""Run the focused checks, without compiling or starting the general suite gate."""
import subprocess,sys
from gate_interactions_0295 import focused_verifiers
from prepare_interactions_0295 import B,O
if __name__=='__main__':
 for tool,_,_ in focused_verifiers():subprocess.run([sys.executable,str(B/'tools'/tool),'--stage',str(O)],cwd=str(B),check=True)
