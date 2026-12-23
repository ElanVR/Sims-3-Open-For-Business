from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(file,old,new):
 p=B/file;s=p.read_text(encoding='utf8');assert old in s,(file,old[:100]);p.write_text(s.replace(old,new),encoding='utf8')
def main():
 f='ui/business_hud/scripts/BusinessUI.cs'
 at='        public static void PhoneAction(Sim actor,int command)'
 helper='''        // Immediate creation from phone or a business fixture follows one
        // registration, price, opening and HUD sequence. Create alone is neutral.
        public static bool StartBusiness(Sim actor,Lot lot)
        {
            if(!Bootstrap.Ready||actor==null||lot==null||actor.LotCurrent!=lot)return false;
            BusinessData business=Market.Create(actor,lot,BusinessKind.Retail,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio de {0}",actor.SimDescription.FullName));if(business==null)return false;
            Market.SetPriceBand(business,3,false);if(!Market.SetOpen(business,true))return false;
            BusinessHud.Show(actor,business);Bootstrap.Trace("BUSINESS_STARTED; lot="+business.LotId+"; owner="+business.OwnerSimId+"; open="+business.Open);return true;
        }
'''
 edit(f,at,helper+at)
 edit(f,'b=Market.Create(actor,actor.LotHome,BusinessKind.Retail,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio de {0}",actor.SimDescription.FullName));if(b==null)return;Market.SetPriceBand(b,3,false);Market.SetOpen(b,true);BusinessHud.Show(actor,b);return;','StartBusiness(actor,actor.LotHome);return;')
 f='modules/retail/logic/CommercialBusiness.cs'
 edit(f,'if(def.Action==Command.Create){b=Market.Create(Actor,Target.LotCurrent,BusinessKind.Venue,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio de {0}",Actor.FullName));if(b==null)return false;CommercialBusiness.Bind(Target);return true;}','if(def.Action==Command.Create)return BusinessUI.StartBusiness(Actor,Target.LotCurrent);')
 edit(f,'b.AdmissionFreeList.Add(selected.SimDescriptionId);VisitData guest=','b.AdmissionFreeList.Add(selected.SimDescriptionId);if(b.AdmissionRefusals!=null)b.AdmissionRefusals.Remove(selected.SimDescriptionId);VisitData guest=')
 edit('modules/core/business/BusinessModel.cs','public List<ulong> AdmissionFreeList=new List<ulong>();','public List<ulong> AdmissionFreeList=new List<ulong>();public List<ulong> AdmissionRefusals=new List<ulong>();')
 f='modules/ticket_venues/logic/TicketAdmission.cs'
 old='  public static void RefreshFreeList(BusinessData business)'
 methods='''  // A refusal belongs to this physical visit, including the journey out.
  // Keep it in the persisted business graph until the Sim actually leaves.
  public static bool RefusedHere(BusinessData business,ulong id){return business!=null&&business.AdmissionRefusals!=null&&business.AdmissionRefusals.Contains(id);}
  public static bool Refuse(VisitData visit)
  {
   if(visit==null)return false;bool first=!visit.AdmissionLeaving;visit.AdmissionLeaving=true;
   if(visit.Sim!=null&&!visit.Sim.IsSelectable){if(visit.Business.AdmissionRefusals==null)visit.Business.AdmissionRefusals=new List<ulong>();if(visit.Business.AdmissionRefusals.Contains(visit.SimId))first=false;else visit.Business.AdmissionRefusals.Add(visit.SimId);}
   if(first)Bootstrap.Trace("TICKET_DECLINED; sim="+visit.SimId+"; lot="+visit.Business.LotId+"; leaving=true");return first;
  }
'''
 edit(f,old,methods+old)
 edit(f,'if(business.AdmissionFreeList==null||business.AdmissionFreeList.Count==0)return;','if((business.AdmissionFreeList==null||business.AdmissionFreeList.Count==0)&&(business.AdmissionRefusals==null||business.AdmissionRefusals.Count==0))return;')
 edit(f,'foreach(ulong id in new List<ulong>(business.AdmissionFreeList))if(!present.Contains(id))business.AdmissionFreeList.Remove(id);','if(business.AdmissionFreeList!=null)foreach(ulong id in new List<ulong>(business.AdmissionFreeList))if(!present.Contains(id))business.AdmissionFreeList.Remove(id);if(business.AdmissionRefusals!=null)foreach(ulong id in new List<ulong>(business.AdmissionRefusals))if(!present.Contains(id))business.AdmissionRefusals.Remove(id);')
 edit(f,'if(!Controlled(business)||!business.AdmissionEnabled||Exempt(sim,business))return true;','if(!Controlled(business)||!business.AdmissionEnabled||Exempt(sim,business))return true;if(sim==null||!sim.IsSelectable&&RefusedHere(business,sim.SimDescription.SimDescriptionId))return false;')
 edit(f,'if(visit==null)return false;if(Exempt(visit)','if(visit==null||visit.AdmissionLeaving&&!sim.IsSelectable)return false;if(Exempt(visit)')
 edit(f,'if(v==null||v.Sim==null||v.AdmissionPending||machine==null','if(v==null||v.Sim==null||!v.Sim.IsSelectable&&(v.AdmissionLeaving||RefusedHere(v.Business,v.SimId))||v.AdmissionPending||machine==null')
 old='   if(v.AdmissionLeaving){if(v.BasketCount>0||v.DiningParty!=null)return true;session.Remove(v,!sim.IsSelectable);return false;}\n'
 edit(f,old,'')
 edit(f,'   if(Exempt(v)){','   if(v.AdmissionLeaving){if(v.BasketCount>0||v.DiningParty!=null)return true;session.Remove(v,!sim.IsSelectable);return false;}\n   if(Exempt(v)){')
 edit(f,'CustomerReview.Change(v,-50);End(v);v.AdmissionLeaving=true;','if(Refuse(v))CustomerReview.Change(v,-50);End(v);')
 edit(f,'declined){CustomerReview.Change(visit,-50);return false;}','declined){if(TicketAdmission.Refuse(visit))CustomerReview.Change(visit,-50);return false;}')
 edit(f,'bool live=Bootstrap.Ready&&Generation==Bootstrap.Generation;','bool live=Bootstrap.Ready&&Generation==Bootstrap.Generation;bool owned=visit.AdmissionAction==this;')
 edit(f,'if(!Accepted&&live){visit.AdmissionLeaving=declined;visit.NextAction=Bootstrap.Now+2;','if(!Accepted&&live&&owned){if(declined)TicketAdmission.Refuse(visit);visit.NextAction=Bootstrap.Now+2;')
 # Successful explicit player purchase can override a previously declined entry.
 edit(f,'v.AdmissionRate=quotedRate;v.AdmissionTicket=','if(v.Business.AdmissionRefusals!=null)v.Business.AdmissionRefusals.Remove(v.SimId);v.AdmissionRate=quotedRate;v.AdmissionTicket=')
 f='modules/ticket_venues/logic/TicketVisitors.cs'
 edit(f,'TicketAdmission.Exempt(sim,session.Business)||','TicketAdmission.Exempt(sim,session.Business)||TicketAdmission.RefusedHere(session.Business,sim.SimDescription.SimDescriptionId)||')
 f='modules/core/business/BusinessSession.cs'
 edit(f,'Business.Employee(sim.SimDescription.SimDescriptionId)!=null)return null;','Business.Employee(sim.SimDescription.SimDescriptionId)!=null||TicketAdmission.RefusedHere(Business,sim.SimDescription.SimDescriptionId))return null;')
 edit(f,'description.AssignedRole!=null)continue;','description.AssignedRole!=null||TicketAdmission.RefusedHere(Business,description.SimDescriptionId))continue;')
 edit('modules/core/lifecycle/Bootstrap.cs','0.30.12','0.30.13')
 print('Common business start, terminal admission refusal and guarded delayed cleanup applied in place')
if __name__=='__main__':main()
