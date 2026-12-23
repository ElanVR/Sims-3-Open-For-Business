"""Run production registration before and after native NPC lot travel."""
from pathlib import Path
import sys,re,subprocess,hashlib,json
B=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/restaurant_rebuild_0_36_2/tests');S.mkdir(exist_ok=True,parents=True)
def method(s,name):
 a=s.index(name);p=s.index('{',a)+1;depth=1
 while depth:depth+=(s[p]=='{')-(s[p]=='}');p+=1
 return s[a:p]
def main():
 p=B/'src/RestaurantInteractions.cs';source=p.read_text(encoding='utf8');code=method(source,'public static void Bind(')
 fixture=(B/'tests/RestaurantBindingTests0362.cs').read_text(encoding='utf8').replace('/*BIND*/',code).replace('/*COMMANDS*/',re.search(r'public enum Command\{[^}]+\}',source)[0]);host=S/'BindingProduction.cs';host.write_text(fixture,encoding='utf8');exe=S/'BindingProduction.exe'
 def run(text,name):
  f=S/(name+'.cs');f.write_text(text,encoding='utf8');out=S/(name+'.exe');r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(out),str(f)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(out)],capture_output=True,text=True)
 r=run(fixture,'BindingProduction');assert r.returncode==0,r.stdout+r.stderr;print(r.stdout)
 bad=run(fixture.replace('if(b==null&&!(obj is Sim))','if(b==null)',1),'BindingBeforeTravel');assert bad.returncode!=0,'baseline registration incorrectly passed';print('Rejected: lot-dependent NPC definition registration')
 report=dict(status='PASS',output=r.stdout,production_sha256=hashlib.sha256(p.read_bytes()).hexdigest(),negative_controls=['lot-dependent NPC definition registration'],native_game_executed=False);(S/'binding.json').write_text(json.dumps(report,indent=2),encoding='utf8')
if __name__=='__main__':main()
