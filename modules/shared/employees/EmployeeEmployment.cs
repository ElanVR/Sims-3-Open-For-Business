using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Careers;
using Sims3.SimIFace;
namespace Elanvr.OpenForBusiness
{
 // A hired employee cannot also keep a career assigned later by world
 // progression. Use the same virtual resignation API as the hiring flow.
 public static class EmployeeEmployment
 {
  private sealed class Pending{public Occupation Job;public int Generation;public double RetryAt;}
  [Persistable(false)]private static readonly Dictionary<ulong,Pending> Exits=new Dictionary<ulong,Pending>();
  public static bool Ensure(BusinessData business,StaffData employee)
  {
   if(!Bootstrap.Ready||ModRemoval.InProgress||business==null||business.PublicCommunity||employee==null||employee.Quit||!business.Employees.Contains(employee))return true;
   SimDescription description=SimDescription.Find(employee.SimId);Sim sim=description==null?null:description.CreatedSim;
   if(description==null||description.IsDead||description.Household==null)return true;
   // 0.38.39: the formal post (EmployeeOccupation) is the employee's job, so story progression no longer sees him
   // unemployed. A Sim of the owning household or one the player controls keeps a career of his own and only gets
   // the post when he has none.
   Occupation job=description.Occupation;
   if(job==null||job is EmployeeOccupation){Exits.Remove(employee.SimId);EmployeeOccupation.Assign(description,business);return true;}
   if(description.Household==Registry.Household(business)||sim!=null&&sim.IsSelectable)return true;
   // Dream-job offer (owner decides) or retirement (he leaves): EmployeeOffers.
   if(EmployeeOffers.Handle(business,employee,description,job)){Exits.Remove(employee.SimId);return false;}
   Pending pending;if(Exits.TryGetValue(employee.SimId,out pending)&&pending.Generation==Bootstrap.Generation&&pending.Job==job&&Bootstrap.Now<pending.RetryAt)return false;
   int generation=Bootstrap.Generation;Exits[employee.SimId]=new Pending{Job=job,Generation=generation,RetryAt=Bootstrap.Now+10};
   bool requested=EmployeeRecruitment.ReleaseOccupation(description);
   if(generation!=Bootstrap.Generation||!Bootstrap.Ready)return false;
   bool done=description.Occupation==null;if(done){Exits.Remove(employee.SimId);EmployeeOccupation.Assign(description,business);}
   Bootstrap.Trace("EMPLOYEE_JOB_EXCLUSIVITY; lot="+business.LotId+"; sim="+employee.SimId+"; career="+job.GetType().FullName+"; requested="+requested+"; released="+done);
   return done;
  }
  public static void Maintain(BusinessData business)
  {if(business==null||business.PublicCommunity)return;foreach(StaffData employee in new List<StaffData>(business.Employees))Ensure(business,employee);}
  public static void Stop(){Exits.Clear();EmployeeOccupation.Stop();EmployeeOffers.Stop();}
 }
}
