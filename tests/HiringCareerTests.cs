using System;using System.Collections.Generic;using System.IO;using System.Linq;
using Sims3.Gameplay.Careers;using Sims3.Gameplay.ActiveCareer;using Sims3.Gameplay.Objects.RabbitHoles;using Elanvr.OpenForBusiness;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Skills;using Sims3.SimIFace;using Sims3.UI;
class HiringCareerTests
{
 static int checks;static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
 static SimDescription New(ulong id){SimDescription s=new SimDescription{SimDescriptionId=id,FullName="Sim "+(1000-id)};SimDescription.All.Add(s);return s;}
 static string Ids(List<SimDescription> people){return string.Join(",",people.ConvertAll<string>(delegate(SimDescription d){return d.SimDescriptionId.ToString();}).ToArray());}
 static WindowBase C(WindowBase root,uint id){return root.GetChildByID(0xd0fb1500+id,true);}
 static void Force(int value){RandomUtil.Forced=new Queue<int>(new[]{value,value,value,value,value});}
 class ThrowBefore:Occupation{public override void LeaveJob(bool show,Career.LeaveJobReason reason){throw new Exception("before");}}
 class ThrowAfter:Occupation{public override void LeaveJob(bool show,Career.LeaveJobReason reason){OwnerDescription.Occupation=null;throw new Exception("after");}}
 class ResetJob:Occupation{public override void LeaveJob(bool show,Career.LeaveJobReason reason){throw new ResetException();}}
 static void Job(SimDescription s,Occupation job){s.Occupation=job;job.OwnerDescription=s;TalentData t=Registry.Talents(s.SimDescriptionId);t.EnsureBadges();t.RecruitmentBadgesInitialized=true;}
 static void CareerChecks(string layout){
  Registry.Data=new SaveData();SimDescription.All.Clear();RandomUtil.Forced.Clear();BusinessData b=new BusinessData{World=1,OwnerHouseholdId=1};Registry.Data.Businesses.Add(b);
  SimDescription d=New(600);Career job=new Career();Job(d,job);Check(EmployeeRecruitment.Eligible(b,d),"Employed resident is eligible");
  ModalDialog.HireLayout=layout;
  ModalDialog.OnStart=delegate(WindowBase root){Check(((Text)C(root,0x54)).Caption.Contains("Science"),"Current occupation displayed");Check(((Button)C(root,5)).TooltipText.Contains("actual"),"UI explains quit at confirmation");((Button)C(root,5)).Press();((Button)C(root,2)).Press();};
  Check(BusinessDialog.Hire(new Sim(),b).Count==0&&job.Calls==0&&d.Occupation==job,"Canceled modal never quits job");
  ModalDialog.OnStart=delegate(WindowBase root){((Button)C(root,5)).Press();((Button)C(root,1)).Press();};List<ulong> chosen=BusinessDialog.Hire(new Sim(),b);Check(chosen.Count==1&&job.Calls==0&&d.Occupation==job,"Selection only proposes hire; commit owns quit");
  int wage=Market.FairWage(d);Check(Market.Hire(b,d)&&d.Occupation==null&&job.Calls==1&&job.Cleanups==1&&!job.ShowedTNS&&b.Employee(d.SimDescriptionId).HourlyWage==wage,"Confirmed career hire uses native virtual quit and prepared wage");
  SimDescription a=New(601);ActiveCareer aj=new ActiveCareer();Job(a,aj);Check(Market.Hire(b,a)&&a.Occupation==null&&aj.Cleanups==1,"Profession receives native cleanup");
  SimDescription k=New(602);SkillBasedCareer kj=new SkillBasedCareer();Job(k,kj);Check(Market.Hire(b,k)&&k.Occupation==null&&kj.Cleanups==1,"Self-employment receives native cleanup");
  SimDescription w=New(603);Career wj=new Career();Job(w,wj);w.CreatedSim=new Sim{CurrentInteraction=new WorkInRabbitHole()};Check(Market.Hire(b,w)&&w.Occupation==wj&&w.CreatedSim.ExitRequests==1&&wj.Cleanups==0,"At-work career receives native exit cancellation and deferred quit");w.CreatedSim.CurrentInteraction=null;wj.LeaveJobOnExitCheck();wj.LeaveJobOnExitCheck();Check(w.Occupation==null&&wj.Cleanups==1,"Native work exit finishes quit exactly once");
  SimDescription noop=New(604);Occupation nj=new Occupation();Job(noop,nj);Check(!Market.Hire(b,noop)&&b.Employee(604)==null&&noop.Occupation==nj,"Unsupported no-op quit rolls back reserved staff entry");
  SimDescription fail=New(605);ThrowBefore fj=new ThrowBefore();Job(fail,fj);int errors=Bootstrap.Errors;Check(!Market.Hire(b,fail)&&b.Employee(605)==null&&fail.Occupation==fj&&Bootstrap.Errors==errors+1,"Failed native cleanup retains job and removes tentative hire");
  SimDescription late=New(606);ThrowAfter lj=new ThrowAfter();Job(late,lj);Check(Market.Hire(b,late)&&late.Occupation==null&&b.Employee(606)!=null,"Late cleanup failure after job cleared retains staff");
  SimDescription reset=New(607);Job(reset,new ResetJob());bool threw=false;try{Market.Hire(b,reset);}catch(ResetException){threw=true;}Check(threw&&b.Employee(607)==null&&reset.Occupation!=null,"Native reset propagates and reservation rolls back");
  SimDescription re=New(608);Career rj=new Career();Job(re,rj);bool rejected=false;rj.OnLeaving=delegate{rejected=!Market.Hire(b,re);};Check(Market.Hire(b,re)&&rejected&&rj.Calls==1,"Reserved employee prevents callback duplicate hire");
  SimDescription hidden=New(609);Career hj=new Career();Job(hidden,hj);hidden.IsContactable=false;Check(!Market.Hire(b,hidden)&&hj.Calls==0,"Hidden applicant cannot lose job");
  SimDescription nohome=New(610);Career hh=new Career();Job(nohome,hh);nohome.Household.LotHome=null;Check(!Market.Hire(b,nohome)&&hh.Calls==0,"Homeless applicant cannot lose job");
  b.Employees.Add(new StaffData{SimId=900});Check(Market.EmployeeCount(b)==7,"Capacity fixture");SimDescription final=New(611),other=New(612);Career finalJob=new Career(),otherJob=new Career();Job(final,finalJob);Job(other,otherJob);Check(Market.Hire(b,final)&&finalJob.Calls==1,"Eighth hire");Check(Market.Hire(b,other)&&otherJob.Calls==1&&Market.EmployeeCount(b)==9,"No staff cap (0.38.40): ninth hire succeeds");
  Registry.Data=new SaveData();SimDescription.All.Clear();RandomUtil.Forced.Clear();ModalDialog.OnStart=null;
 }
 static void Main(string[] args)
 {
  foreach(string line in File.ReadAllLines(args[0])){
   string[] row=line.Split('\t');int[] tape=Array.ConvertAll<string,int>(row[0].Split(','),int.Parse),expected=Array.ConvertAll<string,int>(row[1].Split(','),int.Parse),limits=Array.ConvertAll<string,int>(row[2].Split(','),int.Parse);int n=0;
   int[] actual=RecruitmentRules.InitialBadges(delegate(int max){Check(max==limits[n],"Original badge random boundary/order");return tape[n++]%max;});Check(n==limits.Length,"Original badge random call count");for(int kind=0;kind<7;kind++)Check(actual[kind]==expected[kind],"Original badge token points preserved");
  }
  CareerChecks(args[1]);
  BusinessData b=new BusinessData{World=1,OwnerHouseholdId=1};Registry.Data.Businesses.Add(b);
  SimDescription pet=New(1);pet.IsHuman=false;Check(!EmployeeRecruitment.Eligible(b,pet),"Animals still excluded");SimDescription hiddenContact=New(2);hiddenContact.IsContactable=false;Check(!Market.Hire(b,hiddenContact),"Hidden uncontactable Sim excluded");
  SimDescription role=New(3);role.AssignedRole=new object();Check(!Market.Hire(b,role),"Native role excluded");SimDescription dead=New(4);dead.IsDead=true;Check(!EmployeeRecruitment.Eligible(b,dead),"Dead excluded");
  SimDescription child=New(5);child.YoungAdultOrAbove=false;Check(!EmployeeRecruitment.Eligible(b,child),"Adult age boundary retained");SimDescription family=New(6);family.Household.HouseholdId=1;Check(!Market.Hire(b,family),"Owner family excluded");
  SimDescription service=New(7);service.Household.IsServiceNpcHousehold=true;Check(!EmployeeRecruitment.Eligible(b,service),"Service NPC excluded");SimDescription tourist=New(8);tourist.Household.IsTouristHousehold=true;Check(!EmployeeRecruitment.Eligible(b,tourist),"Tourist excluded");
  SimDescription homeless=New(9);homeless.Household.LotHome=null;Check(!EmployeeRecruitment.Eligible(b,homeless)&&!Market.Hire(b,homeless),"Real homeless Sim excluded from list and commit");
  SimDescription virtualOnly=New(10);virtualOnly.Household.LotHome=null;virtualOnly.VirtualLotHome=new Lot();virtualOnly.CachedHomeId=555;Check(!EmployeeRecruitment.Eligible(b,virtualOnly),"Virtual or cached home is not a real assigned residence");
  SimDescription community=New(11);community.Household.LotHome.IsResidentialLot=false;Check(!EmployeeRecruitment.Eligible(b,community),"Community lot is not a home");SimDescription worldLot=New(12);worldLot.Household.LotHome.LotId=0;Check(!EmployeeRecruitment.Eligible(b,worldLot),"World/no lot sentinel excluded");
  SimDescription noHousehold=New(13);noHousehold.Household=null;Check(!EmployeeRecruitment.Eligible(b,noHousehold),"Missing household safely excluded");
  SimDescription invalid=New(14);invalid.IsValidDescription=false;Check(!EmployeeRecruitment.Eligible(b,invalid),"Invalid hidden description excluded");
  SimDescription social=New(15);social.ShowSocialsOnSim=false;Check(!EmployeeRecruitment.Eligible(b,social),"Social-hidden Sim excluded");SimDescription special=New(16);special.Household.IsSpecialHousehold=true;Check(!EmployeeRecruitment.Eligible(b,special),"Special native household excluded");SimDescription servicePerson=New(17);servicePerson.IsServicePerson=true;Check(!EmployeeRecruitment.Eligible(b,servicePerson),"Service person excluded even with residential home");
  for(ulong id=20;id<55;id++){New(id);TalentData t=Registry.Talents(id);t.EnsureBadges();t.RecruitmentBadgesInitialized=true;}
  // Invalid offers saved by the old daily system must never be reused.
  Registry.Data.HiringPools=new List<HiringPoolData>{new HiringPoolData{World=1,HouseholdId=1,Day=0,Candidates=new List<ulong>{1,2,9,10,11}}};
  Force(0);List<SimDescription> first=EmployeeRecruitment.Candidates(b);Check(first.Count==5&&Ids(first)=="20,21,22,23,24","Fresh random sample ignores old daily pool and retains draw order");
  Check(first[0].FullName.CompareTo(first[1].FullName)>0,"Result does not alphabetize the shuffled candidates");
  Force(1);List<SimDescription> next=EmployeeRecruitment.Candidates(b);Check(Ids(next)=="21,22,23,24,25","Reopening draws again even on same day");Check(next.Select(delegate(SimDescription d){return d.SimDescriptionId;}).Distinct().Count()==5,"No duplicate candidate in an opening");
  foreach(SimDescription s in next)Check(EmployeeRecruitment.Eligible(b,s),"Every offered Sim has a real home and passes prior filters");
  int calls=RandomUtil.Calls;Force(0);EmployeeRecruitment.Candidates(b);Check(RandomUtil.Calls==calls+5,"Already initialized badges do not reroll on reopening");
  first[0].Household.LotHome=null;Check(!Market.Hire(b,first[0]),"Home lost after selection blocks hiring");Force(0);Check(EmployeeRecruitment.Candidates(b).Count==5,"Next opening samples other eligible housed residents");
  TalentData earned=Registry.Talents(54);earned.AddPoints(BadgeKind.Flowers,500);earned.RecruitmentBadgesInitialized=false;EmployeeRecruitment.PrepareBadges(SimDescription.Find(54));Check(earned.Experience[4]==500,"Earned badges preserved");
  TalentData partial=Registry.Talents(53);partial.RecruitmentBadgesInitialized=false;partial.BadgeTicks[0]=12;EmployeeRecruitment.PrepareBadges(SimDescription.Find(53));Check(partial.Experience.Sum()==0&&partial.BadgeTicks[0]==12,"Partial practice retained");
  TalentData zero=Registry.Talents(52);calls=RandomUtil.Calls;EmployeeRecruitment.PrepareBadges(SimDescription.Find(52));Check(zero.Experience.Sum()==0&&RandomUtil.Calls==calls,"Legitimate zero-badge result remains stable");
  SimDescription chosen=next[0];int wage=Market.FairWage(chosen);Check(Market.Hire(b,chosen)&&b.Employee(chosen.SimDescriptionId).HourlyWage==wage,"Hire keeps prepared wage");Check(!Market.Hire(b,chosen),"No duplicate hire");
  for(int n=0;n<20;n++){List<SimDescription> offered=EmployeeRecruitment.Candidates(b);Check(offered.Count==5&&!offered.Contains(chosen)&&!offered.Contains(homeless)&&!offered.Contains(virtualOnly),"All repeated openings exclude hired and homeless Sims");}
  ModalDialog.HireLayout=args[1];foreach(SimDescription s in SimDescription.All)if(s!=null)s.SkillManager.Levels[SkillNames.Handiness]=new Skill{SkillLevel=8};ulong selectedId=0;
  ModalDialog.OnStart=delegate(WindowBase root){
   string name=((Text)C(root,0x50)).Caption;SimDescription s=SimDescription.All.Find(delegate(SimDescription d){return d.FullName==name;});Check(s!=null&&EmployeeRecruitment.Eligible(b,s),"Actual dialog displays eligible housed applicant");selectedId=s.SimDescriptionId;
   Check(!((Text)C(root,0x54)).Caption.Contains("hoy"),"Description no longer claims a fixed daily offer");
   for(uint n=0;n<7;n++){Text label=(Text)C(root,0x60+n);Check(label.WordWrap==Text.TextWrapModes.kTWNone&&label.Area.Width==165,"All seven corrected skill labels preserved");}
   for(uint i=0;i<10;i++)Check(C(root,0x100+20+i).Visible==(i<8),"Actual skill pips preserved");
   int draws=RandomUtil.Calls;((Button)C(root,0x11)).Press();((Button)C(root,0x10)).Press();Check(RandomUtil.Calls==draws,"Changing selection within an open dialog never resamples candidates or badges");
   ((Button)C(root,5)).Press();((Button)C(root,1)).Press();
  };
  List<ulong> selected=BusinessDialog.Hire(new Sim(),b);Check(selected.Count==1&&selected[0]==selectedId,"Real modal selects and confirms its current random candidate");
  SimDescription.All.Clear();SimDescription only=New(500);TalentData one=Registry.Talents(500);one.EnsureBadges();one.RecruitmentBadgesInitialized=true;Check(EmployeeRecruitment.Candidates(b).Count==1,"Small population yields fewer than five");only.Household.LotHome=null;
  ModalDialog.OnStart=delegate(WindowBase root){Check(!((Button)C(root,1)).Enabled&&!((Button)C(root,5)).Enabled,"Homeless-only population cannot confirm or hire");Check(!((Text)C(root,0x51)).Caption.Contains("ma\u00f1ana"),"Empty offer no longer asks to wait until tomorrow");};Check(BusinessDialog.Hire(new Sim(),b).Count==0,"No homeless fallback in empty eligible pool");
  Console.WriteLine(checks+" career hiring assertions PASS; native virtual quit, deferred work exit, cancellation, hidden/residential filters, random sampling, original badges and real dialog; native boundaries simulated");
 }
}
