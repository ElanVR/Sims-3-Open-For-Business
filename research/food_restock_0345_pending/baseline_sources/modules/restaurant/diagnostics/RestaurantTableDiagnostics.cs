using System;
using System.Collections.Generic;
using Sims3.Gameplay.Core;
namespace Elanvr.OpenForBusiness
{
 // The observer consumes the last real gameplay scan. It never asks the
 // engine to rescan objects, slots or catalog names from a console report.
 public static class RestaurantTableDiagnostics
 {
  private static readonly Dictionary<Lot,List<string>> Scans=new Dictionary<Lot,List<string>>();
  public static void Record(Lot lot,List<string> lines)
  {if(!OFBDebug.Enabled||lot==null||lines==null)return;List<string> copy=new List<string>(lines);Scans[lot]=copy;Bootstrap.Trace("RESTAURANT_TABLE_SCAN; lot="+lot.LotId+"\n"+string.Join("\n",copy.ToArray()));}
  public static List<string> Capture(Lot lot)
  {List<string> lines;return lot!=null&&Scans.TryGetValue(lot,out lines)?new List<string>(lines):new List<string>{"TABLE_SCAN; not_observed_yet=true"};}
  public static void Clear(){Scans.Clear();}
 }
}
