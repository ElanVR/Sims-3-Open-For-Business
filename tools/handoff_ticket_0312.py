from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'modules/ticket_venues/logic/TicketBrowsing.cs';s=p.read_text(encoding='utf8')
 s=s.replace('public InteractionInstance Owner,Receiver;','public InteractionInstance Owner,Receiver;public TicketUse Suspended;')
 s=s.replace('s.Owner=seller;s.Receiver=receiver;','s.Suspended=old as TicketUse;s.Owner=seller;s.Receiver=receiver;')
 s=s.replace('   if(TicketAdmission.PendingUse(v))return;','''   // Native cancellation can leave the old action in its queue until Cleanup.
   // Detach only that known predecessor. Its instance guards then make its
   // delayed finally harmless to the new admission owner and negotiated quote.
   if(v.AdmissionAction!=null&&v.AdmissionAction==s.Suspended){s.Suspended.ReleaseReservation();v.AdmissionAction=null;v.AdmissionPending=false;}
   else if(TicketAdmission.PendingUse(v)){s.Owner=v.AdmissionAction;return;}''')
 p.write_text(s,encoding='utf8')
 p=B/'tests/TicketFlow0312Tests.cs';s=p.read_text(encoding='utf8')
 s=s.replace('var clerk=Guest(s);var seller=new BusinessSocial','sim.InteractionQueue.DelayedCancel=true;TicketUse suspended=use;var clerk=Guest(s);var seller=new BusinessSocial')
 s=s.replace('sim.InteractionQueue.InteractionList.Clear();TicketAdmission.PendingUse(v);TicketBrowsing.Continue(v,seller);use=v.AdmissionAction;','TicketBrowsing.Continue(v,seller);use=v.AdmissionAction;Check(use!=suspended&&v.AdmissionPending,"delayed native cancellation permits a new owned ticket");suspended.Cleanup();Check(v.AdmissionAction==use&&v.AdmissionPending,"old late Cleanup cannot release successor admission");sim.InteractionQueue.DelayedCancel=false;')
 s=s.replace('public bool Fail;public int Cancelled;','public bool Fail,DelayedCancel;public int Cancelled;').replace('if(InteractionList.Remove(i))Cancelled++;','if(InteractionList.Contains(i)){Cancelled++;if(!DelayedCancel)InteractionList.Remove(i);}')
 p.write_text(s,encoding='utf8')
if __name__=='__main__':main()
