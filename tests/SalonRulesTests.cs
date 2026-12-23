using System;
using System.IO;
using Elanvr.OpenForBusiness;
class SalonRulesTests
{
    static int checks;
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
    static void Main(string[] args)
    {
        foreach(string line in File.ReadAllLines(args[0])){
            string[] row=line.Split('\t');int level=int.Parse(row[1]);
            if(row[0]=="O"){
                Check(SalonRules.OriginalLoopCounter(level)==int.Parse(row[2]),"Original counter assignment");
                Check(SalonRules.Loops(level)==int.Parse(row[3]),"Initial loop plus original counter-controlled loops");
                Check(SalonRules.FailureChance(level)==int.Parse(row[4]),"Original failure comparison threshold");
                Check(SalonRules.TrainingPoints(level)==int.Parse(row[5]),"Original completed-service badge award");
            }else if(row[0]=="F")Check(SalonRules.Failed(level,int.Parse(row[2]))==(row[3]=="1"),"Original Decide Outcome execution");
            else if(row[0]=="L")Check(SalonRules.Loyalty(level!=0,row[2]=="1")==int.Parse(row[3]),"Original good/bad loyalty call");
            else throw new Exception("Unknown oracle record");
        }
        Check(SalonRules.Price(115)==SalonRules.DefaultPrice,"Original default markup rounds to 58");
        Check(SalonRules.Price(100)==SalonRules.BaseValue&&SalonRules.Price(0)==0,"Base and free prices");
        for(int price=0;price<=100;price++){
            Check(SalonRules.Charge(price,false,true)==price,"Completed paid service charged");
            Check(SalonRules.Charge(price,true,true)==0,"Free service not charged");
            Check(SalonRules.Charge(price,false,false)==0,"Interrupted service not charged");
        }
        for(int bits=0;bits<8;bits++){
            bool failed=(bits&1)!=0,customer=(bits&2)!=0,stylist=(bits&4)!=0;
            Check(SalonRules.ShowAppearanceUI(failed,customer,stylist)==(!failed&&(customer||stylist)),"Appearance editor depends on result and player control");
        }
        Check(!SalonRules.TipEligible(499,99)&&!SalonRules.TipEligible(500,49)&&SalonRules.TipEligible(500,50),"Original tip loyalty and random boundaries");
        Check(SalonRules.OriginalLoopCounter(-1)==4&&SalonRules.OriginalLoopCounter(4)==1,"Migrated badge bounds");
        Check(SalonRules.CustomerWaitTicks==2700&&SalonRules.WaitLoyalty==-50,"Original wait timeout and loyalty penalty");
        Console.WriteLine(checks+" original salon rule checks PASS; managed original-operand replay, native game not executed");
    }
}
