using System;using System.Collections.Generic;
using Sims3.Gameplay;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Core;
using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // All object/fund changes run on the simulator, outside native UI callbacks.
 // A staged replacement is completed before touching the existing surface.
 public static class AwningBuilder
 {
  private sealed class Edit {public Dictionary<string,AwningCell> Before,After;public int Charge;public ulong Lot;public int Level;}
  private static readonly List<CommercialAwning> Preview=new List<CommercialAwning>();
  private static readonly List<CommercialAwning> Hidden=new List<CommercialAwning>();
  private static readonly List<Edit> Undo=new List<Edit>(),Redo=new List<Edit>();
  private const int NativeOrientationVersion=1;
  private const int SupportLayoutVersion=2;
  public static bool NeedsReconcile;
  private static ulong HistoryLot;private static int HistoryLevel;private static bool Replacing;
  public static bool CanUndo{get{return Undo.Count>0;}}public static bool CanRedo{get{return Redo.Count>0;}}
  public static void Recover()
  {foreach(CommercialAwning obj in Sims3.Gameplay.Queries.GetObjects<CommercialAwning>())if(obj.ToolMade&&!obj.HasBeenDestroyed){if(obj.ToolPreview)obj.Destroy();else if(obj.InWorld){RecoverOrientation(obj);if(obj.TileRoot&&obj.ToolSupportVersion<SupportLayoutVersion)NeedsReconcile=true;World.ObjectSetOpacity(obj.ObjectId,1,0);World.ObjectSetColorTint(obj.ObjectId,1,1,1,0);}}}
  internal static void RecoverOrientation(CommercialAwning obj)
  {
   if(!obj.ToolMade||obj.ToolPreview||obj.ToolOrientationVersion>=NativeOrientationVersion)return;
   if(obj.TileRoot&&obj.Style>=0&&obj.Style<AwningCatalog.Styles.Length){
    // Only these prototypes changed their native connection frame.
    // Keep saved IDs, models, cells, positions, supports and prices.
    string[] pieces={"HCap","HCapPole","QCap","HCorner","QExt","HT","QT"};
    foreach(string piece in pieces)if(obj.ToolModel==AwningCatalog.Model(obj.Style,piece)){Vector3 f=obj.ForwardVector;obj.SetForward(new Vector3(-f.x,f.y,-f.z));break;}
   }
   obj.ToolOrientationVersion=NativeOrientationVersion;
  }
  private static Dictionary<string,bool> Affected(Lot lot,Dictionary<string,AwningCell> before,Dictionary<string,AwningCell> next)
  {
   Dictionary<string,bool> keys=new Dictionary<string,bool>();Dictionary<string,AwningCell> all=AwningGrid.Copy(before);foreach(AwningCell c in next.Values)all[c.Key]=c;
   foreach(AwningCell c in all.Values){AwningCell a,b;bool old=before.TryGetValue(c.Key,out a),now=next.TryGetValue(c.Key,out b);
    if(old==now&&old&&a.Style==b.Style&&Math.Abs(a.Height-b.Height)<.001f)continue;
    for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++)keys[AwningGrid.Key(c.X+x,c.Z+z)]=true;
   }
   // Occupancy alone cannot detect walls added/removed around an existing
   // awning. Compare the model and native facing with the current wall query.
   foreach(CommercialAwning obj in Parts(lot,next.Count>0?FirstLevel(next):before.Count>0?FirstLevel(before):0)){
    AwningCell c;if(!obj.TileRoot||!next.TryGetValue(AwningGrid.Key(obj.TileX,obj.TileZ),out c))continue;
    AwningShape shape=AwningGrid.Shape(next,c,Walls(lot,c));int[] dx={0,1,0,-1},dz={1,0,-1,0};
    Vector3 forward=lot.WorldToLotTransform.InverseTransformVector(new Vector3(dx[shape.Turns],0,dz[shape.Turns])),actual=obj.ForwardVector;
    if(obj.ToolSupportVersion>=SupportLayoutVersion&&obj.ToolModel==AwningCatalog.Model(c.Style,shape.Piece)&&Math.Abs(forward.x-actual.x)<.01f&&Math.Abs(forward.z-actual.z)<.01f)continue;
    for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++)keys[AwningGrid.Key(c.X+x,c.Z+z)]=true;
   }return keys;
  }
  private static int FirstLevel(Dictionary<string,AwningCell> cells){foreach(AwningCell c in cells.Values)return c.Level;return 0;}
  public static void Reconcile(Lot lot)
  {
   if(Replacing||lot==null||lot!=LotManager.sActiveBuildBuyLot||!BusinessContext.Editing)return;
   Dictionary<int,bool> levels=new Dictionary<int,bool>();foreach(CommercialAwning obj in PartsAll(lot))levels[obj.DeckLevel]=true;
   foreach(int level in levels.Keys)try{Dictionary<string,AwningCell> cells=Read(lot,level);if(Affected(lot,cells,cells).Count==0)continue;
    string error;if(!Replace(lot,level,cells,0,out error))Bootstrap.Trace("AWNING_REFLOW_FAILED; lot="+lot.LotId+"; level="+level+"; error="+error);
    else Bootstrap.Trace("AWNING_REFLOW; lot="+lot.LotId+"; level="+level+"; tiles="+cells.Count+"; charge=0");
   }catch(Exception ex){Bootstrap.Error("Awning.Reconcile",ex);}
  }
  private static List<CommercialAwning> PartsAll(Lot lot){List<CommercialAwning> parts=new List<CommercialAwning>();foreach(CommercialAwning obj in lot.GetObjects<CommercialAwning>())if(obj.InWorld&&!obj.HasBeenDestroyed&&obj.ToolMade&&!obj.ToolPreview)parts.Add(obj);return parts;}
  public static Dictionary<string,AwningCell> Read(Lot lot,int level)
  {
   Dictionary<string,AwningCell> cells=new Dictionary<string,AwningCell>();
   if(lot!=null)foreach(CommercialAwning obj in lot.GetObjects<CommercialAwning>())if(obj.InWorld&&!obj.HasBeenDestroyed&&obj.ToolMade&&!obj.ToolPreview&&obj.TileRoot&&obj.DeckLevel==level){AwningCell c=new AwningCell{X=obj.TileX,Z=obj.TileZ,Level=level,Style=obj.Style,Height=obj.BaseHeight};cells[c.Key]=c;}
   return cells;
  }
  public static Vector3 Local(Lot lot,Vector3 p){Matrix44 m=lot.WorldToLotTransform;return m.TransformVector(p)+m.pos.V3;}
  public static Vector3 Position(Lot lot,float x,float z,float height)
  {Vector3 p=lot.WorldToLotTransform.InverseTransformPoint(new Vector3(x,0,z));p.y=height;return p;}
  private static List<CommercialAwning> Parts(Lot lot,int level)
  {List<CommercialAwning> parts=new List<CommercialAwning>();foreach(CommercialAwning obj in lot.GetObjects<CommercialAwning>())if(obj.InWorld&&!obj.HasBeenDestroyed&&obj.ToolMade&&!obj.ToolPreview&&obj.DeckLevel==level)parts.Add(obj);return parts;}
  public static void ClearPreview()
  {
   foreach(CommercialAwning obj in Preview)if(!obj.HasBeenDestroyed)obj.Destroy();Preview.Clear();
   foreach(CommercialAwning obj in Hidden)if(!obj.HasBeenDestroyed&&obj.InWorld){World.ObjectSetOpacity(obj.ObjectId,1,0);World.ObjectSetColorTint(obj.ObjectId,1,1,1,0);}Hidden.Clear();
  }
  private static int Walls(Lot lot,AwningCell c)
  {
   int mask=0;Vector3 a=Position(lot,c.X+.5f,c.Z+.5f,c.Height+.1f);int[] dx={0,1,0,-1},dz={1,0,-1,0};
   for(int n=0;n<4;n++){Vector3 b=Position(lot,c.X+.5f+dx[n],c.Z+.5f+dz[n],c.Height+.1f);if(World.WallExistsBetweenPoints(lot.LotId,a,b,(eRoomDefinition)0))mask|=1<<n;}
   return mask;
  }
  private static void Place(Lot lot,AwningCell c,string piece,int turns,float x,float z,bool root,bool preview,List<CommercialAwning> output)
  {
   CommercialAwning obj=GlobalFunctions.CreateObjectOutOfWorld(AwningCatalog.TileNames[c.Style],ProductVersion.BaseGame)as CommercialAwning;
   if(obj==null)throw new InvalidOperationException("No se pudo crear "+piece);output.Add(obj);
   obj.ToolMade=true;obj.ToolOrientationVersion=NativeOrientationVersion;obj.ToolSupportVersion=SupportLayoutVersion;obj.ToolPreview=preview;obj.TileRoot=root;obj.TileX=c.X;obj.TileZ=c.Z;obj.Style=c.Style;obj.DeckLevel=c.Level;obj.BaseHeight=c.Height;obj.ToolModel=AwningCatalog.Model(c.Style,piece);
   obj.InitialStoreDepreciation(!preview&&root?AwningGrid.Price(c.Style):0);obj.RefreshToolModel();obj.SetPosition(Position(lot,x,z,c.Height));
   int[] fx={0,1,0,-1},fz={1,0,-1,0};obj.SetForward(lot.WorldToLotTransform.InverseTransformVector(new Vector3(fx[turns],0,fz[turns])));AwningVisibility.Bind(obj);
  }
  private static List<CommercialAwning> Make(Lot lot,Dictionary<string,AwningCell> cells,bool preview,Dictionary<string,bool> affected)
  {
   List<CommercialAwning> made=new List<CommercialAwning>();Dictionary<string,bool> posts=new Dictionary<string,bool>();
   try{foreach(AwningCell c in cells.Values){if(!affected.ContainsKey(c.Key))continue;int walls=Walls(lot,c);AwningShape shape=AwningGrid.Shape(cells,c,walls);
    Place(lot,c,shape.Piece,shape.Turns,c.X+.5f,c.Z+.5f,true,preview,made);
    // Use the selected mesh's native attachment points, rotated with its roof.
    // Keep ownership per tile for transactional editing and saved-lot repair.
    // A wall-mounted cell uses its wall as support. Do not turn the original
    // pole-free HCap/QCap into a freestanding canopy by adding loose posts.
    // Original integrated supports on unsupported branches stay in their mesh.
    if(walls!=0)continue;
    foreach(AwningSupport post in AwningSupports.Get(c.Style,shape.Piece,shape.Turns)){
     if((walls&post.Sides)!=0)continue;
     int sx=(post.Sides&8)!=0?-1:1,sz=(post.Sides&4)!=0?-1:1;
     if(AwningGrid.Same(cells,c,sx,0)||AwningGrid.Same(cells,c,0,sz)||AwningGrid.Same(cells,c,sx,sz))continue;
     float px=c.X+.5f+post.X,pz=c.Z+.5f+post.Z;
     string key=AwningGrid.Key((int)Math.Round(px*10000),(int)Math.Round(pz*10000));if(posts.ContainsKey(key))continue;posts.Add(key,true);
     Place(lot,c,"Pole",shape.Turns,px,pz,false,preview,made);
    }
   }return made;}catch{foreach(CommercialAwning obj in made)if(!obj.HasBeenDestroyed)obj.Destroy();throw;}
  }
  public static bool Validate(Lot lot,Dictionary<string,AwningCell> cells,out string reason)
  {
   reason=null;if(lot==null||lot!=LotManager.sActiveBuildBuyLot||!BusinessContext.Editing){reason=global::Elanvr.OpenForBusiness.OFBLocalization.Text("El solar ya no está en construcción.");return false;}
   foreach(AwningCell c in cells.Values){Vector3 p=Position(lot,c.X+.5f,c.Z+.5f,c.Height);LotLocation location=LotLocation.Invalid;
    if(World.GetLotLocation(p,ref location)!=lot.LotId){reason=global::Elanvr.OpenForBusiness.OFBLocalization.Text("La selección sale del solar.");return false;}
    float floor=World.GetLevelHeight(p.x,p.z,c.Level);if(Math.Abs(floor-c.Height)>.08f){reason=global::Elanvr.OpenForBusiness.OFBLocalization.Text("El toldo necesita una superficie nivelada en esta planta.");return false;}
    if(World.HasDiagonalWall(lot.LotId,location)){reason=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Los toldos originales no admiten paredes diagonales.");return false;}
   }return true;
  }
  private static bool NoCharge(){return Sims3.UI.Responder.Instance.BuildModel.NoCharge();}
  private static bool Funds(int charge)
  {return charge==0||LotManager.FamilyFundsMakeChange(null,new World.FamilyFundsMakeChangeEventArgs(-charge));}
  public static string ShowPreview(Lot lot,int level,Dictionary<string,AwningCell> next,int charge)
  {
   ClearPreview();string reason;bool valid=Validate(lot,next,out reason);
   if(valid&&!NoCharge()&&charge>Sims3.UI.Responder.Instance.BuildModel.AvailableFunds){valid=false;reason=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fondos insuficientes.");}
   Dictionary<string,AwningCell> before=Read(lot,level);Dictionary<string,bool> affected=Affected(lot,before,next);
   try{Preview.AddRange(Make(lot,next,true,affected));foreach(CommercialAwning obj in Preview){obj.AddToWorld();World.ObjectSetOpacity(obj.ObjectId,.65f,0);World.ObjectSetColorTint(obj.ObjectId,valid?.35f:1f,valid?1f:.2f,.3f,0);}
    foreach(CommercialAwning old in Parts(lot,level)){string key=AwningGrid.Key(old.TileX,old.TileZ);if(!affected.ContainsKey(key))continue;Hidden.Add(old);bool removed=!next.ContainsKey(key);World.ObjectSetOpacity(old.ObjectId,removed?.4f:0,0);if(removed)World.ObjectSetColorTint(old.ObjectId,1,.2f,.2f,0);}
   }catch{ClearPreview();throw;}
   return valid?"§"+Math.Max(0,charge)+(charge<0?global::Elanvr.OpenForBusiness.OFBLocalization.Text(" · devolución §{0}",(-charge)):""):reason;
  }
  private static bool Replace(Lot lot,int level,Dictionary<string,AwningCell> next,int charge,out string error)
  {
   error=null;ClearPreview();if(!Validate(lot,next,out error))return false;
   if(charge>0&&Sims3.UI.Responder.Instance.BuildModel.AvailableFunds<charge){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fondos insuficientes.");return false;}
   Dictionary<string,bool> affected=Affected(lot,Read(lot,level),next);List<CommercialAwning> made=Make(lot,next,false,affected),old=Parts(lot,level);old.RemoveAll(delegate(CommercialAwning obj){return !affected.ContainsKey(AwningGrid.Key(obj.TileX,obj.TileZ));});bool charged=false;
   Replacing=true;try{
    // Keep old instances for rollback until every replacement is in-world and
    // native accounting has accepted the exact signed tile-price difference.
    foreach(CommercialAwning obj in old)obj.RemoveFromWorld();
    foreach(CommercialAwning obj in made)obj.AddToWorld();
    if(!Funds(charge)){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("El juego rechazó el cobro.");return false;}charged=true;
    foreach(CommercialAwning obj in old)try{obj.Destroy();}catch(Exception ex){Bootstrap.Error("Awning.RetireReplacedPiece",ex);}World.MarkLotWorthDirty(lot.LotId);return true;
   }catch(Exception ex){error=global::Elanvr.OpenForBusiness.OFBLocalization.Text("No se pudo completar el toldo.");Bootstrap.Error("Awning.Replace",ex);return false;}
   finally{if(!charged){foreach(CommercialAwning obj in made)if(!obj.HasBeenDestroyed)obj.Destroy();foreach(CommercialAwning obj in old)if(!obj.HasBeenDestroyed&&!obj.InWorld)obj.AddToWorld();}Replacing=false;}
  }
  public static bool Commit(Lot lot,int level,Dictionary<string,AwningCell> before,Dictionary<string,AwningCell> next,out string error)
  {
   if(HistoryLot!=lot.LotId||HistoryLevel!=level){ResetHistory();HistoryLot=lot.LotId;HistoryLevel=level;}
   int charge=NoCharge()?0:AwningGrid.Value(next)-AwningGrid.Value(before);
   if(!Replace(lot,level,next,charge,out error))return false;
   Undo.Add(new Edit{Before=AwningGrid.Copy(before),After=AwningGrid.Copy(next),Charge=charge,Lot=lot.LotId,Level=level});if(Undo.Count>32)Undo.RemoveAt(0);Redo.Clear();
   Bootstrap.Trace("AWNING_BUILD; lot="+lot.LotId+"; level="+level+"; before="+before.Count+"; after="+next.Count+"; charge="+charge);return true;
  }
  public static string History(bool redo)
  {
   List<Edit> from=redo?Redo:Undo,to=redo?Undo:Redo;Lot lot=LotManager.sActiveBuildBuyLot;if(from.Count==0||lot==null||lot.LotId!=HistoryLot)return global::Elanvr.OpenForBusiness.OFBLocalization.Text("No hay cambios de toldos para deshacer.");
   Edit e=from[from.Count-1];string error;if(!Replace(lot,e.Level,redo?e.After:e.Before,redo?e.Charge:-e.Charge,out error))return error;
   from.RemoveAt(from.Count-1);to.Add(e);return redo?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Toldo rehecho."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Toldo deshecho.");
  }
  public static void NativeEdit(object sender,EventArgs args){if(!Replacing){ResetHistory();NeedsReconcile=true;}}
  public static void ResetHistory(){Undo.Clear();Redo.Clear();HistoryLot=0;}
  public static void Stop(){NeedsReconcile=false;ClearPreview();ResetHistory();}
 }
}
