using System.Collections.Generic;using Sims3.Gameplay.Actors;
// 0.38.3: explicit double for the massage table (who works as the masseuse) and the string table.
namespace Sims3.SimIFace{public static class StringTable{public static string GetLocalizedString(ulong k){return null;}}}
namespace Elanvr.OpenForBusiness{
 internal static class ManagerMassage{public static HashSet<Sim> Masseuses=new HashSet<Sim>();public static bool Working(Sim sim){return sim!=null&&Masseuses.Contains(sim);}}
}
