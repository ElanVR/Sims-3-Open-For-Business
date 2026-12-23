using System;using System.IO;using System.Globalization;using Elanvr.OpenForBusiness;
class TicketOracleTests{
 static double N(string s){return Double.Parse(s,CultureInfo.InvariantCulture);}
 static double[] V(string s){string[] parts=s.Split(',');double[] v=new double[parts.Length];for(int n=0;n<v.Length;n++)v[n]=N(parts[n]);return v;}
 static void Main(string[] args){int count=0;foreach(string line in File.ReadAllLines(args[0])){string[] r=line.Split('\t');if(r[0]=="R"){if(TicketAdmissionRules.Renews(V(r[2]),V(r[3]),(int)N(r[1]))!=(r[4]=="1"))throw new Exception("Renewal differs from original TS2: "+line);}else{double actual=TicketAdmissionRules.ShoppingAfterPurchase(N(r[1]),(int)N(r[2]),(int)N(r[3]));if(Math.Abs(actual-N(r[4]))>0.00001)throw new Exception("Shopping motive differs from original TS2: "+line+" actual="+actual);}count++;}Console.WriteLine(count+" original Lua differential cases passed.");}
}
