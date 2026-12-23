"""Run the existing coordinator suite with its declared native lookup boundary."""
from pathlib import Path
import ast,sys,subprocess,json
B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B/'tests'),str(B/'tools')]
from localization_test_support_0300 import compiler_args
native=subprocess.Popen
subprocess.Popen=lambda args,*a,**k:native(compiler_args(args),*a,**k)
p=B/'tests/run_tests.py';source=p.read_text(encoding='utf8');tree=ast.parse(source)
loop=next(n for n in tree.body if isinstance(n,ast.For)and isinstance(n.iter,ast.Name)and n.iter.id=='cases')
lines=source.splitlines(True);code=''.join(lines[:loop.lineno-1])+"\ncases=[c for c in cases if c[0]=='RestaurantFlowTests']\n"+''.join(lines[loop.lineno-1:loop.end_lineno])+"\nassert len(reports)==1 and reports[0]['exit_code']==0,reports\n"
scope={'__file__':str(p),'__name__':'coordinator_audit'};exec(compile(code,str(p),'exec'),scope)
S=Path('D:/TS3_Modding_Build/OFB/restaurant_parity_0_36_3/tests');S.mkdir(exist_ok=True)
(S/'coordinator.json').write_text(json.dumps(scope['reports'],indent=2),encoding='utf8')
