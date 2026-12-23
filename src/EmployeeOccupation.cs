using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI.Hud;
namespace Elanvr.OpenForBusiness
{
 // 0.38.39 formal employment (user, 13/12/2026): while a Sim works for a business he holds this occupation, so
 // he no longer counts as unemployed. NRaas StoryProgression only finds jobs for Sims without one: before this, it
 // gave every employee a skill profession, the job exclusivity took it back and it gave it again, forever, with
 // the native notice each time. A plain Occupation (not a Career): no rabbit hole, schedule, carpool, pay, outfit
 // or promotion; shifts and wages stay with the business. NRaas treats a non-Career occupation as a valid job
 // (ManagerCareer.ValidCareer) and its corrections only drop Careers without a location.
 // It is never registered in the static occupation table: native imports (travel, library) drop it and the
 // business gives it back; on load OnLoadFixup keeps it instead of discarding it as unknown.
#if GAME
 [Persistable]
#endif
 public sealed class EmployeeOccupation:Occupation
 {
  public const OccupationNames Id=(OccupationNames)0x434F444558454D50UL;
  public ulong BusinessLot;
  [Persistable(false)]private static readonly Dictionary<ulong,bool> Tracked=new Dictionary<ulong,bool>();
  [Persistable(false)]private static int sScanGeneration=-1;[Persistable(false)]private static double sNextScan;
  [Persistable(false)]private static bool sDetaching;
  public EmployeeOccupation(){mCareerGuid=Id;}
  private EmployeeOccupation(SimDescription owner,ulong lot){mCareerGuid=Id;OwnerDescription=owner;BusinessLot=lot;mbIsValid=true;mDateHired=SimClock.CurrentTime();mWhenCurLevelStarted=mDateHired;mAgeWhenJobFirstStarted=owner.Age;}

  // ---- business link -------------------------------------------------------------------------------
  private BusinessData Business
  {get{foreach(BusinessData b in Registry.Data.Businesses)if(b!=null&&b.LotId==BusinessLot&&!b.PublicCommunity)return b;return null;}}
  private StaffData Staff
  {get{BusinessData b=Business;return b==null||OwnerDescription==null?null:b.Employee(OwnerDescription.SimDescriptionId);}}
  private string BusinessName
  {get{string name=BusinessInfoDialog.DisplayName(Business);return string.IsNullOrEmpty(name)?OFBLocalization.Text("Empleado"):name;}}
  private bool OnDuty
  {get{BusinessData b=Business;StaffData e=Staff;return b!=null&&e!=null&&b.StaffOnDuty&&!e.SentHome;}}
  private static Occupation Native{get{return CareerManager.GetStaticOccupation(OccupationNames.Business);}}
  private static string Borrow(Converter<Occupation,string> read){try{Occupation n=Native;return n==null?string.Empty:read(n)??string.Empty;}catch(ResetException){throw;}catch{return string.Empty;}}

  // ---- assignment and release (EmployeeEmployment, Market.Hire, Reconcile) --------------------------
  internal static bool Assign(SimDescription d,BusinessData b)
  {
   // Teens and up: a child's career panel is his school, and children never hold occupations natively.
   if(d==null||b==null||d.CareerManager==null||d.IsDead||!d.TeenOrAbove||ModRemoval.InProgress)return false;
   EmployeeOccupation current=d.Occupation as EmployeeOccupation;
   if(current!=null){current.BusinessLot=b.LotId;Tracked[d.SimDescriptionId]=true;return true;}
   if(d.Occupation!=null)return false;
   EmployeeOccupation job=new EmployeeOccupation(d,b.LotId);
   if(!d.CareerManager.AssignJob(job))return false;
   Forget(d.CareerManager);Tracked[d.SimDescriptionId]=true;d.CareerManager.UpdateCareerUI();
   Bootstrap.Trace("EMPLOYEE_OCCUPATION; lot="+b.LotId+"; sim="+d.SimDescriptionId+"; state=assigned");
   return true;
  }
  internal static void Release(SimDescription d,string reason)
  {
   if(d==null||d.CareerManager==null)return;
   EmployeeOccupation job=d.Occupation as EmployeeOccupation;
   if(job!=null){job.Detach();Bootstrap.Trace("EMPLOYEE_OCCUPATION; lot="+job.BusinessLot+"; sim="+d.SimDescriptionId+"; state=released; reason="+reason);}
   Forget(d.CareerManager);Tracked.Remove(d.SimDescriptionId);
  }
  // Removes the occupation without the native LeaveJobNow: that one also deletes every Career outfit of the Sim.
  private void Detach()
  {
   CareerManager cm=OwnerDescription==null?null:OwnerDescription.CareerManager;if(cm==null)return;
   bool was=sDetaching;sDetaching=true;
   try{if(object.ReferenceEquals(cm.Occupation,this))cm.AssignJob(null);}
   finally{sDetaching=was;}
   Forget(cm);Cleanup();mbIsValid=false;cm.UpdateCareerUI();
  }
  // AssignJob files the previous job under QuitCareers (persisted): ours never stays there or as a pension.
  private static void Forget(CareerManager cm)
  {
   if(cm==null)return;Occupation old;
   if(cm.QuitCareers!=null&&cm.QuitCareers.TryGetValue(Id,out old)&&old is EmployeeOccupation)cm.QuitCareers.Remove(Id);
   if(cm.RetiredCareer is EmployeeOccupation)cm.RetirementKillPension();
  }
  // Every business tick: release the occupation of whoever no longer works for a business (fired, resigned,
  // homeless, succession, business ended in any world), and keep the business link current.
  internal static void Reconcile()
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress)return;
   Dictionary<ulong,BusinessData> active=new Dictionary<ulong,BusinessData>();List<ulong> candidates=new List<ulong>(Tracked.Keys);
   foreach(BusinessData b in Registry.Data.Businesses)if(b!=null&&!b.PublicCommunity)foreach(StaffData e in b.Employees)
   {if(e==null)continue;if(!e.Quit)active[e.SimId]=b;else candidates.Add(e.SimId);}
   double now=Bootstrap.Now;bool scan=sScanGeneration!=Bootstrap.Generation||now>=sNextScan;
   if(scan){sScanGeneration=Bootstrap.Generation;sNextScan=now+60;
    foreach(Household h in Household.sHouseholdList)if(h!=null)foreach(SimDescription d in h.SimDescriptions)if(d!=null&&d.CareerManager!=null&&(d.Occupation is EmployeeOccupation||d.CareerManager.QuitCareers.ContainsKey(Id)||d.CareerManager.RetiredCareer is EmployeeOccupation))candidates.Add(d.SimDescriptionId);}
   Dictionary<ulong,bool> done=new Dictionary<ulong,bool>();
   foreach(ulong id in candidates)
   {
    if(done.ContainsKey(id))continue;done[id]=true;SimDescription d=SimDescription.Find(id);
    if(d==null||d.CareerManager==null){Tracked.Remove(id);continue;}
    BusinessData b;EmployeeOccupation job=d.Occupation as EmployeeOccupation;
    if(job==null||d.IsDead||!active.TryGetValue(id,out b)){Release(d,d.IsDead?"dead":"not_employed");continue;}
    job.BusinessLot=b.LotId;Forget(d.CareerManager);Tracked[id]=true;
   }
  }
  // Mod removal: no Elanvr type may stay in a native career slot of the save.
  internal static int RemoveAll()
  {
   int count=0;List<ulong> ids=new List<ulong>(Tracked.Keys);
   foreach(Household h in Household.sHouseholdList)if(h!=null)foreach(SimDescription d in h.SimDescriptions)if(d!=null)ids.Add(d.SimDescriptionId);
   foreach(BusinessData b in Registry.Data.Businesses)if(b!=null)foreach(StaffData e in b.Employees)if(e!=null)ids.Add(e.SimId);
   foreach(ulong id in ids){SimDescription d=SimDescription.Find(id);if(d==null||d.CareerManager==null)continue;bool had=d.Occupation is EmployeeOccupation||d.CareerManager.QuitCareers.ContainsKey(Id)||d.CareerManager.RetiredCareer is EmployeeOccupation;if(!had)continue;Release(d,"mod_removal");count++;}
   Tracked.Clear();return count;
  }
  public static void Stop(){Tracked.Clear();sScanGeneration=-1;}

  // ---- native lifecycle --------------------------------------------------------------------------------
  public override bool OnLoadFixup(bool isQuitCareer)
  {
   if(isQuitCareer||OwnerDescription==null)return false;
   mCareerGuid=Id;mbIsValid=true;if(mDateHired.Ticks==0)mDateHired=SimClock.CurrentTime();
   Tracked[OwnerDescription.SimDescriptionId]=true;return true;
  }
  // A native or NRaas quit/transfer/death removes the post. Retirement (0.38.39, user) also ends the employment.
  public override void LeaveJob(bool showTNS,Career.LeaveJobReason reason){Leave(reason);}
  protected override void LeaveJobNow(Career.LeaveJobReason reason){Leave(reason);}
  private void Leave(Career.LeaveJobReason reason)
  {
   if(sDetaching)return;
   CareerManager cm=OwnerDescription==null?null:OwnerDescription.CareerManager;
   BusinessData b=Business;StaffData e=Staff;Sim sim=OwnerDescription==null?null:OwnerDescription.CreatedSim;
   Detach();if(OwnerDescription!=null)Tracked.Remove(OwnerDescription.SimDescriptionId);
   Bootstrap.Trace("EMPLOYEE_OCCUPATION; lot="+BusinessLot+"; sim="+(OwnerDescription==null?0:OwnerDescription.SimDescriptionId)+"; state=left; reason="+reason);
   // The player quit the job of his own Sim (phone, career panel): that is resigning from the business.
   // No pension from the post (it must not stay in the save as the retired career); the business ends.
   if(reason==Career.LeaveJobReason.kRetired){Forget(cm);if(Bootstrap.Ready)EmployeeOffers.Retire(b,e,OwnerDescription,"native");return;}
   if(reason==Career.LeaveJobReason.kQuit&&b!=null&&e!=null&&!e.Quit&&sim!=null&&sim.IsSelectable&&Bootstrap.Ready){Market.SendEmployeeHome(b,e);e.Quit=true;Bootstrap.Trace("EMPLOYEE_OCCUPATION_QUIT; lot="+b.LotId+"; sim="+e.SimId);}
  }
  public override void OnOwnerBecameSelectable(){}
  public override void OnOwnerBecameUnselectable(){}
  public override void EnsureSimHasOccupationOutfit(){}
  public override void RefreshMapTagForOccupation(){}
  public override bool CanRetire(){return false;}
  public override bool ShouldBeAtWork(){return false;}
  public override void SetHoursUntilWork(){mHoursUntilWork=24f;}
  public override float HoursUntilWork{get{return 24f;}}
  public override bool IsWorkDay{get{return false;}}
  public override bool IsAtWork{get{return false;}set{}}
  public override bool MissingWork{get{return false;}}
  public override bool UseGotoWorkButton{get{return false;}}
  public override bool HasEmployer{get{return true;}}
  public override string GetHoursUntilWorkString(){StaffData e=Staff;return OnDuty&&e!=null?BusinessUI.StaffTask(e):OFBLocalization.Text("Fuera de turno");}
  public override string GetHoursTillWork{get{return GetHoursUntilWorkString();}}
  public override Occupation Clone(){EmployeeOccupation copy=new EmployeeOccupation();copy.BusinessLot=BusinessLot;copy.OwnerDescription=OwnerDescription;copy.mbIsValid=mbIsValid;return copy;}
  protected override Job CreateJob(JobCreationSpec spec){return null;}
  public override bool TryDisplayingGetHiredUi(CareerLocation location,ref AcquireOccupationParameters parameters,out string newJobName){newJobName=CareerName;return false;}

  // ---- what the native UI and socials read -------------------------------------------------------------
  public override string CareerName{get{return BusinessName;}}
  public override string GetLocalizedCareerName(bool bIsFemale){return BusinessName;}
  public override string CurLevelJobTitle{get{StaffData e=Staff;return e!=null&&e.IsManager?OFBLocalization.Text("Gerente"):OFBLocalization.Text("Empleado");}}
  public override int CareerLevel{get{StaffData e=Staff;return e!=null&&e.IsManager?2:1;}}
  public override int HighestLevel{get{return 2;}}
  public override bool IsFinalLevel{get{return CareerLevel>=2;}}
  public override float PayPerHourOrStipend{get{StaffData e=Staff;return e==null?0f:e.HourlyWage;}}
  public override float CareerOfferPayPerHour{get{return PayPerHourOrStipend;}}
  public override string GetTnsMessageForLearningInfoAboutSim(SimDescription simLearningInformation){return OFBLocalization.Text("Empleo actual: {0}",CurLevelJobTitle+" — "+BusinessName);}
  public override string CareerIcon{get{return Borrow(delegate(Occupation n){return n.CareerIcon;});}}
  public override string CareerIconColored{get{return Borrow(delegate(Occupation n){return n.CareerIconColored;});}}
  public override string SpeechBalloonImage{get{return Borrow(delegate(Occupation n){return n.SpeechBalloonImage;});}}
  public override string DreamsAndPromisesIcon{get{return Borrow(delegate(Occupation n){return n.DreamsAndPromisesIcon;});}}
  public override DaysOfTheWeek DaysOfWeekToWork{get{return DaysOfTheWeek.None;}}
  public override DaysOfTheWeek PensionPayDays{get{return DaysOfTheWeek.None;}}
  public override string CareerOfferInfo{get{return string.Empty;}}
  public override string CareerEntryTitle{get{return CurLevelJobTitle;}}
  public override string CareerOfferWorkHours{get{return string.Empty;}}
  public override string CareerOfferWorkDays{get{return string.Empty;}}
  public override bool ShowRockStarUI{get{return false;}}
  public override string CarpoolTime{get{return string.Empty;}}
  public override string StartTimeText{get{return string.Empty;}}
  public override string FinishTimeText{get{return string.Empty;}}
  public override string DaysToWork{get{return string.Empty;}}
  public override string DaysToHighlight{get{return string.Empty;}}
  public override string DaysToWorkTootlipHeader{get{return OFBLocalization.Text("Horario");}}
  public override string DaysToWorkTooltip{get{return GetHoursUntilWorkString();}}
  public override string PerformanceGrade{get{return string.Empty;}}
  public override List<PerfFactor> PerfFactors{get{return new List<PerfFactor>();}}
  public override string CurLevelDescription{get{return string.Empty;}}
  public override float Performance{get{return 0f;}}
  public override bool IsActive{get{return false;}}
  public override bool IsPerformance{get{return false;}}
  public override bool IsSkillBased{get{return false;}}
  public override List<string> ResponsibilitiesLocalizationKeys{get{return new List<string>();}}
  public override List<string> ResponsibilitiesLocalizationShortKeys{get{return new List<string>();}}
  public override List<string> ResponsibilitiesIcons{get{return new List<string>();}}
  public override bool IsOvermax{get{return false;}}
  public override int OvermaxLevel{get{return 0;}}
  public override int PensionAmount(){return 0;}
  public override int TotalCareerMoneyEarned(){return 0;}
  public override int MoneyTargetToNextCareerLevel(){return 0;}
  public override void UpdatePerformanceOrExperience(float value){}
 }
}
