using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Situations;
namespace Elanvr.OpenForBusiness
{
 public static class TicketDates
 {
  // TS2 7FFA8BDF:101F: a selectable buyer also subscribes their date,
  // using that companion's own budget, without printing a second ticket.
  public static void Subscribe(VisitData buyer,TicketMachine machine,int rate)
  {
   Sim actor=buyer.Sim;if(actor==null||!actor.IsSelectable)return;
   GroupingSituation group=actor.GetSituationOfType<GroupingSituation>();if(group==null||!group.RomanticGrouping||group.Count!=2||group.Participants==null)return;
   foreach(Sim partner in group.Participants)if(partner!=actor&&partner!=null&&!partner.HasBeenDestroyed&&partner.LotCurrent==actor.LotCurrent&&!TicketAdmission.Exempt(partner,buyer.Business)){
    BusinessSession session=Market.Session(buyer.Business,true);VisitData visit=Market.Visit(partner,buyer.Business)??(partner.IsSelectable?session.AdmitPlayer(partner):session.Admit(partner));if(visit==null||visit.AdmissionTicket!=0)continue;
    if(TicketAdmission.Subscribe(visit,machine,rate))Bootstrap.Trace("TICKET_DATE_SUBSCRIBED; buyer="+buyer.SimId+"; companion="+visit.SimId+"; rate="+rate);
   }
  }
 }
}
