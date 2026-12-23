"""Exercise the production paper's actual export/import with native stream doubles."""
from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/restaurant_rebuild_0_36_2/tests')
def method(s,name):
 a=s.index(name);p=s.index('{',a)+1;depth=1
 while depth:depth+=(s[p]=='{')-(s[p]=='}');p+=1
 return s[a:p]
def main():
 p=B/'src/RestaurantCoupons.cs';s=p.read_text(encoding='utf8');assert 'RestaurantMealCoupon:GameObject,IAmPutInMailbox'in s
 methods=''.join(method(s,n)for n in ['public override bool ExportContent(','public override bool ImportContent('])
 host='using System;using System.Collections.Generic;'+(B/'tests/RestaurantCouponCarrierTests0361.cs').read_text(encoding='utf8').replace('/*PRODUCTION_METHODS*/',methods)
 source=S/'CouponCarrier.cs';source.write_text(host,encoding='utf8');exe=S/'CouponCarrier.exe'
 r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(source)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 r=subprocess.run([str(exe)],capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 (S/'coupon_carrier.json').write_text(json.dumps(dict(status='PASS',output=r.stdout,production_sha256=hashlib.sha256(p.read_bytes()).hexdigest(),native_game_executed=False),indent=2),encoding='utf8')
if __name__=='__main__':main()
