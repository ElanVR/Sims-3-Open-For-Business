using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class AwningRuntimeTests{
 static int Checks;static void Check(bool ok,string s){if(!ok)throw new Exception(s);Checks++;}
 static void Near(float a,float b,string s){Check(Math.Abs(a-b)<.0001,s);}
 static Dictionary<string,AwningCell> Rect(Dictionary<string,AwningCell> before,int a,int b,int c,int d,int style,bool erase){Dictionary<string,AwningCell> after;string error;Check(AwningGrid.Change(before,a,b,c,d,0,style,0,erase,out after,out error),"change: "+error);return after;}
 static void Reset(){AwningBuilder.Stop();CommercialAwning.All.Clear();GlobalFunctions.Created=0;GlobalFunctions.FailCreateAt=-1;World.InvalidLot=World.Diagonal=false;World.Floor=0;World.Walls=0;CommercialAwning.FailAdd=false;LotManager.Money=10000;LotManager.Charges=0;LotManager.RejectCharge=false;Sims3.UI.Responder.Instance.BuildModel.Free=false;BusinessContext.Editing=true;LotManager.sActiveBuildBuyLot=new Lot{LotId=20};}
 static int Live(){int n=0;foreach(var o in CommercialAwning.All)if(!o.HasBeenDestroyed&&o.InWorld)n++;return n;}
 static void Main(){
  Reset();var empty=new Dictionary<string,AwningCell>();var a=Rect(empty,3,2,0,0,0,false);Check(a.Count==12&&empty.Count==0,"reverse drag uses inclusive tile rectangle and preserves source");Check(AwningGrid.Value(a)==240,"original glass price is 20 per cell");
  Dictionary<string,AwningCell> next;string error;Check(!AwningGrid.Change(a,0,0,3,2,0,0,0,false,out next,out error)&&a.Count==12,"overlap is an idempotent no-op");
  var b=Rect(a,4,0,4,2,0,false);Check(b.Count==15&&a.Count==12&&AwningGrid.Value(b)-AwningGrid.Value(a)==60,"extension pays only new cells");var cut=Rect(b,1,1,2,1,0,true);Check(cut.Count==13&&AwningGrid.Value(b)-AwningGrid.Value(cut)==40,"erase creates holes and refunds exact tile price");
  Check(!AwningGrid.Change(a,4,0,4,0,0,1,0,false,out next,out error),"different style touching surface rejected");Check(!AwningGrid.Change(a,0,0,0,0,0,1,0,false,out next,out error),"replacement requires erase");
  Check(AwningGrid.Change(a,5,0,5,0,0,1,0,false,out next,out error),"one tile gap accepted");Check(!AwningGrid.Change(empty,0,0,32,32,0,0,0,false,out next,out error),"oversized drag bounded");
  var max=Rect(empty,0,0,31,31,0,false);Check(max.Count==1024,"maximum bounded surface accepted");Check(!AwningGrid.Change(max,32,0,32,0,0,0,0,false,out next,out error),"growth beyond cap rejected");
  for(int style=0;style<13;style++){var one=Rect(empty,0,0,0,0,style,false);Check(AwningGrid.Value(one)==AwningCatalog.Prices[style],"every source price");for(int mask=0;mask<16;mask++)for(int diagonal=0;diagonal<16;diagonal++){AwningShape shape=AwningGrid.Shape(mask,diagonal,false);Check(shape.Turns>=0&&shape.Turns<4&&AwningCatalog.Model(style,shape.Piece)!=0,"all tile topologies have a real model");}}
  for(int mask=0;mask<16;mask++)Check(AwningGrid.TurnMask(mask,4)==mask,"quarter turns round-trip");
  Reset();Lot lot=LotManager.sActiveBuildBuyLot;var surface=Rect(empty,0,0,2,2,0,false);int money=LotManager.Money;
  string status=AwningBuilder.ShowPreview(lot,0,surface,180);Check(LotManager.Money==money&&LotManager.Charges==0,"preview never touches funds");AwningBuilder.ClearPreview();Check(Live()==0&&AwningBuilder.Read(lot,0).Count==0,"cancel leaves no world or saved cells");
  Check(AwningBuilder.Commit(lot,0,empty,surface,out error),"first commit");Check(AwningBuilder.Read(lot,0).Count==9&&LotManager.Money==money-180&&LotManager.Charges==1,"single exact charge and persistent cells");int count=Live();var old=lot.GetObjects<CommercialAwning>()[0];
  status=AwningBuilder.ShowPreview(lot,0,Rect(surface,3,0,3,2,0,false),60);Check(LotManager.Money==money-180,"extension preview free");AwningBuilder.ClearPreview();Check(Live()==count&&!old.HasBeenDestroyed&&old.Opacity==1,"preview preserves original instances and restores opacity");
  var extension=Rect(surface,3,0,3,2,0,false);Check(AwningBuilder.Commit(lot,0,surface,extension,out error),"extension commit");Check(LotManager.Money==money-240,"extension charged only delta");
  AwningBuilder.History(false);Check(AwningBuilder.Read(lot,0).Count==9&&LotManager.Money==money-180,"undo refunds edit");AwningBuilder.History(true);Check(AwningBuilder.Read(lot,0).Count==12&&LotManager.Money==money-240,"redo restores cost");
  AwningBuilder.NativeEdit(null,EventArgs.Empty);Check(!AwningBuilder.CanUndo&&!AwningBuilder.CanRedo,"native edit invalidates private history rather than crossing native undo");
  var erased=Rect(extension,0,0,3,2,0,true);Check(AwningBuilder.Commit(lot,0,extension,erased,out error)&&Live()==0&&LotManager.Money==money,"deleting whole surface removes supports and refunds");
  Reset();lot=LotManager.sActiveBuildBuyLot;LotManager.Money=10;Check(!AwningBuilder.Commit(lot,0,empty,surface,out error)&&Live()==0&&LotManager.Money==10,"insufficient funds leave world unchanged");
  Reset();lot=LotManager.sActiveBuildBuyLot;LotManager.RejectCharge=true;Check(!AwningBuilder.Commit(lot,0,empty,surface,out error)&&Live()==0&&LotManager.Money==10000,"native fund rejection rolls back staged world");
  Reset();lot=LotManager.sActiveBuildBuyLot;Check(AwningBuilder.Commit(lot,0,empty,surface,out error),"rollback setup");int initial=Live();int funds=LotManager.Money;GlobalFunctions.FailCreateAt=GlobalFunctions.Created+2;bool failed=false;try{AwningBuilder.Commit(lot,0,surface,extension,out error);}catch(InvalidOperationException){failed=true;}Check(failed&&Live()==initial&&LotManager.Money==funds&&AwningBuilder.Read(lot,0).Count==9,"creation failure destroys staging and preserves old world");
  GlobalFunctions.FailCreateAt=-1;CommercialAwning.FailAdd=true;Check(!AwningBuilder.Commit(lot,0,surface,extension,out error)&&Live()==initial&&LotManager.Money==funds&&AwningBuilder.Read(lot,0).Count==9,"native add failure restores removed instances before charging");
  World.InvalidLot=true;Check(!AwningBuilder.Commit(lot,0,surface,extension,out error)&&LotManager.Money==funds,"lot bounds validated before mutation");World.InvalidLot=false;World.Floor=1;Check(!AwningBuilder.Commit(lot,0,surface,extension,out error),"nonlevel floor rejected");World.Floor=0;World.Diagonal=true;Check(!AwningBuilder.Commit(lot,0,surface,extension,out error),"diagonal wall rejected");World.Diagonal=false;
  Reset();lot=LotManager.sActiveBuildBuyLot;Sims3.UI.Responder.Instance.BuildModel.Free=true;LotManager.Money=0;Check(AwningBuilder.Commit(lot,0,empty,surface,out error)&&LotManager.Money==0&&LotManager.Charges==0,"Edit Town no-charge does not require an active household");
  var root=lot.GetObjects<CommercialAwning>()[0];root.ToolPreview=true;AwningBuilder.Recover();Check(root.HasBeenDestroyed,"saved preview recovers as temporary instead of permanent surface");
  Reset();lot=LotManager.sActiveBuildBuyLot;lot.WorldToLotTransform=new Matrix44{Turn=1,pos=new Matrix44.Position4{V3=new Vector3(20,0,30)}};Vector3 p=AwningBuilder.Position(lot,4.5f,7.5f,2);Vector3 local=AwningBuilder.Local(lot,p);Near(local.x,4.5f,"rotated lot X grid");Near(local.z,7.5f,"rotated lot Z grid");Near(p.y,2,"foundation floor height retained");
  WallReflow();
  OrientationRecovery();
  Console.WriteLine("PASS "+Checks+" awning assertions; production grid and builder, simulated native boundary; game not executed");
 }
 static void WallReflow(){
  for(int direction=0;direction<4;direction++){
   Reset();Lot lot=LotManager.sActiveBuildBuyLot;var empty=new Dictionary<string,AwningCell>();var one=Rect(empty,4,5,4,5,7,false);string error;
   Check(AwningBuilder.Commit(lot,0,empty,one,out error),"wall reflow setup");int money=LotManager.Money,charges=LotManager.Charges;
   var old=lot.GetObjects<CommercialAwning>()[0];World.Walls=1<<direction;AwningBuilder.NativeEdit(null,EventArgs.Empty);
   Check(AwningBuilder.NeedsReconcile,"native edits schedule awning reconciliation");AwningBuilder.Reconcile(lot);
   CommercialAwning root=null;foreach(var obj in lot.GetObjects<CommercialAwning>())if(obj.TileRoot)root=obj;
   Check(root!=null&&root.ToolModel==AwningCatalog.Model(7,"HCap")&&old.HasBeenDestroyed,"adding wall replaces isolated mesh with mounted cap");
   Check(AwningBuilder.Read(lot,0).Count==1&&LotManager.Money==money&&LotManager.Charges==charges,"wall changes never sell/refund/recharge cells");
   ulong id=root.ObjectId.Id;AwningBuilder.Reconcile(lot);Check(!root.HasBeenDestroyed&&root.ObjectId.Id==id,"reconciliation is idempotent and preserves correct instances");
   World.Walls=0;CommercialAwning.FailAdd=true;AwningBuilder.Reconcile(lot);Check(!root.HasBeenDestroyed&&root.InWorld&&LotManager.Money==money,"native reflow failure restores original world and funds");
   AwningBuilder.Reconcile(lot);foreach(var obj in lot.GetObjects<CommercialAwning>())if(obj.TileRoot)root=obj;
   Check(root.ToolModel==AwningCatalog.Model(7,"Isolated")&&LotManager.Money==money,"removing wall restores free-standing cap and supports without charge");
  }
 }
 static void OrientationRecovery(){
  string[] pieces={"QCross","QExt","QT","QCap","HCross","HExt","HT","HCap","HCorner","Tile","Pole","HCapPole","Isolated"};
  string[] turned={"HCap","HCapPole","QCap","HCorner","QExt","HT","QT"};
  for(int style=0;style<13;style++)foreach(string piece in pieces){
   Reset();Lot lot=LotManager.sActiveBuildBuyLot;bool flip=Array.IndexOf(turned,piece)>=0;
   var obj=new CommercialAwning{ToolMade=true,TileRoot=piece!="Pole",InWorld=true,Style=style,ToolModel=AwningCatalog.Model(style,piece),Lot=lot,ObjectId=new ObjectGuid(99),TileX=7,TileZ=4,Price=123,BaseHeight=2,Position=new Vector3(8,2,9),Forward=new Vector3(.6f,0,.8f)};CommercialAwning.All.Add(obj);
   ulong model=obj.ToolModel;AwningBuilder.Recover();
   Check(obj.ToolOrientationVersion==1,"legacy orientation marked once for "+piece);
   Near(obj.Forward.x,flip?-.6f:.6f,"legacy native X for "+piece);Near(obj.Forward.z,flip?-.8f:.8f,"legacy native Z for "+piece);
   Check(obj.ObjectId.Id==99&&obj.ToolModel==model&&obj.TileX==7&&obj.TileZ==4&&obj.Price==123&&obj.Position.x==8&&obj.Position.y==2&&obj.Position.z==9,"migration preserves IDs/models/cells/prices/position");
   Vector3 forward=obj.Forward;AwningBuilder.Recover();Near(obj.Forward.x,forward.x,"repeat recovery X is idempotent");Near(obj.Forward.z,forward.z,"repeat recovery Z is idempotent");
   Check(LotManager.Money==10000&&LotManager.Charges==0&&CommercialAwning.All.Count==1&&!obj.HasBeenDestroyed,"migration creates no objects and takes no funds");
  }
  Reset();Lot active=LotManager.sActiveBuildBuyLot;var empty=new Dictionary<string,AwningCell>();var next=Rect(empty,0,0,2,2,0,false);string error;
  Check(AwningBuilder.Commit(active,0,empty,next,out error),"new native-facing placement for migration test");
  var forwards=new Dictionary<CommercialAwning,Vector3>();foreach(var obj in active.GetObjects<CommercialAwning>()){Check(obj.ToolOrientationVersion==1,"new pieces start with current orientation version");forwards.Add(obj,obj.Forward);}
  int charges=LotManager.Charges;AwningBuilder.Recover();foreach(var pair in forwards){Near(pair.Key.Forward.x,pair.Value.x,"new X stays unchanged");Near(pair.Key.Forward.z,pair.Value.z,"new Z stays unchanged");}Check(LotManager.Charges==charges,"recovering new pieces does not charge");
  Reset();var independent=new CommercialAwning{ToolMade=false,TileRoot=true,InWorld=true,Style=0,ToolModel=AwningCatalog.Model(0,"HCap"),Forward=new Vector3(0,0,1)};CommercialAwning.All.Add(independent);AwningBuilder.Recover();Check(independent.Forward.z==1&&independent.ToolOrientationVersion==0,"legacy independent buy object is not migrated");
  var support=new CommercialAwning{ToolMade=true,TileRoot=false,InWorld=true,Style=0,ToolModel=AwningCatalog.Model(0,"HCap"),Forward=new Vector3(0,0,1)};CommercialAwning.All.Add(support);AwningBuilder.Recover();Check(support.Forward.z==1&&support.ToolOrientationVersion==1,"support position/orientation remains unchanged");
  var streaming=new CommercialAwning{ToolMade=true,TileRoot=true,InWorld=false,Style=0,ToolModel=AwningCatalog.Model(0,"HCap"),Forward=new Vector3(0,0,1)};AwningBuilder.RecoverOrientation(streaming);Check(streaming.Forward.z==-1&&streaming.ToolOrientationVersion==1,"startup migrates a streamed legacy piece before global in-world query");AwningBuilder.RecoverOrientation(streaming);Check(streaming.Forward.z==-1,"startup and global recovery cannot double rotate");
 }
}
