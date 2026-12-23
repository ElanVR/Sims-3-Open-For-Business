"""Apply reviewed in-place source edits, preserving compatibility hard links."""
from pathlib import Path
import shutil,json
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/ticket_flow_0_30_12')
def edit(file,old,new):
 p=B/file;s=p.read_text(encoding='utf8');assert old in s,(file,old[:90]);p.write_text(s.replace(old,new),encoding='utf8')
def main():
 (O/'baseline').mkdir(parents=True,exist_ok=True);(O/'candidate').mkdir(exist_ok=True)
 before=Path('D:/TS3_Modding_Build/OFB/shadow_streams_0_30_11')
 if not (O/'baseline/compile_manifest.json').exists():
  shutil.copyfile(before/'compile_manifest.json',O/'baseline/compile_manifest.json')
  shutil.copytree(before/'sources/src',O/'baseline/src',dirs_exist_ok=True)
  shutil.copyfile(before/'candidate/Elanvr_OpenForBusiness_TS3.package',O/'baseline/Elanvr_OpenForBusiness_TS3.package')
 edit('modules/core/business/BusinessSession.cs','            CustomerWindowShopping.Tick(this);','            CustomerWindowShopping.Tick(this);\n            TicketVisitors.Observe(this);')
 edit('modules/core/business/BusinessSession.cs','v.AdmissionAccepted=Business.AdmissionEnabled;','v.AdmissionAccepted=Business.AdmissionEnabled&&!Business.TicketAdmissionEnabled;')
 edit('modules/core/business/MixedBusiness.cs','visit.AdmissionAccepted=visit.Business.AdmissionEnabled&&','visit.AdmissionAccepted=visit.Business.AdmissionEnabled&&(!visit.Business.TicketAdmissionEnabled||visit.AdmissionTicket!=0)&&')
 f='modules/ticket_venues/logic/TicketAdmission.cs'
 edit(f,'if(PendingUse(v)||BusinessSession.HasPendingInteraction(sim))return false;','if(PendingUse(v)||TicketBrowsing.Selling(v))return false;')
 edit(f,'if(machine!=null)Queue(v,machine);v.NextAction=now+2;','if(machine!=null&&TicketVisitors.Prepare(v))Queue(v,machine);v.NextAction=now+2;')
 edit(f,'if(queued)v.AdmissionLeaving=false;return queued;','if(queued)v.AdmissionLeaving=false;Bootstrap.Trace("TICKET_QUEUED; sim="+v.SimId+"; machine="+machine.ObjectId+"; accepted="+queued);return queued;')
 edit(f,'Visit.Business.Open&&Visit.Business.AdmissionEnabled&&Target!=null','Visit.Business.Open&&Visit.Business.AdmissionEnabled&&Visit.AdmissionTicket==0&&Target!=null')
 a='     CustomerBrain brain=CustomerBehaviour.Brain(visit);visit.AdmissionDeciding=true;brain.NewProduct(quotedRate,Math.Max(1,visit.Business.AdmissionBaseRate));brain.Interest=(int)CustomerRules.InitialInterest(quotedRate,visit.Business.AdmissionBaseRate,brain.Shopping,Actor.Motives.GetValue(CommodityKind.Hunger),visit.Business.Customer(visit.SimId).Loyalty,0,false,visit.Business.BestOfTheBest,RandomUtil.GetInt(1,10),RandomUtil.RandomChance(50));Actor.LoopIdle();\n     for(int n=0;n<15&&Current&&brain.Interest<99;n++){CustomerIndicators.Refresh(visit);if(!DoTimedLoop(1,ExitReason.Default))return false;brain.Interest=(int)CustomerRules.AdvanceInterest(brain.Interest,visit.Business.AdmissionHourly,visit.Business.AdmissionBaseRate,n+1,brain.Shopping,0,visit.Business.Customer(visit.SimId).Loyalty,0,false,0);}\n     declined=Current&&brain.Interest<99;brain.DecisionRecorded=true;visit.AdmissionDeciding=false;CustomerIndicators.Hide(visit);if(declined||!Current)return false;'
 b='''     // Custom Route precedes TS2 Browse's meter, while the printing slot
     // remains unclaimed until CT Subscribe. Never decide at the lot entrance.
     if(!Actor.RouteToObjectRadius(Target,2f)||!Current)return false;
     Actor.LookAtManager.SetInteractionLookAt(Target,30,LookAtJointFilter.TorsoBones|LookAtJointFilter.HeadBones);
     if(!TicketBrowsing.Begin(visit,Target,this))return false;CustomerBrain brain=CustomerBehaviour.Brain(visit);Actor.LoopIdle();
     while(Current&&brain.BrowseCycles<15&&brain.Interest<99){CustomerIndicators.Refresh(visit);if(!DoTimedLoop(1,ExitReason.Default))return false;TicketBrowsing.Advance(visit,this);}
     declined=Current&&brain.Interest<99;brain.DecisionRecorded=true;visit.AdmissionDeciding=false;CustomerIndicators.Hide(visit);if(declined){CustomerReview.Change(visit,-50);return false;}if(!Current)return false;'''
 edit(f,a,b)
 edit(f,'    quotedRate=visit.Business.AdmissionHourly;Bootstrap.Trace','    Actor.LookAtManager.ClearInteractionLookAt();quotedRate=TicketBrowsing.AcceptedRate(visit,visit.Business.AdmissionHourly);Bootstrap.Trace')
 edit(f,'Accepted=TicketAdmission.Subscribe(visit,Target,quotedRate);return Accepted;','Accepted=TicketAdmission.Subscribe(visit,Target,quotedRate);if(Accepted)TicketDates.Subscribe(visit,Target,quotedRate);return Accepted;')
 edit(f,'if(live){foreach(GameObject prop','if(live){Actor.LookAtManager.ClearInteractionLookAt();foreach(GameObject prop')
 edit(f,'if(visit.AdmissionAction==this)CustomerBehaviour.Brain(visit).NewProduct(0,0);','TicketBrowsing.End(visit,this);')
 edit('modules/core/lifecycle/Bootstrap.cs','0.30.11','0.30.12')
 print('Ticket runtime edits applied in place')
if __name__=='__main__':main()
