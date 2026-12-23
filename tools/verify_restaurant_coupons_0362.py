from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/restaurant_rebuild_0_36_2');T=S/'tests';T.mkdir(exist_ok=True)
def main():
 p=B/'src/RestaurantCoupons.cs';text=p.read_text(encoding='utf8');host=T/'CouponProduction.cs';host.write_text(text[:text.index('namespace Sims3.Gameplay.Objects.ElanvrBusiness{')],encoding='utf8');fixture=B/'tests/RestaurantCouponTests0361.cs';exe=T/'Coupons.exe'
 r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(fixture),str(host)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe)],capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 negatives=[];original=host.read_text(encoding='utf8')
 for name,old,new in [('wrong_reward_chance','level==GroupingSituation.HappinessLevel.Happy?50','level==GroupingSituation.HappinessLevel.Happy?100'),('duplicate_episode_reward','if(old.Group==group)return;','if(false)return;'),('spend_uncollected_mail','&&Find(p)!=null;',';')]:
  assert old in original,name;mutant=T/(name+'.cs');mutant.write_text(original.replace(old,new,1),encoding='utf8');binary=T/(name+'.exe')
  q=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(binary),str(fixture),str(mutant)],capture_output=True,text=True);assert q.returncode==0,q.stdout+q.stderr
  q=subprocess.run([str(binary)],capture_output=True,text=True);assert q.returncode!=0,name;negatives.append(dict(name=name,rejected=True));print('Rejected:',name)
 (T/'coupons.json').write_text(json.dumps(dict(status='PASS',output=r.stdout,production_sha256=hashlib.sha256(p.read_bytes()).hexdigest(),negative_controls=negatives,native_game_executed=False),indent=2),encoding='utf8')
if __name__=='__main__':main()
