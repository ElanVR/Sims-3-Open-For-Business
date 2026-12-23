"""Incremental rendering and save recovery for the private build tool."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(relative,old,new):
 p=B/relative;s=p.read_text(encoding='utf8');assert old in s,(relative,old[:70]);p.open('wb').write(s.replace(old,new).encode('utf8'))
def main():
 edit('modules/shared/object_adapters/CommercialObjects.cs','[Persistable(false)]public bool ToolPreview;','public bool ToolPreview;')
 edit('modules/shared/object_adapters/CommercialObjects.cs','public void RefreshToolModel(){','public override bool HandToolAllowUserPickup(){return !ToolMade&&base.HandToolAllowUserPickup();}\n  public override bool CanBeSold(){return !ToolMade&&base.CanBeSold();}\n  public void RefreshToolModel(){')
 edit('modules/core/lifecycle/Bootstrap.cs','CatalogDiagnostics.Trace();BusinessCatalogCollection.Start();','AwningBuilder.Recover();CatalogDiagnostics.Trace();BusinessCatalogCollection.Start();')
 edit('ui/awning_tool/scripts/AwningToolUI.cs','if(Active)Close();else Open();','if(Active)Close();else BusinessBuildTools.Defer(Open);')
 edit('modules/core/build_buy/AwningBuilder.cs','public static Dictionary<string,AwningCell> Read(','''public static void Recover()
  {foreach(CommercialAwning obj in Sims3.Gameplay.Queries.GetObjects<CommercialAwning>())if(obj.ToolMade&&!obj.HasBeenDestroyed){if(obj.ToolPreview)obj.Destroy();else if(obj.InWorld){World.ObjectSetOpacity(obj.ObjectId,1,0);World.ObjectSetColorTint(obj.ObjectId,1,1,1,0);}}}
  private static Dictionary<string,bool> Affected(Dictionary<string,AwningCell> before,Dictionary<string,AwningCell> next)
  {
   Dictionary<string,bool> keys=new Dictionary<string,bool>();Dictionary<string,AwningCell> all=AwningGrid.Copy(before);foreach(AwningCell c in next.Values)all[c.Key]=c;
   foreach(AwningCell c in all.Values){AwningCell a,b;bool old=before.TryGetValue(c.Key,out a),now=next.TryGetValue(c.Key,out b);
    if(old==now&&old&&a.Style==b.Style&&Math.Abs(a.Height-b.Height)<.001f)continue;
    for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++)keys[AwningGrid.Key(c.X+x,c.Z+z)]=true;
   }return keys;
  }
  public static Dictionary<string,AwningCell> Read(''')
 edit('modules/core/build_buy/AwningBuilder.cs','World.ObjectSetOpacity(obj.ObjectId,1,0);Hidden.Clear();','{World.ObjectSetOpacity(obj.ObjectId,1,0);World.ObjectSetColorTint(obj.ObjectId,1,1,1,0);}Hidden.Clear();')
 edit('modules/core/build_buy/AwningBuilder.cs','Make(Lot lot,Dictionary<string,AwningCell> cells,bool preview)','Make(Lot lot,Dictionary<string,AwningCell> cells,bool preview,Dictionary<string,bool> affected)')
 edit('modules/core/build_buy/AwningBuilder.cs','foreach(AwningCell c in cells.Values){int walls=','foreach(AwningCell c in cells.Values){if(!affected.ContainsKey(c.Key))continue;int walls=')
 edit('modules/core/build_buy/AwningBuilder.cs','try{Preview.AddRange(Make(lot,next,true));','Dictionary<string,AwningCell> before=Read(lot,level);Dictionary<string,bool> affected=Affected(before,next);\n   try{Preview.AddRange(Make(lot,next,true,affected));')
 edit('modules/core/build_buy/AwningBuilder.cs','foreach(CommercialAwning old in Parts(lot,level)){Hidden.Add(old);World.ObjectSetOpacity(old.ObjectId,0,0);}','foreach(CommercialAwning old in Parts(lot,level)){string key=AwningGrid.Key(old.TileX,old.TileZ);if(!affected.ContainsKey(key))continue;Hidden.Add(old);bool removed=!next.ContainsKey(key);World.ObjectSetOpacity(old.ObjectId,removed?.4f:0,0);if(removed)World.ObjectSetColorTint(old.ObjectId,1,.2f,.2f,0);}')
 edit('modules/core/build_buy/AwningBuilder.cs','List<CommercialAwning> made=Make(lot,next,false),old=Parts(lot,level);bool charged=false;','Dictionary<string,bool> affected=Affected(Read(lot,level),next);List<CommercialAwning> made=Make(lot,next,false,affected),old=Parts(lot,level);old.RemoveAll(delegate(CommercialAwning obj){return !affected.ContainsKey(AwningGrid.Key(obj.TileX,obj.TileZ));});bool charged=false;')
 edit('modules/core/build_buy/AwningBuilder.cs','foreach(CommercialAwning obj in old)obj.Destroy();World.MarkLotWorthDirty(lot.LotId);return true;','foreach(CommercialAwning obj in old)try{obj.Destroy();}catch(Exception ex){Bootstrap.Error("Awning.RetireReplacedPiece",ex);}World.MarkLotWorthDirty(lot.LotId);return true;')
 print('Incremental tool rendering and save recovery applied')
if __name__=='__main__':main()
