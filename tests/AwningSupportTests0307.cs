using System;using System.Collections.Generic;using System.Globalization;using System.IO;using Elanvr.OpenForBusiness;using Sims3.Gameplay;using Sims3.Gameplay.Core;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;
class AwningSupportTests0307
{
 static int Checks;static StreamWriter Dump;static bool ExportOnly;
 static void Check(bool ok,string s){Checks++;if(!ok)throw new Exception(s);}
 static void Reset(){AwningBuilder.Stop();CommercialAwning.All.Clear();GlobalFunctions.Created=0;World.InvalidLot=World.Diagonal=false;World.Floor=0;World.Walls=0;CommercialAwning.FailAdd=false;LotManager.Money=100000;LotManager.Charges=0;LotManager.RejectCharge=false;Sims3.UI.Responder.Instance.BuildModel.Free=false;BusinessContext.Editing=true;LotManager.sActiveBuildBuyLot=new Lot{LotId=20};}
 static Dictionary<string,AwningCell> Cells(int style,params int[] xy){var r=new Dictionary<string,AwningCell>();for(int i=0;i<xy.Length;i+=2){var c=new AwningCell{X=xy[i],Z=xy[i+1],Style=style};r[c.Key]=c;}return r;}
 static void Build(int style,string expected,int walls,params int[] xy)
 {
  Reset();World.Walls=walls;var lot=LotManager.sActiveBuildBuyLot;var cells=Cells(style,xy);string error;
  Check(AwningBuilder.Commit(lot,0,new Dictionary<string,AwningCell>(),cells,out error),"commit "+expected+" "+error);
  bool seen=false;int posts=0;
  foreach(var root in lot.GetObjects<CommercialAwning>()){
   if(!root.TileRoot||root.ToolModel!=AwningCatalog.Model(style,expected))continue;seen=true;
   int turns=root.Forward.x>.5?1:root.Forward.z<-.5?2:root.Forward.x<-.5?3:0;
   foreach(var o in lot.GetObjects<CommercialAwning>())if(!o.TileRoot&&o.TileX==root.TileX&&o.TileZ==root.TileZ){
    posts++;if(!ExportOnly)Check(o.ToolSupportVersion==2&&root.ToolSupportVersion==2,"new support layout version");
    // Independent geometric verification reads these real production positions.
    Dump.WriteLine(string.Join(";",new string[]{style.ToString(),expected,turns.ToString(),(o.Position.x-root.Position.x).ToString("R",CultureInfo.InvariantCulture),(o.Position.z-root.Position.z).ToString("R",CultureInfo.InvariantCulture)}));
   }
  }
  Check(seen,"expected roof piece exists");Check(posts==(expected=="Isolated"?4:expected=="HCap"?0:expected=="QCap"?4:1),"exact free post count for "+expected);
  if(ExportOnly)return;
  // Existing geometry must be repaired at zero charge and then stay stable.
  foreach(var o in lot.GetObjects<CommercialAwning>())o.ToolSupportVersion=0;
  int funds=LotManager.Money,charges=LotManager.Charges;AwningBuilder.Recover();Check(AwningBuilder.NeedsReconcile,"loaded old support layout requests repair");
  AwningBuilder.Reconcile(lot);foreach(var o in lot.GetObjects<CommercialAwning>())Check(o.ToolSupportVersion==2,"every saved component repaired");
  Check(LotManager.Money==funds&&LotManager.Charges==charges&&AwningBuilder.Read(lot,0).Count==cells.Count,"repair keeps cells and funds");
  var roots=lot.GetObjects<CommercialAwning>();AwningBuilder.Reconcile(lot);foreach(var o in roots)Check(!o.HasBeenDestroyed,"repeat repair preserves instances");
 }
 static void Rollback()
 {
  Reset();var lot=LotManager.sActiveBuildBuyLot;var cells=Cells(2,0,0,1,0,0,1,1,1);string e;Check(AwningBuilder.Commit(lot,0,new Dictionary<string,AwningCell>(),cells,out e),"rollback setup");var before=lot.GetObjects<CommercialAwning>();foreach(var o in before)o.ToolSupportVersion=0;CommercialAwning.FailAdd=true;int funds=LotManager.Money;AwningBuilder.Reconcile(lot);foreach(var o in before)Check(o.InWorld&&!o.HasBeenDestroyed&&o.ToolSupportVersion==0,"failed repair restores old support hierarchy");Check(LotManager.Money==funds,"failed repair takes no funds");AwningBuilder.Reconcile(lot);foreach(var o in lot.GetObjects<CommercialAwning>())Check(o.ToolSupportVersion==2,"repair retries after failure");
 }
 static int Main(string[] args){try{ExportOnly=args.Length>1;using(Dump=new StreamWriter(args[0])){for(int s=0;s<13;s++){Build(s,"Isolated",0,0,0);Build(s,"HCap",4,0,0);Build(s,"QCap",0,0,0,1,0,0,1,1,1);Build(s,"HCorner",0,0,0,1,0,0,-1);}if(!ExportOnly)Rollback();}Console.WriteLine("PASS "+Checks+" support placement/recovery/rollback assertions; native game not executed");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
