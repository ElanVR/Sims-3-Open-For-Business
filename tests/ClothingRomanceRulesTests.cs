using System;
using System.IO;
using Elanvr.OpenForBusiness;
class ClothingRomanceRulesTests
{
    static int checks;
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
    static void Main(string[] args)
    {
        foreach(string line in File.ReadAllLines(args[0]))
        {
            string[] r=line.Split('\t');
            bool result=ClothingRomanceRules.Accept(int.Parse(r[0]),int.Parse(r[1]),int.Parse(r[2]),int.Parse(r[3]),r[4]=="1");
            Check(result==(r[5]=="1"),"original BHAV result: "+line);
        }
        for(int family=1;family<=8;family++)Check(!ClothingRomanceRules.CanJoin(false,true,family,true,true),"original family exclusion "+family);
        Check(ClothingRomanceRules.CanJoin(false,true,0,true,true),"unrelated adult pair");
        Check(!ClothingRomanceRules.CanJoin(true,true,0,true,true),"cannot join oneself");
        Check(!ClothingRomanceRules.CanJoin(false,false,0,true,true),"teen/child excluded");
        Check(!ClothingRomanceRules.CanJoin(false,true,0,false,true),"second slot occupied");
        Check(!ClothingRomanceRules.CanJoin(false,true,0,true,false),"paired scene in progress");
        Check(ClothingRomanceRules.BillowCycles==6,"original curtain loop count");
        Check(ClothingRomanceRules.TryForBabyChance==50,"original booth pregnancy parameter");
        Check(ClothingRomanceRules.SpectatorRejects(500,500,500,0,399,false),"original spectator threshold 400: one below");
        Check(!ClothingRomanceRules.SpectatorRejects(500,500,500,0,400,false),"original spectator threshold comparison is strict");
        Check(ClothingRomanceRules.SpectatorRejects(1000,1000,1000,100,799,true),"romantic witness rejects independently of personality draw");
        Console.WriteLine(checks+" dressing-booth romance assertions passed (original BHAV oracle; no game simulation)");
    }
}
