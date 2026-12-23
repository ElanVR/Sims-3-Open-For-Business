"""Execute unedited production toy rules/interaction with native fault boundaries."""
import subprocess,hashlib,re,json
from research_workbenches_0350 import B,O,dump
def main():
 out=O/'tests/twirl';out.mkdir(parents=True,exist_ok=True);rules=B/'modules/services/crafting/WorkbenchToyRules.cs';use=B/'modules/services/crafting/WorkbenchTwirl.cs';sources=[rules,use,B/'tests/WorkbenchTwirl0350Boundary.cs',B/'tests/WorkbenchTwirl0350Tests.cs'];csc='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
 def run(paths,name):
  exe=out/(name+'.exe');r=subprocess.run([csc,'/nologo','/reference:System.Core.dll','/out:'+str(exe),*map(str,paths)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True,timeout=30)
 result=run(sources,'Twirl');assert result.returncode==0,result.stdout+result.stderr;print(result.stdout.splitlines()[0]);negative=[]
 for label,source,old,new in [('adults_spin',rules,'return child||toddler;','return true;'),('wrong_fun_rate',rules,'speed==1?60:75','speed==1?80:75'),('wrong_dizzy_need',rules,'energy>=0','energy>0'),('lost_stock_guard',use,'&&!SaleUse.Blocked(target)&&target.User','&&target.User'),('pending_driver_disposed',use,'Pending=true;try{Driver.RequestState','Pending=false;try{Driver.RequestState'),('no_user_release',use,'if(Target!=null&&Target.User==Actor)Target.User=null;',''),('duplicate_speed_menu',use,'target.RemoveInteractionByType(pair.InteractionDefinition);',';')]:
  text=source.read_text(encoding='utf8');assert text.count(old)==1,(label,text.count(old));p=out/(label+'.cs');p.write_text(text.replace(old,new),encoding='utf8');r=run([p if x==source else x for x in sources],label);assert r.returncode!=0 and'FAIL:'in r.stdout+r.stderr,'Survived mutant: '+label;negative.append(label)
 # All exercised body phases must resolve in real staged Jazz bytes. The
 # general asset gate separately checks every actor/CLIP reference and arc.
 from build_business_animations import rcol_chunks
 from s3py.helpers import FNV32
 import struct
 actual={}
 for p in(O/'toy_motion').glob('*.jazz'):actual[p.stem]={struct.unpack_from('<I',p.read_bytes(),off+8)[0]for off,size in rcol_chunks(p.read_bytes())if p.read_bytes()[off:off+4]==b'S_St'}
 seen=[line[6:]for line in result.stdout.splitlines()if line.startswith('PHASE ')]
 for phase in seen:
  graph,state=phase.split(':');assert graph in actual and FNV32.hash(state)in actual[graph],phase
 dump(O/'tests/twirl_verification.json',dict(status='PASS',result=result.stdout.splitlines()[0],negative_controls=negative,exercised_serialized_phases=seen,sources={str(p.relative_to(B)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sources},native_game_executed=False,boundaries=['Native routing, Sim/need API and animation calls simulated','Cancellation during native Acquire and RequestState','Age/sale/busy restrictions, original rates and low-energy failure','Real serialized Jazz state names read independently'],remaining=['Toddler throw-up fallback, spectator logic, native rendering and routing']))
 print('Twirl negative controls rejected:',len(negative))
if __name__=='__main__':main()
