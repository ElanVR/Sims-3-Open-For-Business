using System;
namespace Elanvr.OpenForBusiness
{
    // Exact reachable comparisons of 7F48AF7A:2007 in the installed EP3/EP9.
    public static class ClothingRomanceRules
    {
        public const int BillowCycles=6;
        public const float TryForBabyChance=50f;
        public static bool Accept(double social,double longTerm,double shortTerm,int outgoing,bool relationshipExists)
        {
            if(!relationshipExists)return false;
            if(social<=15)return longTerm>70 || shortTerm>90;
            return longTerm>65 || shortTerm>85 || outgoing>800 && shortTerm>50;
        }
        public static bool CanJoin(bool sameSim,bool bothAdults,int familialRelationship,bool freeSecondPlace,bool stateIdle)
        {return !sameSim && bothAdults && (familialRelationship<1 || familialRelationship>8) && freeSecondPlace && stateIdle;}
        // 7F48AF7A:2013 nodes5..12. The native personality adapter supplies
        // Outgoing/Playful/Nice; preserve the original integer division.
        public static bool SpectatorRejects(int outgoing,int playful,int nice,double social,int random0To799,bool lovesParticipant)
        {return lovesParticipant||random0To799<(3000-outgoing-playful-nice)/5+100-social;}
        // Concrete booths 1001[30..39], reached by 7F48AF7A:2017 n20..32.
        // Motive order: Hunger, Bladder, Social, Fun, Energy. TS3 has no
        // Comfort motive; these five have direct native counterparts.
        public static double CompletedMotive(double current,int motive)
        {
            int[] delta={-20,-30,40,50,-50};int[] limit={-50,-80,100,80,-90};if(motive<0||motive>=delta.Length)throw new ArgumentOutOfRangeException("motive");
            return delta[motive]<0?Math.Max(limit[motive],current+delta[motive]):Math.Min(limit[motive],current+delta[motive]);
        }
    }
}
