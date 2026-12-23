from edit_ticket_0312 import edit
def main():
 f='modules/shared/socials/BusinessSocial.cs'
 edit(f,'[Persistable(false)]private VisitData mRetailVisit;','[Persistable(false)]private VisitData mTicketVisit;[Persistable(false)]private VisitData mRetailVisit;')
 edit(f,'RetailConsideration.SalesReady(mRetailVisit,this);','RetailConsideration.SalesReady(mRetailVisit,this);TicketBrowsing.SalesReady(mTicketVisit,this);')
 edit(f,'offer=RetailConsideration.Considering(v)||dining;','offer=RetailConsideration.Considering(v)||dining||TicketAdmission.Considering(v);')
 edit(f,'if(Action==Mode.Show)return !dining&&','if(Action==Mode.Show)return !dining&&!TicketAdmission.Considering(v)&&')
 edit(f,'mRetailVisit=Market.Visit(Target);mRetailReceipt=', 'VisitData candidate=Market.Visit(Target);if(TicketBrowsing.BeginSales(candidate,this,receiver))mTicketVisit=candidate;else mRetailVisit=candidate;mRetailReceipt=')
 edit(f,'bool accepted=CustomerAttention.Apply(Actor,Target,v,def.Action,suggested,this);','bool accepted=mTicketVisit!=null?TicketBrowsing.ApplySales(Actor,Target,v,def.Action,this):CustomerAttention.Apply(Actor,Target,v,def.Action,suggested,this);')
 edit(f,'finally{RetailConsideration.End(mRetailVisit,this);','finally{TicketBrowsing.Continue(mTicketVisit,this);RetailConsideration.End(mRetailVisit,this);')
 edit(f,'global::Elanvr.OpenForBusiness.OFBLocalization.Text("Menú del restaurante"):v.Stock==null','global::Elanvr.OpenForBusiness.OFBLocalization.Text("Menú del restaurante"):TicketAdmission.Considering(v)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Electrón-Ticket"):v.Stock==null')
 f='modules/core/business/BusinessSession.cs'
 edit(f,'&&RetailConsideration.Considering(v))return v;','&&(RetailConsideration.Considering(v)||TicketAdmission.Considering(v)))return v;')
 f='modules/ticket_venues/logic/TicketAdmission.cs'
 edit(f,'return v!=null&&v.AdmissionDeciding&&!v.AdmissionAccepted;','return TicketBrowsing.Considering(v);')
 # An admission decision is independent of a merchandise receipt. Finish or
 # revoke it explicitly; do not leave a sales owner in the static dictionary.
 edit(f,'public static void End(VisitData v){v.AdmissionAccepted=false;','public static void End(VisitData v){TicketBrowsing.Forget(v);v.AdmissionAccepted=false;')
 edit('modules/retail/logic/CommercialBusiness.cs','public static void Stop(){Bound.Clear();','public static void Stop(){Bound.Clear();TicketBrowsing.Stop();')
 edit('modules/core/business/BusinessSession.cs','            RetailConsideration.Forget(v);CustomerIndicators.Hide(v);','            RetailConsideration.Forget(v);TicketBrowsing.Forget(v);CustomerIndicators.Hide(v);')
 f='modules/core/diagnostics/OFBDebug.cs'
 edit(f,'; rank="+b.Rank+"; lastManagerScan=', '; ticketControlled="+b.TicketAdmissionEnabled+"; admissionEnabled="+b.AdmissionEnabled+"; admissionHourly="+b.AdmissionHourly+"; admissionBase="+b.AdmissionBaseRate+"; rank="+b.Rank+"; lastManagerScan=')
 edit(f,'            foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null', '''            foreach(Sims3.Gameplay.Objects.ElanvrBusiness.TicketMachine machine in Sims3.Gameplay.Queries.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.TicketMachine>())if(machine!=null&&!machine.HasBeenDestroyed){
                Row("TICKET_MACHINE; object="+machine.ObjectId,"lot="+(machine.LotCurrent==null?0:machine.LotCurrent.LotId)+"; enabled="+machine.Enabled+"; configured="+machine.Configured+"; inWorld="+machine.InWorld+"; inUse="+machine.InUse+"; available="+machine.AvailableTo(null),full,seen);
            }
            foreach(Sim sim in Sims3.Gameplay.Queries.GetObjects<Sim>())if(sim!=null''')
 print('Ticket visitors, social handoff, diagnostics and teardown integrated')
if __name__=='__main__':main()
