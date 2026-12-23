"""One-time completion edits for customer recovery and transaction regression cases."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(file,old,new):
 p=B/file;t=p.read_text(encoding='utf8');assert old in t,(file,old[:60]);p.write_text(t.replace(old,new),encoding='utf8')
edit('src/BusinessSession.cs','sim.RemoveRole(this);','while(sim.Autonomy.SituationComponent.Situations.Contains(this))sim.RemoveRole(this);')
edit('src/BusinessSession.cs','if(e.Job==StaffJob.Clean||e.Job==StaffJob.Manager)Crafting.RequestClean(sim,Business);','if((e.Job==StaffJob.Clean||e.Job==StaffJob.Manager)&&!CustomerBasket.RequestCleanup(sim,Business))Crafting.RequestClean(sim,Business);')
edit('src/Crafting.cs','if(!b.Open||BusinessSession.HasPendingInteraction(sim)||sim.LotCurrent!=Registry.Lot(b))return false;\n            foreach(GameObject obj in sim.LotCurrent.GetObjects<GameObject>())','if((!b.Open&&!b.StaffOnDuty)||BusinessSession.HasPendingInteraction(sim)||sim.LotCurrent!=Registry.Lot(b))return false;\n            foreach(GameObject obj in sim.LotCurrent.GetObjects<GameObject>())')
edit('src/Market.cs','obj is RestockSign||obj is Sim','obj is RestockSign||obj is CustomerBag||obj is Sim')
edit('src/CustomerBasket.cs','if(visit==null||visit.Completed||visit.BasketCount==0)return;Sim sim=visit.Sim;','if(visit==null||visit.Completed||visit.BasketCount==0)return;if(visit.BasketItems==null||visit.BasketItems.Count==0){RemoveCarry(visit);return;}Sim sim=visit.Sim;')
edit('tests/CustomerRuntimeTests.cs','VisitData paid=Visit(b,lot);','session.RecoverOnLoad();Check(v.Sim.AssignedRoles==1&&v.Sim.Autonomy.SituationComponent.Situations.Count==1,"repeated load recovery never duplicates native situation roles");\n  VisitData paid=Visit(b,lot);')
edit('tests/RetailFlowTests.cs','Console.WriteLine(checks+" retail flow assertions passed', '''buyer.FamilyFunds=1000;VisitData many=new VisitData{Business=business,Sim=shopper};Market.CurrentVisit=many;List<GameObject> originals=new List<GameObject>();
  for(int n=0;n<10;n++){StockData unit=new StockData{Display=new GameObject{InWorld=true,LotCurrent=World.Lot},Template=new GameObject(),Price=2,Value=2,Name="Articulo"+n};Registry.Data.Stock.Add(unit);originals.Add(unit.Display);Check(Market.TakeForBasket(many,unit),"basket supports product "+n+" without old three-item ceiling");}
  shopper.Inventory.MoveAttempts=0;shopper.Inventory.FailOnAttempt=3;buyer.SharedFamilyInventory.Inventory.FailMove=true;Check(!Market.Sell(many,worker)&&buyer.FamilyFunds==1000&&!many.Receipt.Completed,"third-item transfer failure rolls back entire transaction");
  foreach(GameObject item in originals)Check(Inventory.ParentInventory(item)==null&&!item.HasBeenDestroyed,"partial transfer retains every original in escrow");
  shopper.Inventory.FailOnAttempt=0;buyer.SharedFamilyInventory.Inventory.FailMove=false;Check(Market.Sell(many,worker)&&buyer.FamilyFunds==980,"retry transfers ten goods for one total charge");
  foreach(GameObject item in originals)Check(shopper.Inventory.Contains(item),"all basket originals reach buyer inventory");Check(!Market.Sell(many,worker)&&buyer.FamilyFunds==980,"large basket still settles exactly once");
  Console.WriteLine(checks+" retail flow assertions passed''')
edit('tests/RetailFlowTests.cs','public bool FailMove;public List<GameObject>','public bool FailMove;public int MoveAttempts,FailOnAttempt;public List<GameObject>')
edit('tests/RetailFlowTests.cs','public bool TryToMove(GameObject o){if(FailMove)return false;','public bool TryToMove(GameObject o){MoveAttempts++;if(FailMove||(FailOnAttempt>0&&MoveAttempts==FailOnAttempt))return false;')
edit('tests/RegisterRoutingTests.cs','Console.WriteLine(checks+" register approach assertions passed','''cashier.LotCurrent=lot;shopper=new Sim();shopper.Plans.Enqueue(false);shopper.Plans.Enqueue(true);Check(RegisterRouting.RouteQueuedCustomer(shopper,r,3,cashier.Position),"line bends around an obstructed straight queue");Check(shopper.Executed==1&&shopper.Created.Count==2,"only successful curved plan executes");
  Vector3 left=RegisterRouting.QueuePoint(center,new Vector3(0,0,-1),3,1),right=RegisterRouting.QueuePoint(center,new Vector3(0,0,-1),3,2);Check(Near(left.x-center.x,center.x-right.x)&&Near(left.z,right.z)&&Near(left.y,center.y),"left and right fallback lines preserve FIFO spacing and floor height");
  shopper=new Sim();shopper.Plans.Enqueue(false);Check(!RegisterRouting.RouteQueuedCustomer(shopper,r,0,cashier.Position)&&shopper.Created.Count==1,"front of queue does not bend away from payment position");
  Console.WriteLine(checks+" register approach assertions passed''')
edit('tests/MetadataChecks.cs','"VisitData","WorkerHold","BusinessSession"','"VisitData","WorkerHold","BusinessSession","CustomerBrain","SalesHistory","CustomerProduct"')
edit('tests/MetadataChecks.cs','Type register=mod.GetType(','''Type bag=mod.GetType("Sims3.Gameplay.Objects.ElanvrBusiness.CustomerBag",true);Check(Attribute(bag,"Sims3.SimIFace.PersistableAttribute"),"abandoned shopping bag persists");Check(bag.GetInterface("Sims3.Gameplay.ICarryable")!=null||bag.GetInterface("Sims3.Gameplay.Interfaces.ICarryable")!=null||bag.GetInterface("Sims3.Gameplay.Abstracts.ICarryable")!=null,"bag implements native carry contract");Check(bag.GetField("Items")!=null,"unpaid escrow belongs to persisted physical bag");
        Type register=mod.GetType(''')
print('Recovery and verification edits applied')
