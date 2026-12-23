using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Services;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // Reserve before Instantiate: creation yields, so checking only existing Sims
 // cannot protect against another worker being created on the same tile.
 public static class StaffArrival
 {
  private sealed class Line{public Vector3 Anchor,Axis;public int Generation;}
  private sealed class Reservation{public Vector3 Position;public int Generation;}
  [Persistable(false)]private static readonly Dictionary<Lot,Line> Lines=new Dictionary<Lot,Line>();
  [Persistable(false)]private static readonly List<Reservation> Pending=new List<Reservation>();
  private static bool Valid(Vector3 p){return p!=Vector3.Invalid&&!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&!float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z);}
  private static bool Near(Vector3 a,Vector3 b){float x=a.x-b.x,z=a.z-b.z;return Math.Abs(a.y-b.y)<2&&x*x+z*z<1.5625f;}
  private static bool Clear(Vector3 p)
  {
   foreach(Reservation r in Pending)if(r.Generation==Bootstrap.Generation&&Near(p,r.Position))return false;
   foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null&&!sim.HasBeenDestroyed&&sim.InWorld&&Near(p,sim.Position))return false;
   return true;
  }
  public static Sim Instantiate(SimDescription description,Lot lot)
  {
   if(description==null||lot==null||!Bootstrap.Ready||ModRemoval.InProgress)return null;
   if(description.CreatedSim!=null)return description.CreatedSim;
   Sim proxy=Sim.ActiveActor;if(proxy==null||proxy.HasBeenDestroyed)return null;
   int generation=Bootstrap.Generation;Line line;
   if(!Lines.TryGetValue(lot,out line)||line.Generation!=generation){
    Vector3 anchor=Service.GetPositionInRandomLot(lot),axis=new Vector3(1,0,0);Vector3[] positions;Quaternion[] orientations;
    if(World.FindPlaceOnRoadOffScreen(null,lot.EntryPoint(),FindPlaceOnRoadOption.FootpathOrSidewalk,30,out positions,out orientations)&&positions!=null&&positions.Length>0){anchor=positions[0];if(orientations!=null&&orientations.Length>0){Vector3 facing=Quaternion.VRotate(orientations[0],new Vector3(0,0,1));float length=(float)Math.Sqrt(facing.x*facing.x+facing.z*facing.z);if(length>.001f)axis=new Vector3(-facing.z/length,0,facing.x/length);}}
    if(!Valid(anchor))return null;line=new Line{Anchor=anchor,Axis=axis,Generation=generation};Lines[lot]=line;
   }
   for(int n=0;n<41;n++){
    if(!Bootstrap.Ready||generation!=Bootstrap.Generation||ModRemoval.InProgress)return null;
    int slot=n==0?0:(n+1)/2*(n%2==1?1:-1);Vector3 wanted=line.Anchor+line.Axis*(slot*1.8f),position,forward;
    World.FindGoodLocationParams search=new World.FindGoodLocationParams(wanted);search.MaximumSearchRadius=.6f;
    if(!GlobalFunctions.FindGoodLocation(proxy,search,out position,out forward)||!Valid(position)||(position-wanted).Length()>1||!World.IsSimRoutable(position.x,position.z)||!Clear(position))continue;
    Reservation reservation=new Reservation{Position=position,Generation=generation};Pending.Add(reservation);
    try{Sim created=description.Instantiate(position);if(generation!=Bootstrap.Generation||!Bootstrap.Ready)return null;
     if(created!=null){BusinessIdlePolicy.Hold(created);Bootstrap.Trace("STAFF_ARRIVAL; sim="+description.SimDescriptionId+"; lot="+lot.LotId+"; slot="+slot+"; position="+position);}return created;
    }finally{Pending.Remove(reservation);}
   }
   Bootstrap.Trace("STAFF_ARRIVAL_WAIT; sim="+description.SimDescriptionId+"; lot="+lot.LotId+"; reason=no_clear_routable_position");return null;
  }
  public static void Stop(){Lines.Clear();Pending.Clear();}
 }
}
