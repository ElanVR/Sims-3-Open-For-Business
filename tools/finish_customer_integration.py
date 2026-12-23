from pathlib import Path
B=Path(__file__).resolve().parents[1]/'src'
def edit(file,pairs):
 p=B/file;t=p.read_text(encoding='utf8')
 for old,new in pairs:
  if old not in t:raise ValueError(file+': missing '+old[:100])
  t=t.replace(old,new)
 p.write_text(t,encoding='utf8')
edit('BusinessSocial.cs',[
 ('if(Action==Mode.Discount)return badge>=1&&v.DiscountPercent==0;','if(Action==Mode.Discount)return badge>=1&&v.Stock!=null&&CustomerBehaviour.Brain(v).BargainPrice==0;'),
 ('if(Action==Mode.HardSell)return badge>=2&&v.SalesAttempts<3;','if(Action==Mode.HardSell)return badge>=2&&v.Stock!=null;'),
 ('if(Action==Mode.Dazzle)return badge>=3&&v.SalesAttempts<3;','if(Action==Mode.Dazzle)return badge>=3&&v.Stock!=null;'),
 ('return v.SalesAttempts<3;','return v.Phase==VisitPhase.Browsing&&v.Stock!=null;'),
 ('Math.Round(v.Desire*100)','Math.Round(Math.Max(0,CustomerBehaviour.Brain(v).Interest))'),
 ('double probability=BusinessRules.PurchaseChance(candidate.Stock==null?b.PricePercent:candidate.Stock.PricePercent,b.Customer(candidate.SimId).Stars,talents.Badge(BadgeKind.Sales),talents.Perks[(int)PerkTrack.Perception],talents.Perks[(int)PerkTrack.Connections],b.ReviewScore)+candidate.Desire;','double probability=Math.Max(0,CustomerBehaviour.Brain(candidate).Interest)/99.0;'),
 ('Probabilidad orientativa: ','Interés de compra: '),
 ])
p=B/'BusinessSocial.cs';t=p.read_text();start=t.index('                if(v.SalesAttempts>=3)return true;');end=t.index('                return true;',start)
t=t[:start]+'''                CustomerAttention.Apply(Actor,Target,v,def.Action);
'''+t[end:];p.write_text(t,encoding='utf8')
edit('BusinessSession.cs',[
 ('if(sim==null||sim.HasBeenDestroyed||v.Phase==VisitPhase.Leaving){Remove(v,false);continue;}','if(sim==null||sim.HasBeenDestroyed||v.Phase==VisitPhase.Leaving){Remove(v,false);continue;}\n                CustomerIndicators.Refresh(v);'),
 ('CustomerBasket.RemoveCarry(v);Market.ReturnBasket(v);','CustomerIndicators.Hide(v);CustomerBasket.RemoveCarry(v);Market.ReturnBasket(v);'),
 ('if(e.Job==StaffJob.Clean)Crafting.RequestClean(sim,Business);','if(e.Job==StaffJob.Clean&&!CustomerBasket.RequestCleanup(sim,Business))Crafting.RequestClean(sim,Business);'),
 ])
edit('Interactions.cs',[
 ('brain.BrowseCycles++;brain.BrowseMinutes++;CustomerBehaviour.Interest(visit,stock,true);','brain.BrowseCycles++;brain.BrowseMinutes++;CustomerBehaviour.Interest(visit,stock,true);CustomerIndicators.Refresh(visit);'),
 ('finally{if(visit!=null&&!decided&&visit.Stock!=null&&!visit.Stock.Available){visit.Stock=null;CustomerBehaviour.Brain(visit).Interest=-1;} }','finally{if(visit!=null){CustomerIndicators.Hide(visit);if(!decided&&visit.Stock!=null&&!visit.Stock.Available){visit.Stock=null;CustomerBehaviour.Brain(visit).Interest=-1;}} }'),
 ('if(IsMaster){\n                if(!TryGetRegister(Target))return false;','if(IsMaster){\n                CustomerBasket.RemoveCarry(CurrentVisit);\n                if(!TryGetRegister(Target))return false;'),
 ('else visit.NextAction=Bootstrap.Now+5;}}','else{visit.NextAction=Bootstrap.Now+5;if(Bootstrap.Ready)CustomerBasket.EnsureCarry(visit);}}}'),
 ])
edit('Bootstrap.cs',[
 ('SaleTool.Stop();EmployeeMarkers.Stop();BusinessHud.Stop();Generation++;Ready=false;','SaleTool.Stop();EmployeeMarkers.Stop();CustomerIndicators.Stop();BusinessHud.Stop();Generation++;Ready=false;'),
 ('0.8.0','0.9.0')
 ])
print('Customer integration applied')
