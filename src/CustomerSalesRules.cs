using System;
namespace Elanvr.OpenForBusiness
{
 public enum SalesTechnique { Basic, HardSell, Help, Dazzle, Discount, Manipulate, Show }
 public static class CustomerSalesRules
 {
  // Original customer controller 1041 / BCON 1004: cumulative thresholds.
  public static SalesTechnique Automatic(int badge,int roll)
  {int level=Math.Max(0,Math.Min(3,badge));if(level<2)return SalesTechnique.Basic;if(level==2)return roll<75?SalesTechnique.Basic:SalesTechnique.HardSell;return roll<50?SalesTechnique.Basic:roll<80?SalesTechnique.HardSell:SalesTechnique.Dazzle;}
  public static bool Accept(SalesTechnique mode,int badge,double mood,double shortRelationship,int personality,bool fortune)
  {
   if(mode==SalesTechnique.Manipulate)return mood>0&&shortRelationship>0;
   if(mode==SalesTechnique.Show){badge=Math.Max(0,Math.Min(3,badge));double showScore=mood+new int[]{10,13,16,20}[badge];if(showScore<=-50||shortRelationship<=-25)return false;return showScore>(shortRelationship>24?(personality>=500?20:22):(personality>=700?24:26));}
   badge=Math.Max(0,Math.Min(3,badge));
   int[][] bonus={new int[]{10,13,16,20},new int[]{0,0,10,14},new int[]{10,20,30,40},new int[]{0,0,0,0},new int[]{0,10,12,14}};
   double score=mood+bonus[(int)mode][badge];if(score<=-50||shortRelationship<=-25)return false;
   bool friendly=shortRelationship>24;
   int threshold;
   if(mode==SalesTechnique.Discount)threshold=friendly?(fortune?14:16):(fortune?18:20);
   else{
    int[][] thresholds={new int[]{16,19,22,25},new int[]{21,24,27,30},new int[]{8,11,14,17},new int[]{7,10,13,16}};
    int band=friendly?(personality>=500?0:1):(personality>=700?2:3);
    threshold=thresholds[(int)mode][band];
   }
   return score>threshold;
  }
  public static int BuyBar(SalesTechnique mode,bool accepted)
  {int[][] v={new int[]{15,-10},new int[]{30,-80},new int[]{0,0},new int[]{100,-40},new int[]{35,0},new int[]{100,0},new int[]{40,0}};return v[(int)mode][accepted?0:1];}
  public static int Loyalty(SalesTechnique mode,bool accepted)
  {int[][] v={new int[]{30,-20},new int[]{60,-120},new int[]{40,-20},new int[]{100,-150},new int[]{50,0},new int[]{-300,-150},new int[]{30,-10}};return v[(int)mode][accepted?0:1];}
  public static int Relationship(SalesTechnique mode,bool accepted)
  {int[][] v={new int[]{4,-4},new int[]{6,-6},new int[]{8,-5},new int[]{10,-10},new int[]{8,-8},new int[]{-10,-5},new int[]{3,-5}};return v[(int)mode][accepted?0:1];}
  public static int DiscountedPrice(int offered,int value)
  {
   // ShoppingBargain rounds markup to the nearest integer (negative .5 toward zero)
   // and uses global BCON 0158, not the buy-bar's more granular profit intervals.
   double profit=CustomerRules.Profit(offered,value),rounded=profit>=0?Math.Floor(profit+.5):Math.Ceiling(profit-.499999999);
   int[] markups={-50,-20,5,15,25,50,100};
   for(int n=0;n<markups.Length;n++)if(rounded<=markups[n])return n==0?offered:Math.Max(1,(int)(value*(100+markups[n-1])/100.0));
   return Math.Max(1,value*2);
  }
 }
}
