from pathlib import Path
B=Path('work/ofb_port')
def edit(file,old,new):
 p=B/file;s=p.read_text(encoding='utf8');assert old in s,(file,old[:80]);p.write_text(s.replace(old,new,1),encoding='utf8')
edit('src/CustomerBehaviour.cs','BusinessRegister selected=null;int count=int.MaxValue;','CustomerBrain brain=Brain(v);\n            if(brain.RouteFailures>=10){brain.FailedRegister=brain.QueueRegister;brain.RetryRegisterAfter=Bootstrap.Now+10;brain.QueueRegister=0;brain.RouteFailures=0;}\n            List<CustomerQueueCandidate> candidates=new List<CustomerQueueCandidate>();')
edit('src/CustomerBehaviour.cs','if(length<count){count=length;selected=register;}','Sims3.Gameplay.CAS.SimDescription d=Sims3.Gameplay.CAS.SimDescription.Find(register.CashierSimId);\n                bool staffed=register.HasCashier&&d!=null&&d.CreatedSim!=null&&!d.CreatedSim.IsSleeping&&d.CreatedSim.LotCurrent==session.Lot;\n                candidates.Add(new CustomerQueueCandidate{Id=register.ObjectId.Value,Staffed=staffed,Waiting=length});')
edit('src/CustomerBehaviour.cs','CustomerBrain brain=Brain(v);BusinessRegister current=GameObject.GetObject(new ObjectGuid(brain.QueueRegister)) as BusinessRegister;\n            if(current!=null&&!current.HasBeenDestroyed&&current.LotCurrent==session.Lot&&brain.RouteFailures<10)selected=current;\n            if(selected==null)return;\n            if(brain.RouteFailures>=10){brain.RouteFailures=0;if(selected==current){brain.QueueRegister=0;brain.QueuePatience-=2;return;}}\n            brain.QueueRegister=selected.ObjectId.Value;', 'ulong chosen=CustomerQueueRules.Select(candidates,brain.QueueRegister,brain.FailedRegister,brain.RetryRegisterAfter,Bootstrap.Now);\n            BusinessRegister selected=GameObject.GetObject(new ObjectGuid(chosen)) as BusinessRegister;if(selected==null)return;\n            brain.QueueRegister=chosen;')
edit('src/CustomerBehaviour.cs','public VisitData Visit;public Definition(){}public Definition(VisitData visit){Visit=visit;}','public VisitData Visit;public int Generation;public Definition(){}public Definition(VisitData visit){Visit=visit;Generation=Bootstrap.Generation;}')
edit('src/CustomerBehaviour.cs','return Bootstrap.Ready&&Visit!=null&&!Visit.Completed&&Visit.Phase==VisitPhase.WaitingForCheckout;', 'return Bootstrap.Ready&&Generation==Bootstrap.Generation&&Visit!=null&&!Visit.Completed&&Visit.Phase==VisitPhase.WaitingForCheckout;')
edit('src/CustomerBehaviour.cs','if(session==null||!Bootstrap.Ready||visit.Pending||visit.Completed)return false;', 'if(session==null||!Bootstrap.Ready||((Definition)InteractionDefinition).Generation!=Bootstrap.Generation||visit.Pending||visit.Completed||visit.Phase!=VisitPhase.WaitingForCheckout)return false;')
edit('src/CustomerAttention.cs','brain.Interest=CustomerRules.ClampSocialInterest(brain.Interest+CustomerRules.SocialInterest(CustomerSalesRules.BuyBar(technique,accepted),CustomerBehaviour.OfferedPrice(visit,stock),occurrence));','int points=CustomerSalesRules.BuyBar(technique,accepted);if(talent.Perks[(int)PerkTrack.Perception]>=4)points+=points*30/100;\n   brain.Interest=CustomerRules.ClampSocialInterest(brain.Interest+CustomerRules.SocialInterest(points,CustomerBehaviour.OfferedPrice(visit,stock),occurrence));')
edit('src/BusinessSocial.cs','return owner&&perception>=5&&v.SalesAttempts<3;','return owner&&perception>=5&&v.Phase==VisitPhase.Browsing&&v.Stock!=null;')
edit('src/Bootstrap.cs','try { Stop(); } catch(Exception ex){Error("LoadCleanup",ex);}', 'try { Stop(true); } catch(Exception ex){Error("LoadCleanup",ex);}')
edit('src/Bootstrap.cs','private static void Stop()','private static void Stop(){Stop(false);}\n        private static void Stop(bool preserveSessions)')
edit('src/Bootstrap.cs','sListeners.Clear(); Market.Stop();','sListeners.Clear();if(!preserveSessions)Market.Stop();')
edit('src/Market.cs','BusinessSession.ReleaseAll();Sessions.Clear();\n            foreach(BusinessData b in Registry.Data.Businesses)', 'Sessions.Clear();\n            foreach(Situation situation in new List<Situation>(Situation.sAllSituations)){BusinessSession session=situation as BusinessSession;if(session==null||session.SituationExited)continue;\n                if(session.Business==null||!Registry.Data.Businesses.Contains(session.Business)||session.Business.World!=(int)GameUtils.GetCurrentWorld()||Sessions.Exists(delegate(BusinessSession other){return other.Business==session.Business;})){session.Exit();continue;}\n                session.RecoverOnLoad();Sessions.Add(session);\n            }\n            foreach(BusinessData b in Registry.Data.Businesses)')
edit('src/BusinessSession.cs','public void ReleaseEmployee(ulong id){ReleaseWorker(id);}', '''public void RecoverOnLoad()
        {
            // Keep persisted escrow and motives; discard only obsolete simulator actions.
            foreach(WorkerHold hold in new List<WorkerHold>(mWorkers))ReleaseWorker(hold.SimId);
            mWorkers.Clear();
            foreach(VisitData visit in new List<VisitData>(Customers)){
                Sim sim=visit.Sim;if(sim==null||sim.HasBeenDestroyed||visit.Completed||visit.Phase==VisitPhase.Leaving||Business==null||(!Business.Open&&visit.Phase!=VisitPhase.WaitingForCheckout)){Remove(visit,false);continue;}
                CancelOurInteractions(sim);visit.Pending=false;visit.NativeAction=null;visit.CashierSimId=0;visit.RegisterId=0;
                if(visit.Basket==null)visit.Basket=new List<StockData>();if(visit.BasketItems==null)visit.BasketItems=new List<BasketItem>();
                if(visit.Receipt==null)visit.Receipt=new Receipt();CustomerBrain brain=CustomerBehaviour.Brain(visit);brain.QueueNext=Bootstrap.Now+2;
                if(visit.Stock!=null&&!visit.Stock.Available){visit.Stock=null;brain.Interest=-1;brain.NeedsHelp=false;}
                visit.NextAction=Bootstrap.Now+2;
                if(visit.Held&&!sim.IsSelectable){sim.AssignRole(this);sim.Autonomy.AllowedToRunMetaAutonomy=false;}
                if(sim.LotCurrent!=Lot)visit.Phase=VisitPhase.Arriving;
            }
        }
        public void ReleaseEmployee(ulong id){ReleaseWorker(id);}''')
edit('src/BusinessSession.cs','CustomerIndicators.Refresh(v);','CustomerIndicators.Refresh(v);\n                if(v.BasketCount>0&&!v.Completed&&sim.LotCurrent==Lot&&!HasPendingInteraction(sim))CustomerBasket.EnsureCarry(v);')
# Native situation type is in Autonomy, already imported in Market.
print('Runtime queue, save and settlement fixes applied')
