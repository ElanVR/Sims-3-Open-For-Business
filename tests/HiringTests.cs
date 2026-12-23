using System;using System.Collections.Generic;using System.IO;using System.Linq;
using Elanvr.OpenForBusiness;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Skills;using Sims3.SimIFace;using Sims3.UI;
class HiringTests
{
 static int checks;static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
 static SimDescription New(ulong id){SimDescription s=new SimDescription{SimDescriptionId=id,FullName="Sim "+id};SimDescription.All.Add(s);return s;}
 static string Ids(List<SimDescription> people){return string.Join(",",people.ConvertAll<string>(delegate(SimDescription d){return d.SimDescriptionId.ToString();}).ToArray());}
 static WindowBase C(WindowBase root,uint id){return root.GetChildByID(0xd0fb1500+id,true);}
 static void Main(string[] args)
 {
  // Differential expectations come from the original instruction operands,
  // including the original order of RNG draws and token type mapping.
  foreach(string line in File.ReadAllLines(args[0])){
   string[] row=line.Split('\t');int[] tape=Array.ConvertAll<string,int>(row[0].Split(','),int.Parse),expected=Array.ConvertAll<string,int>(row[1].Split(','),int.Parse),limits=Array.ConvertAll<string,int>(row[2].Split(','),int.Parse);int n=0;
   int[] actual=RecruitmentRules.InitialBadges(delegate(int max){Check(max==limits[n],"Original random boundary/order");return tape[n++]%max;});Check(n==limits.Length,"Original random call count");for(int kind=0;kind<7;kind++)Check(actual[kind]==expected[kind],"Original badge token points by kind");
  }
  BusinessData b=new BusinessData{World=1,OwnerHouseholdId=1};Registry.Data.Businesses.Add(b);SimDescription pet=New(1);pet.IsHuman=false;Check(!EmployeeRecruitment.Eligible(b,pet),"Animals excluded even with adult age flags");
  SimDescription employed=New(2);employed.Occupation=new Occupation();Check(!EmployeeRecruitment.Eligible(b,employed)&&!Market.Hire(b,employed),"Employed Sim excluded in both list and commit");
  SimDescription role=New(3);role.AssignedRole=new object();Check(!Market.Hire(b,role),"Native role cannot be hired");SimDescription dead=New(4);dead.IsDead=true;Check(!EmployeeRecruitment.Eligible(b,dead),"Dead excluded");
  SimDescription child=New(5);child.YoungAdultOrAbove=false;Check(!EmployeeRecruitment.Eligible(b,child),"Existing adult age boundary retained");SimDescription family=New(6);family.Household.HouseholdId=1;Check(!Market.Hire(b,family),"Owner family excluded");
  SimDescription service=New(7);service.Household.IsServiceNpcHousehold=true;Check(!EmployeeRecruitment.Eligible(b,service),"Service NPCs excluded");SimDescription tourist=New(8);tourist.Household.IsTouristHousehold=true;Check(!EmployeeRecruitment.Eligible(b,tourist),"Tourists excluded");
  for(ulong id=20;id<55;id++)New(id);List<SimDescription> first=EmployeeRecruitment.Candidates(b);Check(first.Count==5&&first.ConvertAll<ulong>(delegate(SimDescription s){return s.SimDescriptionId;}).Distinct().Count()==5,"Five unique candidates from entire valid population");
  foreach(SimDescription s in first)Check(EmployeeRecruitment.Eligible(b,s)&&Registry.Talents(s.SimDescriptionId).RecruitmentBadgesInitialized,"Only eligible Sims offered, prepared before modal");
  string ids=Ids(first);int calls=RandomUtil.Calls;EmployeeRecruitment.Candidates(b);Check(Ids(EmployeeRecruitment.Candidates(b))==ids&&RandomUtil.Calls==calls,"Reopening has no reroll or badge farming");
  BusinessData otherLot=new BusinessData{World=1,OwnerHouseholdId=1};Registry.Data.Businesses.Add(otherLot);Check(Ids(EmployeeRecruitment.Candidates(otherLot))==ids,"Same household sees same daily pool across owned lots");
  List<HiringPoolData> saved=Registry.Data.HiringPools;Registry.Data.HiringPools=new List<HiringPoolData>(saved);Check(Ids(EmployeeRecruitment.Candidates(b))==ids&&RandomUtil.Calls==calls,"Saved pool fields, rather than static session cache, control offers");
  first[0].Occupation=new Occupation();Check(EmployeeRecruitment.Candidates(b).Count==4&&!Market.Hire(b,first[0]),"Changed availability is rechecked, with no same-day replacement");first[0].Occupation=null;
  TalentData gained=Registry.Talents(54);gained.AddPoints(BadgeKind.Flowers,500);EmployeeRecruitment.PrepareBadges(SimDescription.Find(54));Check(gained.Experience[4]==500&&gained.RecruitmentBadgesInitialized,"Previously earned badges preserved");
  TalentData partial=Registry.Talents(53);partial.EnsureBadges();partial.BadgeTicks[0]=12;EmployeeRecruitment.PrepareBadges(SimDescription.Find(53));Check(partial.Experience.Sum()==0&&partial.BadgeTicks[0]==12,"Partial practice is also preserved");
  TalentData zero=Registry.Talents(52);zero.RecruitmentBadgesInitialized=true;zero.BadgeSchema=1;calls=RandomUtil.Calls;EmployeeRecruitment.PrepareBadges(SimDescription.Find(52));Check(zero.Experience.Sum()==0&&RandomUtil.Calls==calls,"Legitimate zero-badge outcome does not reroll");
  BusinessData old=new BusinessData{World=1,OwnerHouseholdId=1};old.Employees.Add(new StaffData{SimId=51});Registry.Data.Businesses.Add(old);EmployeeRecruitment.Candidates(b);Check(Registry.Talents(51).RecruitmentBadgesInitialized,"Existing untrained staff receive lazy one-time migration");
  int wage=Market.FairWage(first[1]);Check(Market.Hire(b,first[1])&&b.Employee(first[1].SimDescriptionId).HourlyWage==wage,"Committed wage includes prepared talent data");Check(!Market.Hire(otherLot,first[1]),"Cannot double hire across lots");Check(EmployeeRecruitment.Candidates(b).Count==4,"Hired candidate removed without refilling neighborhood");
  Bootstrap.Now=1440;Check(EmployeeRecruitment.Candidates(b).Count==5&&Registry.Data.HiringPools[0].Day==1,"Next day refreshes pool");
  ModalDialog.HireLayout=args[1];List<SimDescription> shown=EmployeeRecruitment.Candidates(b);shown[0].SkillManager.Levels[SkillNames.Handiness]=new Skill{SkillLevel=8};
  ModalDialog.OnStart=delegate(WindowBase root){
   Check(((Text)C(root,0x54)).Caption.Contains("Sin empleo"),"Selected applicant is presented as unemployed");
   for(uint row=0;row<7;row++){Text label=(Text)C(root,0x60+row);Check(label.WordWrap==Text.TextWrapModes.kTWNone&&label.Area.Width==165,"All seven labels wide enough and nonwrapping");if(row>0)Check(C(root,0x60+row-1).Area.Bottom<label.Area.Top,"No skill row overlaps its neighbor");}
   for(uint i=0;i<10;i++)Check(C(root,0x100+20+i).Visible==(i<8),"Handiness meter reflects actual skill");
   Check(!((Button)C(root,3)).Enabled&&!((Button)C(root,4)).Enabled,"Limited daily pool has no neighborhood pages");
   ((Button)C(root,5)).Press();Check(((Button)C(root,1)).Enabled,"Selecting candidate enables confirmation");((Button)C(root,1)).Press();
  };
  List<ulong> selected=BusinessDialog.Hire(new Sim(),b);Check(selected.Count==1&&selected[0]==shown[0].SimDescriptionId,"Real hiring dialog returns selected offered ID");
  SimDescription.All.Clear();Bootstrap.Now=2880;ModalDialog.OnStart=delegate(WindowBase root){Check(!((Button)C(root,1)).Enabled&&!((Button)C(root,5)).Enabled,"Empty pool cannot confirm or hire");for(uint i=0;i<21;i++)Check(!C(root,0x180+i).Visible,"No orphan badges in empty list");};Check(BusinessDialog.Hire(new Sim(),b).Count==0,"No invalid fallback candidates in empty world");
  Console.WriteLine(checks+" hiring assertions PASS; original badge bytecode differential + production recruitment/dialog; native engine boundaries simulated");
 }
}
