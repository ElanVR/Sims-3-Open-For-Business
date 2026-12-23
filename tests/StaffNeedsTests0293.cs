using System;
using System.IO;
using System.Xml.Serialization;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Core;
class StaffNeedsTests0293 {
 static int Checks;
 static void Check(bool ok,string why){Checks++;if(!ok)throw new Exception(why);}
 static string Save(StaffData e){StringWriter w=new StringWriter();new XmlSerializer(typeof(StaffData)).Serialize(w,e);return w.ToString();}
 static void Main(){
  BusinessData b=new BusinessData();StaffData e=new StaffData{SimId=1,Job=StaffJob.Sales,HourlyWage=50,WorkPressureUntil=30,OnBreak=false,NextConditionsReview=77,Manager=true};Sim worker=new Sim{LotCurrent=new Lot()};
  Registry.Talent.Experience[(int)BadgeKind.Sales]=999;Registry.Talent.Experience[(int)BadgeKind.Cashier]=333;Registry.Talent.Experience[(int)BadgeKind.Restock]=0;Registry.Talent.Experience[(int)BadgeKind.Cosmetology]=666;
  Check(EmployeeNeeds.JobBadge(e)==3,"existing badge lookup still reads assigned Sales gold");
  Check(EmployeeNeeds.JobBadge(e,StaffJob.Restock)==0,"prospective duty reads Restock experience independently");
  Check(EmployeeNeeds.JobBadge(e,StaffJob.Cashier)==1,"prospective Cashier uses Cashier bronze");
  Check(EmployeeNeeds.JobBadge(e,StaffJob.Stylist)==2,"prospective Stylist uses Cosmetology silver");
  Check(EmployeeNeeds.JobBadge(e,StaffJob.Clean)==0,"unbadged duty keeps original zero contribution");
  // Owner absent; normal wages; gold Sales tolerates social=-75, no Restock badge does not.
  worker.Motives.Values[(int)CommodityKind.Social]=-75;string original=Save(e);
  Check(!EmployeeNeeds.MustStop(worker,b,e,60),"worker remains fit for existing Sales duty");
  Check(EmployeeNeeds.MustStopForJob(worker,b,e,60,StaffJob.Restock),"same worker must not receive proposed Restock duty causing instant break");
  Check(Save(e)==original,"prospective evaluation writes no persisted task, break, pressure or review state");
  foreach(StaffJob current in new[]{StaffJob.Sales,StaffJob.Cashier,StaffJob.Restock,StaffJob.Stylist,StaffJob.Clean}){
   e.Job=current;
   foreach(double now in new[]{0.0,30.0,60.0})foreach(bool ownerPresent in new[]{false,true})foreach(int wage in new[]{0,3,6})foreach(float social in new[]{-99f,-75f,0f,100f}){
    SignRules.Wage=wage;worker.LotCurrent.Sims.Clear();if(ownerPresent)worker.LotCurrent.Sims.Add(new Sim{IsSelectable=true,Owns=true});worker.Motives.Values[(int)CommodityKind.Social]=social;string saved=Save(e);
    bool assigned=EmployeeNeeds.MustStop(worker,b,e,now);bool proposed=EmployeeNeeds.MustStopForJob(worker,b,e,now,current);
    Check(assigned==proposed,"same duty preserves existing needs result for wage/owner/pressure/motive matrix");
    Check(Save(e)==saved,"all evaluations preserve staff fields");
    double pressure=Math.Max(0,e.WorkPressureUntil-now);
    float[] motives={100,100,100,100,social,100,100};
    bool expected=EmployeeNeedsRules.MustStop(motives,EmployeeNeedsRules.Modifier(wage,EmployeeNeeds.JobBadge(e),ownerPresent,pressure));
    Check(assigned==expected,"old wrapper retains original rules without changing threshold");
   }
  }
  Check(EmployeeNeeds.MustStopForJob(null,b,e,60,StaffJob.Restock),"null Sim remains unavailable");worker.Motives=null;
  Check(EmployeeNeeds.MustStopForJob(worker,b,e,60,StaffJob.Restock),"missing motives remains unavailable");
  Console.WriteLine(Checks+" prospective duty needs checks passed; unchanged production EmployeeNeeds/model/rules with simulated motives/world/wage lookup.");
 }
}
