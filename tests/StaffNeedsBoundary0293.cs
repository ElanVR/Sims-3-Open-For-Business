using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
namespace Sims3.SimIFace {}
namespace Sims3.Gameplay.Utilities {}
namespace Sims3.Gameplay.Autonomy {public enum CommodityKind{Hunger,Energy,Bladder,Hygiene,Social,Fun}}
namespace Sims3.Gameplay.CAS {public class SimDescription {public ulong SimDescriptionId;public bool TeenOrAbove=true;}}
namespace Sims3.Gameplay.Core {public class Lot{public List<Sim> Sims=new List<Sim>();public List<Sim> GetSims(){return Sims;}}public static class RandomUtil{public static int GetInt(int a,int b){return a;}}}
namespace Sims3.Gameplay.Actors {
 public class Motives{public float[] Values={100,100,100,100,100,100};public float GetValue(Sims3.Gameplay.Autonomy.CommodityKind kind){return Values[(int)kind];}}
 public class Mood {public float MoodValue=100;}
 public class Sim {public bool IsSelectable,Owns;public SimDescription SimDescription=new SimDescription();public Lot LotCurrent;public Motives Motives=new Motives();public Mood MoodManager=new Mood();}
}
namespace Sims3.Gameplay.Socializing {
 public class LTR{public float Liking;}public class STC{public bool InNegativeContext;}
 public class Relationship{public LTR LTR=new LTR();public STC STC=new STC();public static Relationship Get(Sim a,Sim b,bool c){return null;}}
}
namespace Elanvr.OpenForBusiness {
 public static class Registry {public static TalentData Talent=new TalentData{BadgeSchema=1};public static bool Owns(Sim s,BusinessData b){return s.Owns;}public static TalentData Talents(ulong id){return Talent;}public static Sim Owner(BusinessData b){return null;}}
 public static class Market {public static int FairWage(SimDescription d){return 50;}}
 public static class SignRules {public static int Wage=3;public static int WageLevel(int actual,int fair){return Wage;}}
}
