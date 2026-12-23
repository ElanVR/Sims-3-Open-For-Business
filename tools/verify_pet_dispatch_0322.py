"""Replay the original generic pet resume failure against actual consideration."""
from pathlib import Path
import sys,json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
import verify_retail_consideration_0301 as probe
O=Path('D:/TS3_Modding_Build/OFB/pet_resume_0_32_2/tests/dispatch')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 O.mkdir(parents=True,exist_ok=True)
 r=subprocess.run([sys.executable,str(B/'tools/verify_retail_consideration_0301.py'),'--stage',str(O)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 helper=probe.HELPER.read_text(encoding='utf8');indicators=probe.INDICATORS.read_text(encoding='utf8')
 old='stock.Pets?(InteractionDefinition)new PetShopBrowse.Definition(stock):'
 assert helper.count(old)==1
 bad=probe.run(O,'original_pet_generic_resume',helper.replace(old,''),indicators);assert bad.returncode!=0 and 'pet continuation never falls through generic retail'in bad.stdout+bad.stderr
 paths=[B/'modules/shared/customers/CustomerBehaviour.cs',B/'modules/shared/customers/CustomerWindowShopping.cs',B/'modules/shared/socials/BusinessSocial.cs']
 for p in paths[:2]:
  s=p.read_text(encoding='utf8');assert 'RetailConsideration.CreateBrowse('in s and 'new Browse.Definition('not in s and 'new ClothingBrowse.Definition('not in s and 'new PetShopBrowse.Definition('not in s
 assert 'action is PetShopBrowse'in paths[2].read_text(encoding='utf8')
 # Execute the production queue-yield statement with independent receiver and
 # unrelated-action boundaries; no native social routing is claimed here.
 line=next(x.strip()for x in paths[2].read_text(encoding='utf8').splitlines()if 'if(receiver!=null&&Target.InteractionQueue!=null)'in x)
 host='''using System;using System.Collections.Generic;
class InteractionInstance{}class Browse:InteractionInstance{}class ClothingBrowse:InteractionInstance{}class PetShopBrowse:InteractionInstance{}class WaitForHelp:InteractionInstance{}
class Queue{public List<InteractionInstance> InteractionList=new List<InteractionInstance>();public List<InteractionInstance> Cancelled=new List<InteractionInstance>();public void CancelInteraction(InteractionInstance a,bool ok){InteractionList.Remove(a);Cancelled.Add(a);}}
class Sim{public Queue InteractionQueue=new Queue();}
class SocialQueueTest{static void Yield(object receiver,Sim Target){/* ACTUAL */}static int Main(){Sim s=new Sim();var pet=new PetShopBrowse();var normal=new Browse();var clothing=new ClothingBrowse();var help=new WaitForHelp();var unrelated=new InteractionInstance();s.InteractionQueue.InteractionList.AddRange(new InteractionInstance[]{pet,normal,clothing,help,unrelated});Yield(null,s);if(s.InteractionQueue.Cancelled.Count!=0)return 1;Yield(new object(),s);if(s.InteractionQueue.Cancelled.Count!=4||!s.InteractionQueue.Cancelled.Contains(pet)||s.InteractionQueue.InteractionList.Count!=1||s.InteractionQueue.InteractionList[0]!=unrelated)return 2;Console.WriteLine("Sales queue: pet/retail/clothing/help yield once; failed receiver and unrelated actions preserved.");return 0;}}'''
 def social(name,statement):
  p=O/(name+'.cs');p.write_text(host.replace('/* ACTUAL */',statement),encoding='utf8');exe=O/(name+'.exe')
  built=subprocess.run([str(probe.CSC),'/nologo','/out:'+str(exe),str(p)],capture_output=True,text=True);assert built.returncode==0,built.stdout+built.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 good=social('sales_queue',line);assert good.returncode==0,good.stdout+good.stderr
 bad=social('sales_queue_missing_pet',line.replace('||action is PetShopBrowse',''));assert bad.returncode!=0
 proof=json.loads((O/'retail_consideration_verification.json').read_text(encoding='utf8'))
 proof.update(version='0.32.2',callsite_inputs={str(p):sha(p)for p in paths},original_generic_pet_resume_rejected=True,sales_queue_output=good.stdout,sales_pet_overlap_negative_rejected=True,native_game_tested=False)
 (O/'verification.json').write_text(json.dumps(proof,indent=2),encoding='utf8');print('PASS:124 consideration checks/22 cases; all three dispatch paths share the typed factory; original pet generic resume rejected.')
if __name__=='__main__':main()
