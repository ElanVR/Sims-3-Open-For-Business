"""Execute production waiter, menu result and visitor request methods."""
from pathlib import Path
import sys,json,subprocess,hashlib,re
B=Path(__file__).resolve().parents[1];S=Path('D:/TS3_Modding_Build/OFB/restaurant_rebuild_0_36_2');T=S/'tests';T.mkdir(exist_ok=True)
def method(text,signature):
 a=text.index(signature);start=text.index('{',a);depth=1;p=start+1
 while depth:
  depth+=(text[p]=='{')-(text[p]=='}');p+=1
 return text[a:p]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 natives=(B/'src/RestaurantNative.cs').read_text(encoding='utf8');menus=(B/'src/RestaurantMenuDialog.cs').read_text(encoding='utf8');inter=(B/'src/RestaurantInteractions.cs').read_text(encoding='utf8')
 pieces=[('RestaurantNativeAction',method(natives,'  private bool TakeOrder()')+method(natives,'  public bool TakesOrderFor(')),('RestaurantInteractions',method(inter,'  public static bool CanVisitOrder(')+method(inter,'  public static bool CanVisitDiner(')+method(inter,'  public static bool VisitorOrder(')+method(inter,'  public static bool SelectVisitorRecipe(')+re.search(r'public enum Command\{[^}]+\}',inter)[0]),('RestaurantMenuDialog',method(menus,'  private static bool ApplySelection(').replace('private static bool','public static bool',1))]
 host=T/'ProductionMethods.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Actors;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{'+''.join('public partial class '+n+'{'+code+'}'for n,code in pieces)+'}',encoding='utf8')
 exe=T/'RestaurantVisitors.exe';fixture=B/'tests/RestaurantVisitorTests0362.cs';p=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(fixture),str(host)],capture_output=True,text=True);assert p.returncode==0,p.stdout+p.stderr
 p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr);assert p.returncode==0
 negatives=[];original=host.read_text(encoding='utf8')
 for name,old,new in [
  ('omit_server_in_use','party.Stage==RestaurantStage.WaitingOrder&&party.OrderTaking','party.Stage==RestaurantStage.WaitingOrder&&true'),
  ('stale_wrapper_identity','return party.Stage==RestaurantStage.WaitingOrder','return RestaurantFlow.OwnsAction(party,waiter.CurrentInteraction)&&party.Stage==RestaurantStage.WaitingOrder'),
  ('unbounded_waiter','if(cycles++>=10)','if(false)'),
  ('wrong_owner_clear','Data.Party.VisitorFlow&&Data.Party.WaiterId==Actor.SimDescription.SimDescriptionId)Data.Party.OrderTaking=false','Data.Party.VisitorFlow)Data.Party.OrderTaking=false')
 ]:
  assert old in original,(name,old);mutant=T/(name+'.cs');mutant.write_text(original.replace(old,new,1),encoding='utf8');binary=T/(name+'.exe')
  q=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(binary),str(fixture),str(mutant)],capture_output=True,text=True);assert q.returncode==0,q.stdout+q.stderr
  q=subprocess.run([str(binary)],capture_output=True,text=True);assert q.returncode!=0,name;negatives.append(dict(name=name,rejected=True));print('Rejected:',name)
 report=dict(status='PASS',output=p.stdout,sources={n:sha(B/'src'/n)for n in ['RestaurantNative.cs','RestaurantInteractions.cs','RestaurantMenuDialog.cs']},negative_controls=negatives,native_game_executed=False,fixture_sha256=sha(fixture));(T/'ordering.json').write_text(json.dumps(report,indent=2),encoding='utf8')
if __name__=='__main__':main()
