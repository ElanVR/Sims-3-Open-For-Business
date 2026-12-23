using System;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class AwningWallRulesTests0308
{
 static int Checks;static void Check(bool ok,string s){Checks++;if(!ok)throw new Exception(s);}
 static void Reset(){AwningBuilder.Stop();CommercialAwning.All.Clear();GlobalFunctions.Created=0;World.InvalidLot=World.Diagonal=false;World.Floor=0;World.Walls=0;World.WallMaskAt=null;CommercialAwning.FailAdd=false;LotManager.Money=100000;LotManager.Charges=0;LotManager.RejectCharge=false;Sims3.UI.Responder.Instance.BuildModel.Free=false;BusinessContext.Editing=true;LotManager.sActiveBuildBuyLot=new Lot{LotId=20};}
 static Dictionary<string,AwningCell> Rect(int style,int width,int depth){var r=new Dictionary<string,AwningCell>();for(int x=0;x<width;x++)for(int z=0;z<depth;z++){var c=new AwningCell{X=x,Z=z,Style=style};r.Add(c.Key,c);}return r;}
 static void Build(Dictionary<string,AwningCell> r){string error;Check(AwningBuilder.Commit(LotManager.sActiveBuildBuyLot,0,new Dictionary<string,AwningCell>(),r,out error),"build "+error);}
 static int Posts(){int n=0;foreach(var o in LotManager.sActiveBuildBuyLot.GetObjects<CommercialAwning>())if(!o.TileRoot)n++;return n;}
 static int Main(){try{Run();return 0;}catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
 static void Run(){for(int style=0;style<13;style++){
  for(int side=0;side<4;side++)foreach(int length in new[]{1,2,7}){
   Reset();World.Walls=1<<side;var cells=Rect(style,side%2==0?length:1,side%2==0?1:length);Build(cells);Check(Posts()==0,"wall-mounted strip must not add loose posts");foreach(var obj in LotManager.sActiveBuildBuyLot.GetObjects<CommercialAwning>())Check(obj.VisibilityBound,"placed roof and supports registered for visibility");
   int money=LotManager.Money,charges=LotManager.Charges;var roots=LotManager.sActiveBuildBuyLot.GetObjects<CommercialAwning>();foreach(var o in roots)o.ToolSupportVersion=1;
   var stale=new CommercialAwning{ToolMade=true,TileRoot=false,ToolSupportVersion=1,Style=style,ToolModel=AwningCatalog.Model(style,"Pole"),Lot=LotManager.sActiveBuildBuyLot,InWorld=true};CommercialAwning.All.Add(stale);
   AwningBuilder.Reconcile(LotManager.sActiveBuildBuyLot);Check(stale.HasBeenDestroyed&&Posts()==0,"previous-version supports removed without changing the roof shape");
   Check(LotManager.Money==money&&LotManager.Charges==charges&&AwningBuilder.Read(LotManager.sActiveBuildBuyLot,0).Count==cells.Count,"wall repair preserves funds and occupancy");
   roots=LotManager.sActiveBuildBuyLot.GetObjects<CommercialAwning>();AwningBuilder.Reconcile(LotManager.sActiveBuildBuyLot);foreach(var o in roots)Check(!o.HasBeenDestroyed,"wall repair idempotent");
  }
  Reset();Build(Rect(style,1,1));Check(Posts()==4,"freestanding isolated canopy keeps supports");
  Reset();Build(Rect(style,3,3));Check(Posts()==4,"free rectangle keeps only corner posts");
  Reset();Build(Rect(style,1,4));Check(Posts()==0,"narrow strip does not duplicate supports already in HCapPole");int ends=0;foreach(var o in LotManager.sActiveBuildBuyLot.GetObjects<CommercialAwning>())if(o.ToolModel==AwningCatalog.Model(style,"HCapPole"))ends++;Check(ends==2,"both freestanding ends retain original supported cap models");
  Reset();World.WallMaskAt=delegate(Vector3 p){return p.z<1?4:0;};Build(Rect(style,3,3));Check(Posts()==2,"extension away from wall keeps its unsupported outer corner posts");foreach(var o in LotManager.sActiveBuildBuyLot.GetObjects<CommercialAwning>())if(!o.TileRoot)Check(o.TileZ==2,"wall-side corners omit loose posts");
 }
 Reset();World.Walls=4;var c1=Rect(2,1,1);Build(c1);var before=LotManager.sActiveBuildBuyLot.GetObjects<CommercialAwning>();foreach(var o in before)o.ToolSupportVersion=1;CommercialAwning.FailAdd=true;AwningBuilder.Reconcile(LotManager.sActiveBuildBuyLot);foreach(var o in before)Check(o.InWorld&&!o.HasBeenDestroyed&&o.ToolSupportVersion==1,"repair rollback preserves saved old objects");
 Console.WriteLine("PASS "+Checks+" wall support rules, four orientations, 13 styles, migration and rollback checks; native game not executed");}
}
