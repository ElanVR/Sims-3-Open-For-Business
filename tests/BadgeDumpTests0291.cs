using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;

class BadgeDumpTests0291
{
    static int checks;
    static void Check(bool valid,string label){if(!valid)throw new Exception(label);checks++;}
    sealed class Before
    {
        internal TalentData Row;internal float[] Xp;internal double[] Ticks;internal int[] Perks;
        internal byte[] XpBytes,TickBytes,PerkBytes;
        internal int Schema,Points;internal bool Initialized;internal ulong Id;
        internal Before(TalentData row)
        {
            Row=row;Xp=row.Experience;Ticks=row.BadgeTicks;Perks=row.Perks;
            XpBytes=Bytes(Xp);TickBytes=Bytes(Ticks);PerkBytes=Bytes(Perks);
            Schema=row.BadgeSchema;Points=row.PerkPoints;Initialized=row.RecruitmentBadgesInitialized;Id=row.SimId;
        }
        static byte[] Bytes(Array array){if(array==null)return null;byte[] value=new byte[Buffer.ByteLength(array)];Buffer.BlockCopy(array,0,value,0,value.Length);return value;}
        static bool Equal(byte[] left,byte[] right){if(left==null||right==null)return left==right;if(left.Length!=right.Length)return false;for(int n=0;n<left.Length;n++)if(left[n]!=right[n])return false;return true;}
        internal void Unchanged()
        {
            Check(Object.ReferenceEquals(Xp,Row.Experience),"experience reference unchanged");
            Check(Object.ReferenceEquals(Ticks,Row.BadgeTicks),"ticks reference unchanged");
            Check(Object.ReferenceEquals(Perks,Row.Perks),"perks reference unchanged");
            Check(Equal(XpBytes,Bytes(Row.Experience)),"experience bit pattern unchanged including NaN");
            Check(Equal(TickBytes,Bytes(Row.BadgeTicks)),"ticks bit pattern unchanged");
            Check(Equal(PerkBytes,Bytes(Row.Perks)),"perks bytes unchanged");
            Check(Schema==Row.BadgeSchema&&Points==Row.PerkPoints&&Initialized==Row.RecruitmentBadgesInitialized&&Id==Row.SimId,"schema/flags/ids unchanged");
        }
    }
    static void Main()
    {
        try{
            TalentData legacy=new TalentData{SimId=11,BadgeSchema=0,RecruitmentBadgesInitialized=false,Experience=new float[]{0,180,420,720,1800,-7,float.NaN},BadgeTicks=new double[]{double.NaN,-9,double.PositiveInfinity,1.25},Perks=null,PerkPoints=4};
            TalentData nulls=new TalentData{SimId=12,BadgeSchema=0,Experience=null,BadgeTicks=null,Perks=null};
            TalentData shortRow=new TalentData{SimId=13,BadgeSchema=1,RecruitmentBadgesInitialized=true,Experience=new float[]{float.NaN,-4,float.PositiveInfinity},BadgeTicks=new double[]{-3},Perks=new int[]{7}};
            TalentData oversized=new TalentData{SimId=14,BadgeSchema=1,Experience=new float[]{333,666,999,1000,0,24,37,1042,37},BadgeTicks=new double[10]};
            Registry.Data.Talents.AddRange(new TalentData[]{legacy,nulls,shortRow,oversized,null});
            Before[] before={new Before(legacy),new Before(nulls),new Before(shortRow),new Before(oversized)};
            for(int repeat=0;repeat<3;repeat++){
                string output=TalentBadges.Dump();
                Check(output.Contains("SIM; id=11; schema=0"),"legacy schema reported without migration");
                Check(output.Contains("Cashier=333/1")&&output.Contains("Restock=666/2")&&output.Contains("Cosmetology=999/3"),"legacy effective levels match original migration rules");
                Check(output.Contains("raw[1]=180")&&output.Contains("ticks[0]=NaN"),"raw legacy points and malformed ticks retained in report");
                Check(output.Contains("SIM; id=12; schema=0; experienceSlots=-1; tickSlots=-1"),"null arrays reported");
                Check(output.Contains("SIM; id=13; schema=1; experienceSlots=3; tickSlots=1"),"short arrays reported");
                Check(output.Contains("raw[3]=missing")&&output.Contains("Restock=1000/3"),"missing fields and malformed effective points handled");
                Check(output.Contains("SIM; id=14; schema=1; experienceSlots=9; tickSlots=10"),"oversized arrays reported without normalization");
                Check(output.Contains("missingTalentRow=true"),"null list row does not abort snapshot");
                foreach(Before state in before)state.Unchanged();
                Check(Registry.Data.Talents.Count==5&&Object.ReferenceEquals(Registry.Data.Talents[0],legacy),"registry membership unchanged");
            }
            Console.WriteLine(checks+" badge dump invariance checks PASS; exact production Dump with native status boundaries doubled.");
        }catch(Exception error){Console.Error.WriteLine(error);Environment.ExitCode=1;}
    }
}
namespace Elanvr.OpenForBusiness
{
    public static class Registry{public sealed class Save{public List<TalentData> Talents=new List<TalentData>();}public static Save Data=new Save();}
    public static class BadgeSkillsPanel{public static string Status{get{return "skills status";}}}
    public static class BadgeHeadlines{public static string Status{get{return "headlines status";}}}
    public sealed class BadgePractice{public ulong Id;public BadgeKind Kind;public int Rate,Generation;}
}
