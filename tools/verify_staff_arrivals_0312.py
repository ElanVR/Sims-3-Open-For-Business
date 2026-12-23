from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/staff_arrivals_0_31_2');T=O/'tests';T.mkdir(exist_ok=True);C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def member(s,name):
 a=s.index(name);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def main():
 s=(B/'src/RegisterInteractions.cs').read_text(encoding='utf8');p=T/'PayEligibilityProduction.cs';p.write_text('using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Objects.ElanvrBusiness;namespace Elanvr.OpenForBusiness{public static class PayAtRegister{'+member(s,'public static bool Available(')+'}}',encoding='utf8')
 pay=s[s.index(' public sealed class PayAtRegister'):];assert 'return !autonomous&&Available(sim,target);'in pay and 'if(!Available(Actor,Target))return false;'in pay
 assert 'StaffArrival.Instantiate(description,lot)'in(B/'src/ClothingCommunity.cs').read_text(encoding='utf8')
 assert 'Business.PublicCommunity?StaffArrival.Instantiate(d,Lot):d.Instantiate(d.LotHome)'in(B/'src/BusinessSession.cs').read_text(encoding='utf8')
 boot=(B/'src/Bootstrap.cs').read_text(encoding='utf8');assert 'BusinessIdlePolicy.Tick();'in boot and 'StaffArrival.Stop' in boot and 'BusinessIdlePolicy.Stop' in boot
 menu=(B/'src/RestaurantInteractions.cs').read_text(encoding='utf8');assert 'tooltip=delegate{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Termina y paga la compra o el servicio pendiente antes de pedir mesa.");};return false;'in menu
 files=[B/'src/StaffArrival.cs',B/'src/BusinessIdlePolicy.cs',p,B/'tests/StaffArrivalsTests0312.cs'];exe=T/'StaffArrivalsTests.exe'
 for args in [[C,'/nologo','/out:'+str(exe)]+list(map(str,files)),[str(exe)]]:
  r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 report=dict(status='PASS',output=r.stdout,native_game_tested=False,sources={str(p):hashlib.sha256(p.read_bytes()).hexdigest()for p in files})
 (T/'staff_arrivals.json').write_text(json.dumps(report,indent=2),encoding='utf8')
 # These mutations must be rejected by the behavioral tests, not a text check.
 negatives=[('overlapping_spawn','StaffArrival.cs','if(!GlobalFunctions.FindGoodLocation(proxy,search,out position,out forward)||!Valid(position)||(position-wanted).Length()>1||!World.IsSimRoutable(position.x,position.z)||!Clear(position))continue;','if(!GlobalFunctions.FindGoodLocation(proxy,search,out position,out forward))continue;'),('idle_leak','BusinessIdlePolicy.cs','sim.IdleManager.DisallowUniqueIdleAnimations=original;','sim.IdleManager.DisallowUniqueIdleAnimations=true;'),('old_checkout_guard','PayEligibilityProduction.cs','business.Open&&visit.Phase==VisitPhase.Browsing||','false||')]
 for name,file,old,new in negatives:
  source=next(p for p in files if p.name==file);code=source.read_text(encoding='utf8');assert old in code;mutation=T/(name+'.cs');mutation.write_text(code.replace(old,new),encoding='utf8');negative=T/(name+'.exe')
  r=subprocess.run([C,'/nologo','/out:'+str(negative)]+[str(mutation if p==source else p)for p in files],capture_output=True,text=True);assert r.returncode==0,(r.stdout,r.stderr)
  r=subprocess.run([str(negative)],capture_output=True,text=True);assert r.returncode!=0,name
 print('Three negative controls rejected: overlapping spawn, leaked idle flag, circular checkout eligibility')
if __name__=='__main__':main()
