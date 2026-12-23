using System;
using System.Collections.Generic;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace.BuildBuy;
namespace Elanvr.OpenForBusiness
{
 // Engine adapter: TS3 does not expose TS2's Environment motive or OBJD
 // amenity ratings. Use native room environment for the former. Keep the
 // original ticket experience weights/thresholds in TicketAdmissionRules.
 public static class TicketVenueValue
 {
  private static readonly Dictionary<ulong,double> Next=new Dictionary<ulong,double>();
  private static bool Listening;
  private static void ExitBuildBuy(){Next.Clear();}
  public static double Environment(Sim sim)
  {
   if(sim==null||sim.LotCurrent==null)return 0;double score=0;
   foreach(GameObject obj in sim.LotCurrent.GetObjectsInRoom<GameObject>(sim.RoomId))if(obj.InWorld&&!obj.HasBeenDestroyed&&!(obj is Sim))score+=obj.GetEnvironmentScore(sim);
   return Math.Max(-100,Math.Min(100,score));
  }
  // TS2 LotValue totals amenity counts times the average rating bonus.
  // TS3 exposes advertisements rather than TS2's OBJD motive rating bytes:
  // positive advertised motives / comfort scores are mapped to rating 1..10.
  // This adapter never runs an interaction Test, routes a Sim or opens CAS.
  public static void Refresh(BusinessData business,bool force)
  {
   if(!Listening){LotManager.ExitingBuildBuyMode+=ExitBuildBuy;Listening=true;}
   Lot lot=Registry.Lot(business);if(lot==null)return;double next;
   if(!force&&Next.TryGetValue(business.LotId,out next)&&Bootstrap.Now<next)return;
   Next[business.LotId]=Bootstrap.Now+30;
   double[] sums=new double[7];int[] counts=new int[7];
   foreach(GameObject obj in lot.GetObjects<GameObject>()){
    if(!obj.InWorld||obj.HasBeenDestroyed||obj is Sim||obj is Sims3.Gameplay.Objects.ElanvrBusiness.CommercialProp)continue;
    double[] ratings=new double[7];IGiveComfort comfort=obj as IGiveComfort;if(comfort!=null)ratings[1]=Math.Max(0,Math.Min(10,comfort.ComfyScore/10d));
    BuildBuyProduct product=obj.Product;if(product!=null)ratings[4]=Math.Max(0,Math.Min(10,product.EnvironmentScore));
    foreach(InteractionObjectPair pair in obj.Interactions){Tradeoff trade=pair.Tradeoff;if(trade==null||trade.mOutputs==null)continue;foreach(CommodityChange output in trade.mOutputs){int n=output.Commodity==CommodityKind.Hygiene?0:output.Commodity==CommodityKind.Bladder?2:output.Commodity==CommodityKind.Energy?3:output.Commodity==CommodityKind.Hunger?5:output.Commodity==CommodityKind.Fun?6:-1;if(n<0)continue;double advertised=Math.Max(output.Value,output.ConstantChange);if(advertised>0)ratings[n]=Math.Max(ratings[n],Math.Min(10,advertised/10d));}}
    for(int n=0;n<ratings.Length;n++)if(ratings[n]>0){sums[n]+=Math.Max(1,ratings[n]);counts[n]++;}
   }
   business.AdmissionBaseRate=TicketAdmissionRules.VenueValue(sums,counts);
   Bootstrap.Trace("TICKET_VENUE_VALUE; lot="+business.LotId+"; base="+business.AdmissionBaseRate+"; tariff="+business.AdmissionHourly);
  }
  public static void Stop(){if(Listening)LotManager.ExitingBuildBuyMode-=ExitBuildBuy;Listening=false;Next.Clear();}
 }
}
