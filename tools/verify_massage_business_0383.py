"""0.38.3: TS2 Set Price dialog for the massage table / lemonade stand and the Massage Business Mod.

User request (6/12/2026):
1. Changing the massage and lemonade prices must use the ported TS2 Set Price UI, as in TS2:
   - massage 'Interaction - Set Price' (7F514EE5:2024) calls 'Interaction - Shops - Sell Price';
   - lemonade 'Stand - Change Price' (7F9C13A1:101E) opens Dialog type 0x28 (OFB Set Price).
2. Port the Massage Business Mod (simler90, MTS, UPDATE9), which re-enables the massage
   business logic TS2 left unfinished (see docs/MASAJES_NEGOCIO_0_38_3.md).

Runs the real ServicePriceDialog against the actual TS2 price layout (same harness as
0.30.14) and the real manager coordinator with a masseuse double, each with negative
controls, plus source contracts for the game-only massage code.
"""
from pathlib import Path
import sys,json,subprocess,hashlib,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from verify_ticket_flow_0312 import member,CSC
O=Path('D:/TS3_Modding_Build/OFB/massage_business_0_38_3');T=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14')
M=B/'modules/services/massage_lemonade'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def compile_run(folder,files,args=(),defines=None,refs=()):
 folder.mkdir(parents=True,exist_ok=True);exe=folder/'Tests.exe'
 cmd=[CSC,'/nologo','/out:'+str(exe)]+['/r:'+r for r in refs]+(['/define:'+defines] if defines else [])+[str(p) for p in files]
 r=subprocess.run(cmd,capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
 return subprocess.run([str(exe)]+[str(a) for a in args],capture_output=True,text=True)
def mutated(folder,path,before,after):
 text=path.read_text(encoding='utf8');assert text.count(before)==1,(path.name,before[:60]);q=folder/path.name;folder.mkdir(parents=True,exist_ok=True);q.write_text(text.replace(before,after),encoding='utf8');return q
def main():
 O.mkdir(parents=True,exist_ok=True);out=O/'tests';out.mkdir(exist_ok=True);negatives=[];outputs={}
 # ---------------------------------------------------------------- price dialog
 m=json.loads((T/'ui_manifest.json').read_text(encoding='utf8'));layout=next(T/r['file']for r in m['resources']if r['type']==0x025c95b6)
 points=T/'tests/wedge_points.csv';assert points.exists(),'run tools/verify_ticket_price_0314.py first (wedge points)'
 source=(B/'src/BusinessPresentation.cs').read_text(encoding='utf8');a=source.index('public static readonly int[] PriceBands=');z=source.index(';',a)+1
 host=out/'PriceBandProduction.cs';host.write_text('namespace Elanvr.OpenForBusiness{public static class BusinessPresentation{'+source[a:z]+member(source,'public static string[] PriceNames')+'}}',encoding='utf8')
 dialog=B/'src/TicketPriceDialog.cs'
 price_files=[B/'src/TicketPriceRules.cs',dialog,B/'src/Ts2Skin.cs',B/'src/OFBLocalization.cs',B/'tests/TicketPriceBoundary0314.cs',B/'tests/ServicePriceBoundary0383.cs',B/'tests/ServicePriceTests0383.cs',host]
 r=compile_run(out/'price',price_files,(layout,points),refs=('System.Xml.dll',));outputs['price']=r.stdout+r.stderr;print(outputs['price'].strip());assert r.returncode==0
 for name,before,after in[
  ('stale_result_committed','!dialog.Accepted||!dialog.Current||!dialog.Choice.Valid)return false;\n    chosen=','!dialog.Accepted||!dialog.Choice.Valid)return false;\n    chosen='),
  ('maximum_ignored','chosen=Math.Min(max,dialog.Choice.Rate);','chosen=dialog.Choice.Rate;'),
  ('band_identity_lost','chosenMode=dialog.Choice.Mode;return true;','return true;'),
  ('opens_without_permission','||valid==null||!valid())return false;\n   SaleTool.Stop();','||valid==null)return false;\n   SaleTool.Stop();'),
 ]:
  text=dialog.read_text(encoding='utf8').replace('\r\n','\n');assert text.count(before)==1,name
  folder=out/name;folder.mkdir(exist_ok=True);q=folder/dialog.name;q.write_text(text.replace(before,after),encoding='utf8')
  res=compile_run(folder,[q if p==dialog else p for p in price_files],(layout,points),refs=('System.Xml.dll',));assert res.returncode!=0,'Negative control passed: '+name
  negatives.append(dict(name=name,output=(res.stdout+res.stderr)[-400:]));print('Rejected',name)
 # ---------------------------------------------------------------- manager keeps the masseuse
 helper=B/'modules/shared/employees/BusinessManagers.cs';model=B/'modules/core/business/BusinessModel.cs'
 mgr=[helper,model,B/'tests/ManagerParityBoundary0382.cs',B/'tests/MassageManagerBoundary0383.cs',B/'tests/MassageManagerTests0383.cs',B/'src/OFBLocalization.cs']
 r=compile_run(out/'manager',mgr,defines='MANAGER_ORDERS_DOUBLE;MANAGER_MASSAGE_DOUBLE');outputs['manager']=r.stdout+r.stderr;print(outputs['manager'].strip());assert r.returncode==0
 q=mutated(out/'masseuse_reassigned',helper,'&&!ManagerMassage.Working(sim);','; ')
 res=compile_run(out/'masseuse_reassigned',[q]+mgr[1:],defines='MANAGER_ORDERS_DOUBLE;MANAGER_MASSAGE_DOUBLE');assert res.returncode!=0,'Negative control passed: masseuse_reassigned'
 negatives.append(dict(name='masseuse_reassigned',output=(res.stdout+res.stderr)[-400:]));print('Rejected masseuse_reassigned')
 q=mutated(out/'pending_order_applied',helper,'if(sim!=null&&ManagerMassage.Working(sim)){','if(false){')
 res=compile_run(out/'pending_order_applied',[q]+mgr[1:],defines='MANAGER_ORDERS_DOUBLE;MANAGER_MASSAGE_DOUBLE');assert res.returncode!=0,'Negative control passed: pending_order_applied'
 negatives.append(dict(name='pending_order_applied',output=(res.stdout+res.stderr)[-400:]));print('Rejected pending_order_applied')
 # ---------------------------------------------------------------- source contracts (game-only code)
 svc=(M/'MassageService.cs').read_text(encoding='utf8');act=(M/'MassageInteractions.cs').read_text(encoding='utf8');lem=(M/'LemonadeInteractions.cs').read_text(encoding='utf8');obj=(M/'MassageLemonadeObjects.cs').read_text(encoding='utf8')
 contracts=[
  ('massage price uses the TS2 Set Price dialog','ServicePriceDialog.Show(t,MassageRules.DefaultPrice,t.Price,t.PriceMode,MassageRules.MaxPrice,valid,out price,out mode)' in act),
  ('lemonade price uses the TS2 Set Price dialog','ServicePriceDialog.Show(stand,LemonadeRules.DefaultPrice,stand.Price,stand.PriceMode,LemonadeRules.MaxPrice,valid,out price,out mode)' in lem),
  ('no text prompt left for prices','StringInputDialog' not in act and 'StringInputDialog' not in lem),
  ('price band persisted on both objects',obj.count('PriceMode;')==2),
  ('be masseuse: owner, family or employee assigns itself','Add(results,t,MassageMode.Assign,MassageKind.None,a,0)' in act and 'OtherId==a.SimDescription.SimDescriptionId?MassageService.MayWork(a,t)' in act),
  ('family works while the lot has a business','return OwnerFamily(sim,table)||Registry.Owns(sim,b);' in svc),
  ('player Sims are never re-pushed to the table; no break / sent home','sim.IsSelectable||e.OnBreak||e.SentHome||e.Quit)return;' in svc),
  ('customers: needs, 24h pause and TS2 price decision','&&Wants(sim)&&' in svc and 'MassageRules.Buys(table.Price,out expensive)' in svc and 'MassageRules.Rested(t.LastMassage,Bootstrap.Now)' in svc),
  ('owner family never an autonomous customer','!OwnerFamily(sim,table)&&!IsNpc(table,sim)' in svc),
  ('sell: afford and needs before the price decision',act.index('CantAffordMassage,other.FullName')<act.index('if(!MassageService.Wants(other))')<act.index('if(!MassageRules.Buys(t.Price,out expensive))')),
  ('business lot charges ask/give/learn',act.count('Registry.At(t.LotCurrent)!=null?')==2),
  ('either partner stops at -90','if(MassageService.Exhausted(Actor)||MassageService.Exhausted(masseuse))break;' in act and 'StopNeedFloor=-90f' in svc and 'BuyNeedFloor=-80f' in svc),
  ('after giving, family/employee becomes the masseuse again','after=give' in act),
  ('massage recorded after payment','if(!MassageService.Pay(s))return false;MassageService.Massaged(Actor);' in act),
  ('manager helper reads the table assignment','t.AssignedMasseuseId==id)return true;' in svc and 'internal static class ManagerMassage' in svc),
  ('assigned employee leaves his current job for the table (bench 20261206_224822)','other!=Actor&&!other.IsSelectable&&other.InteractionQueue!=null&&!(other.CurrentInteraction is MassageWork)&&!(other.CurrentInteraction is MassageAttend))other.InteractionQueue.CancelAllInteractions();MassageService.Attend(t,other);' in act),
  ('a running NPC purchase is not cut by autonomy (bench 20261206_230529)','if(IsLead&&!Actor.IsSelectable&&GetPriority().Level<InteractionPriorityLevel.High)SetPriority(new InteractionPriority(InteractionPriorityLevel.High));' in act),
  ('swimwear (towel) kept while on the table (bench 20261206_232730)','if(Actor.CurrentOutfitCategory!=OutfitCategories.Swimwear&&s.Current){Actor.SwitchToOutfitWithoutSpin(OutfitCategories.Swimwear);' in act),
  ('the stand never takes the masseuse (bench 20261206_233952)','||Operating(sim)||ManagerMassage.Working(sim))return false;' in (M/'LemonadeService.cs').read_text(encoding='utf8')),
  ('always back to everyday clothes (user decision)','Actor.SwitchToOutfitWithSpin(Sim.ClothesChangeReason.Force,OutfitCategories.Everyday);' in act),
 ]
 failed=[n for n,ok in contracts if not ok];assert not failed,failed
 for n,_ in contracts:print('  contract',n)
 inputs=price_files[:-1]+mgr+[M/'LemonadeService.cs',M/'MassageService.cs',M/'MassageInteractions.cs',M/'LemonadeInteractions.cs',M/'MassageLemonadeObjects.cs',Path(__file__)]
 report=dict(status='PASS',version='0.38.3',outputs=outputs,negative_controls=negatives,contracts=[n for n,_ in contracts],inputs={str(p):sha(p) for p in inputs},native_game_executed=False)
 (O/'massage_business_verification.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8')
 print('0.38.3 massage business PASS:',len(negatives),'faulty implementations rejected;',len(contracts),'source contracts')
 return 0
if __name__=='__main__':sys.exit(main())
