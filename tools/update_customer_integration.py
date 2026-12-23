"""One-time, checked replacements of the old approximate shopping controller."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def replace(path,old,new):
 p=B/path;s=p.read_text(encoding='utf8')
 if old not in s:raise ValueError('Missing expected baseline in '+path)
 p.write_text(s.replace(old,new,1),encoding='utf8')
replace('src/BusinessSession.cs','int cap=BusinessRules.CustomerCaps[Math.Max(0,Math.Min(10,Business.Rank))];if(Customers.Count>=cap)return;',
'''int target=BusinessRules.CustomerCaps[Math.Max(0,Math.Min(10,Business.Rank))];
            int hourly=CustomerRules.HourlyCap(SimClock.HoursPassedOfDay,RandomUtil.GetInt(0,99),RandomUtil.RandomChance(50),RandomUtil.GetInt(0,99999));
            int cap=Math.Max(2,Math.Min(target,hourly));if(Customers.Count>=cap)return;''')
replace('src/BusinessSession.cs','&&sim.FamilyFunds>=Math.Max(10,Business.ServicePrice)','')
replace('src/BusinessSession.cs','if(candidates.Count==0)return;','candidates.RemoveAll(delegate(Sim candidate){return !CustomerRules.Returns(Business.Customer(candidate.SimDescription.SimDescriptionId).Stars,RandomUtil.GetInt(0,99));});\n            if(candidates.Count==0)return;')
replace('src/Market.cs','||visit.BasketCount>=3','')
replace('src/Market.cs','if(items.Count==0||items.Count>3)return false;','if(items.Count==0)return false;')
replace('src/Market.cs','customer.Purchases+=items.Count;customer.Change(50);','customer.Purchases+=items.Count;CustomerBehaviour.Bought(visit,items,trade.Price);CustomerBasket.RemoveCarry(visit);')
p=B/'src/Interactions.cs';s=p.read_text(encoding='utf8');begin=s.index('        protected override bool Run()',s.index('    public sealed class Browse:'));end=s.index('\n    // Uses the game',begin)
s=s[:begin]+'''        protected override bool Run()
        {
            VisitData visit=null;bool decided=false;
            try {
                Definition def=InteractionDefinition as Definition;StockData stock=def==null?null:def.Stock??Registry.StockFor(Target);BusinessData b=Registry.ForStock(stock);
                if(!Bootstrap.Ready||stock==null||!stock.Available||b==null||!b.Open||Registry.Owns(Actor,b))return false;
                BusinessSession session=Market.Session(b,true);visit=Actor.IsSelectable?session.AdmitPlayer(Actor):session.Admit(Actor);
                if(visit==null||session.IsReserved(stock,visit)||visit.Phase!=VisitPhase.Browsing)return false;
                CustomerBrain brain=CustomerBehaviour.Brain(visit);
                if(visit.Stock!=stock||brain.DecisionRecorded)brain.NewProduct(CustomerBehaviour.OfferedPrice(visit,stock),stock.Value);
                visit.Stock=stock;visit.Completed=false;
                if(!Actor.RouteToObjectRadius(Target,1.5f)){visit.Stock=null;brain.Interest=-1;visit.NextAction=Bootstrap.Now+5;return false;}
                if(brain.BrowseCycles==0&&Target is IViewable){InteractionInstance view=ViewObjects.Singleton.CreateInstance(Target,Actor,GetPriority(),false,true);if(!view.RunInteraction())return false;}
                StandardEntry();BeginCommodityUpdates();bool finished=false;
                try {
                    CustomerBehaviour.Interest(visit,stock,false);
                    while(Bootstrap.Ready&&b.Open&&stock.Available&&visit.Phase==VisitPhase.Browsing&&!brain.NeedsHelp&&brain.Interest<99&&!CustomerRules.BrowseFailed(brain)){
                        if(!DoTimedLoop(1,ExitReason.Default))return false;
                        brain.BrowseCycles++;brain.BrowseMinutes++;CustomerBehaviour.Interest(visit,stock,true);
                        if(brain.Interest<=0)brain.EmptyCycles++;
                    }
                    finished=Bootstrap.Ready&&b.Open&&stock.Available&&visit.Phase==VisitPhase.Browsing&&!brain.NeedsHelp;
                }finally{EndCommodityUpdates(finished);StandardExit();}
                if(!finished)return false;
                int price=CustomerBehaviour.OfferedPrice(visit,stock);
                bool buy=brain.Interest>=99;
                if(Actor.IsSelectable)buy=Sims3.UI.TwoButtonDialog.Show("¿Comprar "+stock.Name+" por §"+price+"?","Comprar","Seguir mirando");
                if(buy&&!CustomerBehaviour.Afford(visit,stock)){Bootstrap.Notify(Actor,"No tienes suficiente dinero para añadir este artículo a la compra.",true);buy=false;}
                if(buy&&!Market.TakeForBasket(visit,stock))return false;
                CustomerBehaviour.Decision(visit,stock,buy);decided=true;
                if(buy)CustomerBasket.EnsureCarry(visit);
                if(!Actor.IsSelectable&&CustomerBehaviour.WantsToLeave(visit)&&visit.BasketCount>0)session.BeginCheckout(visit);
                return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("Browse",ex);return false;}
            finally{if(visit!=null&&!decided&&visit.Stock!=null&&!visit.Stock.Available){visit.Stock=null;CustomerBehaviour.Brain(visit).Interest=-1;} }
        }
    }
''' +s[end:]
s=s.replace('&&a.FamilyFunds>=s.Price;',';')
p.write_text(s,encoding='utf8')
