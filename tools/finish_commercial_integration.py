"""One-time source integration; kept as an auditable change recipe."""
from pathlib import Path
B=Path(__file__).resolve().parents[1]
def edit(file,old,new):
 p=B/file;s=p.read_text(encoding='utf8');assert old in s,(file,old);p.write_text(s.replace(old,new,1),encoding='utf8')
def main():
 edit('src/BusinessSession.cs','public bool AdmissionAccepted,AdmissionPending,AdmissionLeaving;','public bool AdmissionAccepted,AdmissionLeaving;[Persistable(false)]public bool AdmissionPending;')
 edit('src/BusinessSession.cs','Sim sim=visit.Sim;if(sim!=null)MixedBusiness.RecoverVisit(visit);','TicketAdmission.Recover(visit);Sim sim=visit.Sim;if(sim!=null)MixedBusiness.RecoverVisit(visit);')
 edit('src/BusinessSession.cs','if(v.Completed){if(!HasPendingInteraction(sim)){if(Business.AdmissionEnabled','if(v.Completed){if(TicketAdmission.Controlled(Business)&&v.AdmissionTicket!=0&&!v.AdmissionLeaving){if(!HasPendingInteraction(sim)&&CustomerBehaviour.ResumeShopping(v)){v.PaidService=false;v.Activity=CustomerActivity.None;}continue;}if(!HasPendingInteraction(sim)){if(Business.AdmissionEnabled')
 edit('src/Interactions.cs','if(visit==null||!MixedBusiness.CanShop(Actor,b)','if(visit==null||!TicketAdmission.Gate(Actor,b)||!MixedBusiness.CanShop(Actor,b)')
 edit('src/Interactions.cs','if(current!=null&&current.AdmissionAccepted){','if(TicketAdmission.Controlled(b)){if(current!=null&&current.AdmissionAccepted&&current.AdmissionTicket!=0){TicketAdmission.End(current);current.AdmissionLeaving=true;return true;}TicketAdmission.Gate(Actor,b);return false;}if(current!=null&&current.AdmissionAccepted){')
 edit('src/ClothingInteractions.cs','BusinessSession session=Market.Session(Registry.ForStock(stock),true);visit=session.AdmitPlayer(Actor);','BusinessSession session=Market.Session(Registry.ForStock(stock),true);if(!TicketAdmission.Gate(Actor,Registry.ForStock(stock)))return false;visit=session.AdmitPlayer(Actor);')
 edit('src/RestaurantInteractions.cs','if(action==Command.BeSeated||action==Command.BeSeatedGroup){List<Sim>','if(action==Command.BeSeated||action==Command.BeSeatedGroup){if(!TicketAdmission.Gate(Actor,b))return false;List<Sim>')
 edit('src/Market.cs','visit.Stock=null;obj.RemoveInteractionByType(Browse.Singleton);','visit.Stock=null;CommercialBusiness.RemovedVehicle(stock,obj);obj.RemoveInteractionByType(Browse.Singleton);')
 edit('src/Market.cs','obj.SetForward(s.Forward);placed=obj.LotCurrent==Registry.Lot(Registry.ForStock(s));return placed;','obj.SetForward(s.Forward);placed=obj.LotCurrent==Registry.Lot(Registry.ForStock(s));if(placed)CommercialBusiness.PlacedVehicle(s,obj);return placed;')
 edit('tools/build_commercial_animations.py',"'ticket','Hand',age,duration,'r_hand_grip'","'ticket',age+'Hand',age,duration,'r_hand_grip'")
 edit('tools/build_commercial_animations.py',"'printed','Slot',age,duration","'printed',age+'Slot',age,duration")
if __name__=='__main__':main()
