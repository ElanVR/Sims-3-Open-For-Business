"""0.36.6: customer menus on restaurant staff match TS2.

Executes the production CustomerStaff / CustomerSettlementTarget /
StaffSettlementMenu (extracted verbatim from src) against the TS2 table, checks
that Definition.Test wires them for Be Seated, Pay Bill/Give Up Seat, Use
Coupon and Skip Out on Bill, hides the owner-only group variant from
customers and labels the bill like TS2. Compiled mutants must be rejected.
"""
from pathlib import Path
import sys,json,subprocess,hashlib,re
B=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/restaurant_menus_0_36_6');T=S/'tests';T.mkdir(parents=True,exist_ok=True)
CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def method(text,signature):
 a=text.index(signature);start=text.index('{',a);depth=1;p=start+1
 while depth:
  depth+=(text[p]=='{')-(text[p]=='}');p+=1
 return text[a:p]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def build(host,name):
 exe=T/(name+'.exe');fixture=B/'tests/RestaurantCustomerMenuTests0366.cs'
 q=subprocess.run([CSC,'/nologo','/out:'+str(exe),str(fixture),str(host)],capture_output=True,text=True);assert q.returncode==0,q.stdout+q.stderr
 return subprocess.run([str(exe)],capture_output=True,text=True)
def main():
 inter=(B/'src/RestaurantInteractions.cs').read_text(encoding='utf8');rules=(B/'src/RestaurantRules.cs').read_text(encoding='utf8')
 code=('namespace Elanvr.OpenForBusiness{public partial class RestaurantInteractions{'+method(inter,'  public static bool CustomerStaff(')+method(inter,'  public static bool CustomerSettlementTarget(')+'}'
  'public static partial class RestaurantRules{'+method(rules,'        public static bool StaffSettlementMenu(')+'}}')
 host=T/'ProductionMenus.cs';host.write_text(code,encoding='utf8')
 p=build(host,'CustomerMenus');print(p.stdout.strip());assert p.returncode==0,p.stdout+p.stderr
 # Definition.Test / GetInteractionName wiring (production text).
 wiring={
  'be_seated_host_or_server':'!(t is RestaurantHostStand)&&(!(t is Sim)||Registry.Owns(a,b)||!CustomerStaff(b,(Sim)t)))return false;'in inter,
  'group_variant_owner_only':'if(Action==Command.BeSeatedGroup&&!Registry.Owns(a,b))return false;'in inter,
  'coupon_settlement_target':'RestaurantCoupons.CanRedeem(a,party)&&CustomerSettlementTarget(b,t,party);'in inter,
  'bill_settlement_target':'(party.VisitorFlow?CustomerSettlementTarget(b,t,party):party.AllServed'in inter,
  'dash_settlement_target':'party.Bill>0&&!Registry.Owns(a,b)&&(!party.VisitorFlow||CustomerSettlementTarget(b,t,party));'in inter,
  'bill_label_ts2':'bill.Bill>0?OFBLocalization.Text("Pagar factura {0} §",bill.Bill):OFBLocalization.Text("Renunciar a asiento")'in inter,
  'no_unrestricted_bill':'if(Action==Command.Bill)return party!=null&&!party.Receipt.Completed&&(party.VisitorFlow||'not in inter,
  'no_host_only_coupon':'StaffJob.Host));'not in inter.split('if(Action==Command.UseCoupon)')[1].split('\n')[0]}
 loc=json.loads((S/'localization_manifest.json').read_text(encoding='utf8'))
 sources={m['source'] for m in loc['messages']};wiring['labels_localized']={'Pagar factura {0} §','Renunciar a asiento'}<=sources
 negatives=[];original=host.read_text(encoding='utf8')
 for name,old,new in [
  ('staff_any_state','return ts2State==FinalState||ts2State==CancelledState;','return true;'),
  ('cook_offers_menu','||RestaurantFlow.AssignedTo(b,id,StaffJob.Waiter)','||RestaurantFlow.AssignedTo(b,id,StaffJob.Waiter)||RestaurantFlow.AssignedTo(b,id,StaffJob.Chef)'),
  ('host_only_menu','return RestaurantFlow.AssignedTo(b,id,StaffJob.Host)||RestaurantFlow.AssignedTo(b,id,StaffJob.Waiter);','return RestaurantFlow.AssignedTo(b,id,StaffJob.Host);'),
  ('podium_state_gated','if(target is RestaurantHostStand)return true;','if(target is RestaurantHostStand)return party!=null&&RestaurantRules.StaffSettlementMenu(party.OriginalDiningState);'),
  ('any_sim_settles','return party!=null&&CustomerStaff(b,sim)&&RestaurantRules.StaffSettlementMenu(party.OriginalDiningState);','return party!=null&&RestaurantRules.StaffSettlementMenu(party.OriginalDiningState);')]:
  assert old in original,(name,old);m=T/(name+'.cs');m.write_text(original.replace(old,new,1),encoding='utf8')
  q=build(m,name);rejected=q.returncode!=0;negatives.append(dict(name=name,rejected=rejected));print(('Rejected: ' if rejected else 'NOT REJECTED: ')+name)
 passed=p.returncode==0 and all(wiring.values())and all(n['rejected']for n in negatives)
 report=dict(passed=passed,output=p.stdout,wiring=wiring,negative_controls=negatives,native_game_executed=False,
  sources={n:sha(B/'src'/n)for n in['RestaurantInteractions.cs','RestaurantRules.cs']},fixture_sha256=sha(B/'tests/RestaurantCustomerMenuTests0366.cs'))
 (S/'customer_menus_results.json').write_text(json.dumps(report,indent=1),encoding='utf8')
 print('wiring',wiring);print('PASS' if passed else 'FAIL');sys.exit(0 if passed else 1)
if __name__=='__main__':main()
