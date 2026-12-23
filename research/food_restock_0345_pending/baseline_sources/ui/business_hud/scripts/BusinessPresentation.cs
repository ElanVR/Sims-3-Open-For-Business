using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
    // Presentation calculations are independent of the native UI and simulator.
    public static class BusinessPresentation
    {
        public static readonly int[] PriceBands={50,80,105,115,125,150,200};
        public static string[] PriceNames { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ridículamente barato"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Muy barato"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Barato"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Normal"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Caro"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Muy caro"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ridículamente caro")}; } }
        public static string[] RankNames { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Chiringuito en bancarrota"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Saldos a la deriva"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Trapicheante de poca monta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tienducha pachucha"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Mercado mediocre"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Mercader del montón"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Comerciante en rodaje"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Corretaje incipiente"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empresa en ciernes"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Bazar floreciente"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Proveedor competente"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Emporio con autoridad"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Boutique exclusiva"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Establecimiento apreciado"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Destacado punto de venta"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Proyecto comercial visionario")}; } }
        public static string RankName(int rank){return RankNames[Math.Max(0,Math.Min(15,rank+5))];}
        public static long BusinessValue(bool residential,long furnishedLotValue,int rank){return (residential?0:furnishedLotValue)+10000L*rank;}
        public static bool CanHire(int employees,int pending){return employees>=0&&pending>=0&&(long)employees+pending<8;}
        public static bool CanCompleteCheckout(bool open,bool shift,VisitPhase phase){return phase==VisitPhase.WaitingForCheckout&&(open||shift);}
        public static string CompactMoney(long value){double amount=Math.Abs((double)value);return (value<0?"−":"")+"§"+(amount>=1000000?Math.Round(amount/1000000,1)+"M":amount>=1000?Math.Round(amount/1000,1)+"k":amount.ToString());}
        public static int BandPercent(int band,int discount){band=Math.Max(0,Math.Min(6,band));return (int)Math.Round(PriceBands[band]*(100-Math.Max(0,Math.Min(90,discount)))/100.0);}
        public static int NearestBand(int percent,int discount){int best=0;for(int n=1;n<7;n++)if(Math.Abs(BandPercent(n,discount)-percent)<Math.Abs(BandPercent(best,discount)-percent))best=n;return best;}
        public static long SessionCash(List<LedgerEntry> entries,double since){long total=0;foreach(LedgerEntry entry in entries)if(entry.Minutes>=since)total+=entry.Amount;return total;}
        public static int PageCount(int count,int size){return Math.Max(1,(Math.Max(0,count)+Math.Max(1,size)-1)/Math.Max(1,size));}
        public static int StarsToNextRank(int stars){foreach(int target in BusinessRules.RankThresholds)if(target>stars)return target-stars;return 0;}
        public static string Stars(int value){int count=Math.Min(5,Math.Abs(value));return (value<0?"−":"")+new string('★',count)+new string('☆',5-count);}
        public static long[] DailyCash(List<LedgerEntry> entries,double now,int days)
        {
            days=Math.Max(1,Math.Min(30,days));long[] totals=new long[days];int today=(int)Math.Floor(now/1440);
            foreach(LedgerEntry entry in entries){int ago=today-(int)Math.Floor(entry.Minutes/1440);if(ago>=0&&ago<days)totals[days-1-ago]+=entry.Amount;}return totals;
        }
    }
}
