from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/ticket_flow_0_30_12');CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
NAMES=['TicketAdmission','TicketVisitors','TicketBrowsing','TicketDates','CustomerRules','CustomerSalesRules','OriginalCustomerTuning','TicketAdmissionRules','Transaction']
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def member(source,label):
 a=source.index(label);z=source.index('{',a)+1;depth=1
 while depth:depth+=(source[z]=='{')-(source[z]=='}');z+=1
 return source[a:z]
def main():
 out=O/'tests';out.mkdir(exist_ok=True)
 social=(B/'src/BusinessSocial.cs').read_text(encoding='utf8');host=out/'SocialProduction.cs'
 host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public partial class BusinessSocial{'+member(social,'protected override SocialInteractionB CreateSocialB(')+member(social,'protected override bool OnBeginSocialInteractionDone(')+'}}',encoding='utf8')
 files=[B/'src'/(n+'.cs')for n in NAMES]+[B/'tests/TicketFlow0312Tests.cs',host];exe=out/'TicketFlow0312Tests.exe'
 p=subprocess.run([CSC,'/nologo','/out:'+str(exe)]+list(map(str,files)),capture_output=True,text=True);assert p.returncode==0,p.stdout+p.stderr
 p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout+p.stderr);assert p.returncode==0
 # The old control admitted nobody arriving independently. Prove the behavioral
 # scenario actually rejects that implementation rather than just its spelling.
 visitors=(B/'src/TicketVisitors.cs').read_text(encoding='utf8');a=visitors.index('   foreach(Sim sim in session.Lot.GetSims())');bad=visitors[:a]+'   foreach(Sim sim in new Sim[0])'+visitors[a+len('   foreach(Sim sim in session.Lot.GetSims())'):];mutant=out/'NoVisitorDiscovery.cs';mutant.write_text(bad,encoding='utf8')
 negexe=out/'NoVisitorDiscovery.exe';args=[str(mutant)if q.name=='TicketVisitors.cs'else str(q)for q in files];n=subprocess.run([CSC,'/nologo','/out:'+str(negexe)]+args,capture_output=True,text=True);assert n.returncode==0,n.stdout+n.stderr;n=subprocess.run([str(negexe)],capture_output=True,text=True);assert n.returncode!=0 and 'independent on-lot guest'in n.stdout+n.stderr
 negatives=[dict(name='missing_visitor_discovery',output=n.stdout+n.stderr)]
 admission=(B/'src/TicketAdmission.cs').read_text(encoding='utf8');browsing=(B/'src/TicketBrowsing.cs').read_text(encoding='utf8')
 cases=[('old_0_30_11_admission','TicketAdmission.cs',(O/'baseline/src/TicketAdmission.cs').read_text(encoding='utf8'),'browse approaches machine'),
        ('wait_for_all_autonomy','TicketAdmission.cs',admission.replace('if(PendingUse(v)||TicketBrowsing.Selling(v))return false;','if(PendingUse(v)||TicketBrowsing.Selling(v)||BusinessSession.HasPendingInteraction(sim))return false;'),'ordinary autonomy yields'),
        ('late_native_cancel_blocks_resume','TicketBrowsing.cs',browsing.replace('if(v.AdmissionAction!=null&&v.AdmissionAction==s.Suspended){s.Suspended.ReleaseReservation();v.AdmissionAction=null;v.AdmissionPending=false;}\n   else if(TicketAdmission.PendingUse(v)){s.Owner=v.AdmissionAction;return;}','if(TicketAdmission.PendingUse(v))return;'),'delayed native cancellation permits')]
 for label,name,source,failure in cases:
  folder=out/label;folder.mkdir(exist_ok=True);target=folder/name;target.write_text(source,encoding='utf8');binary=folder/'Test.exe'
  args=[str(target)if q.name==name else str(q)for q in files];n=subprocess.run([CSC,'/nologo','/out:'+str(binary)]+args,capture_output=True,text=True);assert n.returncode==0,n.stdout+n.stderr;n=subprocess.run([str(binary)],capture_output=True,text=True);assert n.returncode!=0 and failure in n.stdout+n.stderr,(label,n.stdout,n.stderr);negatives.append(dict(name=label,output=n.stdout+n.stderr))
 result=dict(status='PASS',output=p.stdout,negative_controls=len(negatives),negative_results=negatives,native_game_executed=False,sources={str(q):sha(q)for q in files+[B/'src/BusinessSocial.cs']})
 (O/'flow_verification.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('Ticket flow regression and missing-discovery negative control PASS')
if __name__=='__main__':main()
