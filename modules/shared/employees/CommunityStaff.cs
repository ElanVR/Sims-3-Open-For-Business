using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.Gameplay.Roles;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Services;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 // Public employees are generated service Sims, not recruits from households.
 // Preparation runs on simulator tasks; it never gives them a real career.
 public static class CommunityStaff
 {
  [Persistable(false)]private static readonly Dictionary<ulong,int> Pending=new Dictionary<ulong,int>();
  private sealed class Retry{public int Generation,Attempts;public StaffJob Job;public double At;}
  [Persistable(false)]private static readonly Dictionary<ulong,Retry> Retries=new Dictionary<ulong,Retry>();
  private static void DelayRetry(BusinessData business,Sim sim,StaffData employee)
  {
   if(!Eligible(business,sim,employee))return;Retry retry;
   if(!Retries.TryGetValue(employee.SimId,out retry)||retry.Generation!=Bootstrap.Generation||retry.Job!=employee.Job)retry=new Retry{Generation=Bootstrap.Generation,Job=employee.Job};
   retry.Attempts++;retry.At=Bootstrap.Now+(retry.Attempts==1?10:retry.Attempts==2?30:retry.Attempts==3?120:360);Retries[employee.SimId]=retry;
   Bootstrap.Trace("PUBLIC_STAFF_UNIFORM_UNAVAILABLE; sim="+employee.SimId+"; job="+employee.Job+"; attempt="+retry.Attempts+"; retryAt="+retry.At);
  }
  public static bool Eligible(BusinessData business,Sim sim,StaffData employee)
  {return Bootstrap.Ready&&!ModRemoval.InProgress&&business!=null&&business.PublicCommunity&&business.World==(int)GameUtils.GetCurrentWorld()&&ClothingCommunity.Unowned(Registry.Lot(business))&&sim!=null&&!sim.HasBeenDestroyed&&!sim.IsSelectable&&sim.SimDescription!=null&&sim.SimDescription.IsHuman&&sim.SimDescription.Household==Household.NpcHousehold&&employee!=null&&!employee.Quit&&business.Employees.Contains(employee)&&employee.SimId==sim.SimDescription.SimDescriptionId;}
  // Generated workers are ordinary named townies, as in TS2 (0.36.23: they were nameless).
  public static void Name(SimDescription description)
  {
   if(description==null||!string.IsNullOrEmpty(description.FirstName)||!string.IsNullOrEmpty(description.LastName))return;
   try{description.FirstName=SimUtils.GetRandomGivenName(description.IsMale,GameUtils.GetCurrentWorld());description.LastName=SimUtils.GetRandomFamilyName(GameUtils.GetCurrentWorld());}
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("CommunityStaff.Name",ex);}
  }
  public static void Schedule(BusinessData business,StaffData employee)
  {
   if(employee==null||Pending.ContainsKey(employee.SimId))return;SimDescription description=SimDescription.Find(employee.SimId);Sim sim=description==null?null:description.CreatedSim;
   if(Eligible(business,sim,employee))Name(description);
   if(!Eligible(business,sim,employee)||employee.PublicSkillsPrepared&&employee.PublicUniformAssigned&&employee.PublicUniformJob==(int)employee.Job)return;
   Retry retry;if(Retries.TryGetValue(employee.SimId,out retry)&&retry.Generation==Bootstrap.Generation&&retry.Job==employee.Job&&Bootstrap.Now<retry.At)return;
   int generation=Bootstrap.Generation;Pending[employee.SimId]=generation;
   Bootstrap.Defer(delegate{try{if(generation==Bootstrap.Generation&&Eligible(business,sim,employee))Prepare(business,sim,employee);}finally{int queued;if(Pending.TryGetValue(employee.SimId,out queued)&&queued==generation)Pending.Remove(employee.SimId);}});
  }
  public static void Prepare(BusinessData business,Sim sim,StaffData employee)
  {
   if(!Eligible(business,sim,employee))return;int generation=Bootstrap.Generation;
   if(!employee.PublicSkillsPrepared){
    TalentData talents=Registry.Talents(employee.SimId);talents.EnsureBadges();for(int n=0;n<7;n++){talents.Experience[n]=666;talents.BadgeTicks[n]=0;}talents.RecruitmentBadgesInitialized=true;
    foreach(Skill prototype in new List<Skill>(SkillManager.SkillDictionary)){
     if(generation!=Bootstrap.Generation||!Eligible(business,sim,employee))return;
     if(prototype==null||prototype.MaxSkillLevel<=0||!SkillManager.SimCanLearnSkill(prototype,sim.SimDescription)||prototype.HasCategory(SkillCategory.Hidden)&&prototype.Guid!=SkillNames.Styling)continue;
     try{Skill skill=sim.SkillManager.AddElement(prototype.Guid);int level=Math.Max(1,(int)Math.Ceiling(prototype.MaxSkillLevel*.8));if(skill!=null&&skill.SkillLevel<level)skill.ForceSkillLevelUp(level);}
     catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("CommunityStaff.Skill."+prototype.Guid,ex);}
    }
    if(generation!=Bootstrap.Generation||!Eligible(business,sim,employee))return;employee.PublicSkillsPrepared=true;
    Bootstrap.Trace("PUBLIC_STAFF_PREPARED; lot="+business.LotId+"; sim="+employee.SimId+"; badgePoints=666; visibleSkillFraction=0.8");
   }
   if(employee.PublicUniformAssigned&&employee.PublicUniformJob==(int)employee.Job&&employee.HasUniform)return;
   BusinessSession session=Market.Session(business,false);if(session!=null&&(session.CheckoutReserved(employee.SimId)||RestaurantFlow.ReservedWorker(employee.SimId)||SalonService.ReservedWorker(employee.SimId)))return;
   SimOutfit source=null;
   try{
    foreach(ResourceKey key in UniformKeys(sim.SimDescription,employee.Job)){
     if(generation!=Bootstrap.Generation||!Eligible(business,sim,employee))return;
     source=OutfitUtils.CreateOutfitForSim(sim.SimDescription,key,OutfitCategories.Career,false);
     if(source==null||!source.IsValid){if(source!=null)source.Uncache();source=null;continue;}
     List<ClothingGarment> parts=EmployeeUniforms.Extract(sim.SimDescription,source);if(generation!=Bootstrap.Generation||!Eligible(business,sim,employee))return;BusinessUniformData chosen=null;
     foreach(BusinessUniformData uniform in EmployeeUniforms.Library(business))if(EmployeeUniforms.Compatible(sim.SimDescription,uniform)&&EmployeeUniforms.Same(uniform.Parts,parts)){chosen=uniform;break;}
     if(chosen==null){foreach(BusinessUniformData item in EmployeeUniforms.Library(business))business.UniformSerial=Math.Max(business.UniformSerial,item.Id);chosen=new BusinessUniformData{Id=++business.UniformSerial,Name=BusinessUI.JobNames[(int)employee.Job],AgeGenderSpecies=(uint)sim.SimDescription.AgeGenderSpecies,Parts=parts};if(!EmployeeUniforms.Compatible(sim.SimDescription,chosen)){source.Uncache();source=null;continue;}EmployeeUniforms.Library(business).Add(chosen);}
     if(generation!=Bootstrap.Generation||!Eligible(business,sim,employee))return;EmployeeUniforms.Assign(sim,business,employee,chosen);
     if(generation!=Bootstrap.Generation||!Eligible(business,sim,employee))return;employee.PublicUniformAssigned=employee.BusinessUniformId==chosen.Id&&employee.HasUniform;employee.PublicUniformJob=(int)employee.Job;
     if(employee.PublicUniformAssigned)Retries.Remove(employee.SimId);else DelayRetry(business,sim,employee);
     Bootstrap.Trace("PUBLIC_STAFF_UNIFORM; lot="+business.LotId+"; sim="+employee.SimId+"; job="+employee.Job+"; uniform="+chosen.Id+"; applied="+employee.UniformApplied);return;
    }
    DelayRetry(business,sim,employee);
   }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("CommunityStaff.Uniform",ex);DelayRetry(business,sim,employee);}
   finally{if(source!=null)source.Uncache();}
  }
  public static List<ResourceKey> UniformKeys(SimDescription sim,StaffJob job)
  {
   List<ResourceKey> result=new List<ResourceKey>();
   if(job==StaffJob.Clean){ResourceKey key;string name;if(ServiceNPCSpecifications.TryGetUniform("Maid",sim.Gender,out key,out name)&&key!=ResourceKey.kInvalidResourceKey)result.Add(key);}
   if(job==StaffJob.Stylist)RoleKeys(sim,Role.RoleType.Stylist,result);
   if(job==StaffJob.Waiter){RoleKeys(sim,Role.RoleType.CafeteriaWaiter,result);RoleKeys(sim,Role.RoleType.Bartender,result);}
   OccupationNames career=job==StaffJob.Chef||job==StaffJob.Waiter?OccupationNames.Culinary:job==StaffJob.Host?OccupationNames.PTDaySpaReceptionist:job==StaffJob.Stylist?OccupationNames.PTDaySpaSpecialist:job==StaffJob.Manager||job==StaffJob.Sales?OccupationNames.Business:OccupationNames.PTGroceryStoreClerk;
   int level=job==StaffJob.Chef||job==StaffJob.Manager?8:job==StaffJob.Sales||job==StaffJob.Waiter?2:1;
   CareerKeys(sim,career,level,result);
   // The shipped part-time grocery/spa rows have no outfits. Keep working
   // role uniforms first, then use actual base-game workwear for these jobs.
   if(job==StaffJob.Host){ResourceKey key;string name;if(ServiceNPCSpecifications.TryGetUniform("Butler",sim.Gender,out key,out name)&&key!=ResourceKey.kInvalidResourceKey&&!result.Contains(key))result.Add(key);CareerKeys(sim,OccupationNames.Business,2,result);}
   if(job==StaffJob.Cashier||job==StaffJob.Restock||job==StaffJob.Craft)CareerKeys(sim,OccupationNames.Culinary,3,result);
   if(job==StaffJob.Stylist)CareerKeys(sim,OccupationNames.Business,1,result);
   return result;
  }
  private static void CareerKeys(SimDescription sim,OccupationNames name,int level,List<ResourceKey> result)
  {Career definition=CareerManager.GetStaticCareer(name);Dictionary<int,CareerLevel> branch;CareerLevel data;if(definition!=null&&definition.CareerLevels.TryGetValue("Base",out branch)&&branch.TryGetValue(level,out data)){ResourceKey key=data.GetCareerUniformKey(sim.Age,sim.Gender);if(key!=ResourceKey.kInvalidResourceKey&&!result.Contains(key))result.Add(key);}}
  private static void RoleKeys(SimDescription sim,Role.RoleType type,List<ResourceKey> result)
  {RoleData role=RoleData.GetDataForCurrentWorld(type,true);if(role==null)return;List<ResourceKey> keys=sim.IsFemale?(sim.Elder?role.FemaleUniformElder:role.FemaleUniform):(sim.Elder?role.MaleUniformElder:role.MaleUniform);if(keys==null||keys.Count==0)keys=sim.IsFemale?role.FemaleUniform:role.MaleUniform;if(keys==null)return;foreach(ResourceKey key in keys)if(key!=ResourceKey.kInvalidResourceKey&&!result.Contains(key))result.Add(key);}
  public static void Stop(){Pending.Clear();Retries.Clear();}
 }
}
