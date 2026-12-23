using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
    // TS2 global 04CF, BCON 0157 entries 3D/3E. Use the committed,
    // clamped change so saturation never displays a fictitious gain/loss.
    public static class CustomerLoyaltyFeedback
    {
        public static int Kind(int before,int after)
        {
            long delta=(long)after-before,magnitude=Math.Abs(delta);
            if(magnitude<10)return 0;
            return (delta>0?1:-1)*(magnitude>=50?2:1);
        }
        public static string Art(int kind)
        {
            switch(kind){case 1:return "customerloyaltysingleplus";case 2:return "customerloyaltydoubleplus";case -1:return "customerloyaltysingleminus";case -2:return "customerloyaltydoubleminus";default:return null;}
        }
    }
}
