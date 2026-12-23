using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;
class DebugLotTests0291{
 static int checks;
 static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
 static void Reset(){Queries.Objects.Clear();Queries.Read.Clear();OFBDebug.Entries.Clear();SnapshotBoundary.Calls.Clear();SnapshotBoundary.FaultSource=null;SnapshotBoundary.FaultLot=0;SnapshotBoundary.Mutations=SnapshotBoundary.InteractionsStarted=0;Registry.Data=new SaveData();Registry.Lots.Clear();Market.Sessions.Clear();Sim.ActiveActor=null;OFBDebug.Enabled=Bootstrap.Ready=true;Bootstrap.Now=100;OFBDebugSnapshot.Reset();}
 static int Count(string value){int count=0;foreach(string call in SnapshotBoundary.Calls)if(call==value)count++;return count;}
 static void All(Lot lot,int count,string label){foreach(string kind in new[]{"checkout","restaurant","clothing"})Check(Count(kind+":"+lot.LotId)==count,label+" "+kind);}
 static void Standalone(){
  Reset();Lot active=new Lot{LotId=1},rackLot=new Lot{LotId=2},boothLot=new Lot{LotId=3},chairLot=new Lot{LotId=4};Sim.ActiveActor=new Sim{LotCurrent=active};ClothingRack rack=new ClothingRack{LotCurrent=rackLot};FittingBooth booth=new FittingBooth{LotCurrent=boothLot};SalonChair chair=new SalonChair{LotCurrent=chairLot};Queries.Set(rack);Queries.Set(booth);Queries.Set(chair);
  OFBDebugSnapshot.Capture(true);Check(Registry.Data.Businesses.Count==0,"standalone diagnostics do not register businesses");All(active,1,"active lot without business");All(rackLot,1,"rack lot without business");All(boothLot,1,"booth lot without business");All(chairLot,1,"salon lot without business");Check(SnapshotBoundary.Calls.Count==12,"three subsystems capture each unique lot");
  Check(!rack.HasBeenDestroyed&&!booth.HasBeenDestroyed&&!chair.HasBeenDestroyed&&rack.LotCurrent==rackLot&&booth.LotCurrent==boothLot&&chair.LotCurrent==chairLot,"objects unchanged by observation");Check(Registry.Data.Stock.Count==0&&Market.Sessions.Count==0&&SnapshotBoundary.Mutations==0&&SnapshotBoundary.InteractionsStarted==0,"no business transactions or interaction started by observation");
 }
 static void Deduplication(){
  Reset();Lot businessLot=new Lot{LotId=10};BusinessData business=new BusinessData{LotId=10,World=1};Registry.Data.Businesses.Add(business);Registry.Lots[business]=businessLot;Sim.ActiveActor=new Sim{LotCurrent=businessLot};Queries.Set(new ClothingRack{LotCurrent=businessLot},new ClothingRack{LotCurrent=businessLot});Queries.Set(new FittingBooth{LotCurrent=businessLot});Queries.Set(new SalonChair{LotCurrent=businessLot});
  OFBDebugSnapshot.Capture(true);All(businessLot,1,"registered lot captured once despite active/rack/booth/chair overlap");Check(SnapshotBoundary.Calls.Count==3,"dedup is shared with registered business pass");
  Reset();Lot shared=new Lot{LotId=11};Queries.Set(new ClothingRack{LotCurrent=shared},new ClothingRack{LotCurrent=shared});Queries.Set(new FittingBooth{LotCurrent=shared});Queries.Set(new SalonChair{LotCurrent=shared},new SalonChair{LotCurrent=shared});OFBDebugSnapshot.Capture(true);All(shared,1,"standalone duplicate kinds share one capture");
 }
 static void InvalidObjects(){
  Reset();Lot ignored=new Lot{LotId=21},valid=new Lot{LotId=22};Queries.Set<ClothingRack>(null,new ClothingRack{LotCurrent=ignored,HasBeenDestroyed=true},new ClothingRack{LotCurrent=null},new ClothingRack{LotCurrent=valid});Queries.Set<FittingBooth>(null,new FittingBooth{LotCurrent=ignored,HasBeenDestroyed=true},new FittingBooth{LotCurrent=null});Queries.Set<SalonChair>(null,new SalonChair{LotCurrent=ignored,HasBeenDestroyed=true},new SalonChair{LotCurrent=null});OFBDebugSnapshot.Capture(true);All(ignored,0,"null and destroyed fixture lots excluded");All(valid,1,"valid fixture survives invalid peers");Check(SnapshotBoundary.Calls.Count==3,"invalid fixtures add no snapshots");
 }
 static void FaultIsolation(){
  Reset();Lot broken=new Lot{LotId=31},healthy=new Lot{LotId=32};Queries.Set(new ClothingRack{LotCurrent=broken},new ClothingRack{LotCurrent=healthy});Queries.Set(new SalonChair{LotCurrent=broken});SnapshotBoundary.FaultSource="checkout";SnapshotBoundary.FaultLot=31;OFBDebugSnapshot.Capture(true);Check(Count("checkout:31")==1,"failed lot not retried through another fixture kind");All(healthy,1,"one snapshot failure does not block next lot");Check(OFBDebug.Entries.Exists(delegate(string text){return text.IndexOf("LOT_SNAPSHOT_ERROR:lot=31")>=0&&text.IndexOf("snapshot fault")>=0;}),"snapshot failure logged with lot identity");
 }
 static void FullAndDisabled(){
  Reset();Lot lot=new Lot{LotId=41};Queries.Set(new ClothingRack{LotCurrent=lot});OFBDebug.Enabled=false;OFBDebugSnapshot.Capture(true);All(lot,0,"off prevents fixture scans");Check(Queries.Read.Count==0,"off does not query world");OFBDebug.Enabled=true;Bootstrap.Ready=false;OFBDebugSnapshot.Capture(true);Check(Queries.Read.Count==0,"unloaded world does not query world");Bootstrap.Ready=true;OFBDebugSnapshot.Capture(false);All(lot,1,"first checkpoint forces initial full capture");Bootstrap.Now=101;OFBDebugSnapshot.Capture(false);All(lot,1,"delta checkpoint avoids repeated full fixture capture");Bootstrap.Now=110;OFBDebugSnapshot.Capture(false);All(lot,2,"scheduled full checkpoint includes standalone fixtures");
 }
 static void Main(){Standalone();Deduplication();InvalidObjects();FaultIsolation();FullAndDisabled();Console.WriteLine(checks+" debug lot checks PASS (exact production Capture/helpers; explicit query/Sim/snapshot boundaries; no native game execution)");}
}
