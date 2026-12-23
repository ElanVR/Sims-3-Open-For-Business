"""Audit the actual integration call sites; no native routing/render claim."""
from pathlib import Path
import hashlib,json
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/retail_consideration_0_30_1')
FILES=['modules/core/interactions/Interactions.cs','modules/clothing/logic/ClothingInteractions.cs','modules/shared/socials/BusinessSocial.cs','modules/shared/customers/CustomerAttention.cs','modules/shared/customers/CustomerBehaviour.cs','modules/shared/customers/CustomerOffer.cs','modules/core/business/BusinessSession.cs','modules/clothing/logic/ClothingSuggest.cs','modules/clothing/objects/fitting_booth/scripts/ClothingTryOn.cs','ui/purchase_interest/scripts/CustomerIndicators.cs']
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def check(sources):
 retail,cloth,social,attention,help,offer,session,suggest,trial,indicator=[sources[p]for p in FILES]
 assert retail.index('CommercialBusiness.RouteBrowse(Actor,Target)')<retail.index('RetailConsideration.Begin(visit,stock,this)')
 assert cloth.index('ClothingActions.RouteRack(Actor,rack)')<cloth.index('motion.Phase("Start",true)')<cloth.index('RetailConsideration.Begin(visit,stock,this)')
 for source in(retail,cloth[:cloth.index("public sealed class ClothingBuy")]):
  assert 'RetailConsideration.Advance(visit,stock,this)'in source and'RetailConsideration.End(visit,this)'in source
  assert 'brain.BrowseMinutes++'not in source and'CustomerBehaviour.Interest(visit,stock,false)'not in source
 assert social.index('RetailConsideration.BeginSales(mRetailVisit,this,receiver)')<social.index('CancelInteraction(action,false)')
 assert 'action is ClothingBrowse'in social and'RetailConsideration.SalesReady(mRetailVisit,this)'in social
 assert 'v.Receipt!=mRetailReceipt'in social and'CustomerOffer.Desired(v,mRetailWanted)'in social
 assert 'CustomerAttention.Apply(Actor,Target,v,def.Action,suggested,this)'in social
 assert 'RetailConsideration.Continue(v,v.Stock,this,0)'in social and'RetailConsideration.End(mRetailVisit,this)'in social
 assert 'CustomerBehaviour.Interest('not in attention and'RetailConsideration.OwnsSales(visit,owner)'in attention
 assert 'RetailConsideration.Adjust(visit,stock,owner,'in attention
 assert 'stock.CatalogKey==wanted'in offer and'RetailConsideration.Considering(v)'in session and'CustomerBehaviour.HelpReady(v)'in session
 assert 'RetailConsideration.Forget(v)'in session
 assert 'RetailConsideration.BeginSales(mRetailVisit,this,receiver)'in suggest and'RetailConsideration.Continue(visit,Stock,this,0)'in suggest
 assert 'RetailConsideration.SuspendForFitting(visit,this)'in cloth and'RetailConsideration.Continue(definition.ResumeVisit,definition.ResumeStock,null,0)'in trial
 assert 'RetailConsideration.Considering(visit)'in indicator
 old=(O/'baseline/sources/src/CustomerIndicators.cs').read_text(encoding='utf8')
 assert old.replace('(visit.Phase!=VisitPhase.Browsing||visit.Stock==null||!visit.Stock.Available)','(!RetailConsideration.Considering(visit))')==indicator
 assert 'StandardEntry(false)'in help[help.index('public sealed class WaitForHelp'):help.index('public sealed class WaitForCheckout')]
 return 24
def main():
 sources={p:(B/p).read_text(encoding='utf8')for p in FILES};checks=check(sources);negatives=[]
 for name,path,old,new in [('old_social_handoff',FILES[2],'RetailConsideration.BeginSales(mRetailVisit,this,receiver)','/* omitted */'),('wrong_clothing_resume',FILES[8],'RetailConsideration.Continue(definition.ResumeVisit,definition.ResumeStock,null,0)','/* omitted */')]:
  bad=dict(sources);bad[path]=bad[path].replace(old,new);rejected=False
  try:check(bad)
  except (AssertionError,ValueError):rejected=True
  assert rejected;negatives.append(dict(name=name,rejected=True))
 report=dict(status='PASS',version='0.30.1',checks=checks,negative_controls=negatives,inputs={str(B/p):sha(B/p)for p in FILES},native_game_executed=False,limits='Source integration contracts, not native scheduler/routing or visual execution.')
 (O/'retail_integration_verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Retail integration PASS: '+str(checks)+' call-site contracts; 2 negative controls rejected.')
if __name__=='__main__':main()
