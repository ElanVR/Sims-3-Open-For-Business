using System;using System.Collections.Generic;
namespace Sims3.SimIFace {
 // Deliberately exposes only the numeric API. Legacy locale/string calls cannot compile.
 public static class StringTable {
  public static Dictionary<ulong,string> Values=new Dictionary<ulong,string>();
  public static ulong LastKey;public static bool Fail;
  public static string GetLocalizedString(ulong key){LastKey=key;if(Fail)throw new InvalidOperationException();string value;return Values.TryGetValue(key,out value)?value:string.Empty;}
 }
}
