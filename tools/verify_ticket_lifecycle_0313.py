from pathlib import Path
import sys,subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B/'tools'))
from prepare_ticket_lifecycle_0313 import O,sha
from verify_ticket_flow_0312 import NAMES,member,CSC
def caller(source):
 at=source.index('if(def.Action==Command.Create)',source.index('  protected override bool Run()'));end=source.index('\n',at)
 statement=source[at:end]
 return 'using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;namespace Elanvr.OpenForBusiness{public static class CommercialCreationProbe{enum Command{Create}class Definition{public Command Action;}public static bool Run(Sim Actor,GameObject Target){BusinessData b=null;Definition def=new Definition{Action=Command.Create};'+statement+'return false;}}}'
def main():
 out=O/'tests';social=(B/'src/BusinessSocial.cs').read_text(encoding='utf8');ui=(B/'src/BusinessUI.cs').read_text(encoding='utf8');control=(B/'src/CommercialBusiness.cs').read_text(encoding='utf8')
 host=out/'ProductionEntrypoints.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Socializing;using Sims3.Gameplay.Utilities;using Sims3.SimIFace;using Sims3.UI;namespace Elanvr.OpenForBusiness{public partial class BusinessSocial{'+member(social,'protected override SocialInteractionB CreateSocialB(')+member(social,'protected override bool OnBeginSocialInteractionDone(')+'}public static partial class BusinessUI{'+member(ui,'public static bool StartBusiness(')+member(ui,'public static void PhoneAction(')+'}}',encoding='utf8')
 direct=out/'DirectCreation.cs';direct.write_text(caller(control),encoding='utf8')
 tick=out/'CommercialTick.cs';tick.write_text('using System.Collections.Generic;using Sims3.Gameplay.Objects.ElanvrBusiness;namespace Elanvr.OpenForBusiness{public static partial class CommercialBusiness{'+member(control,'public static void Tick(')+'}}',encoding='utf8')
 files=[B/'src'/(n+'.cs')for n in NAMES]+[B/'tests/TicketFlow0312Tests.cs',B/'tests/TicketLifecycle0313Tests.cs',host,direct,tick]
 def run(label,replacements=None):
  folder=out/label;folder.mkdir(exist_ok=True);args=[]
  for file in files:
   if replacements and file.name in replacements:
    path=folder/file.name;path.write_text(replacements[file.name],encoding='utf8');args.append(str(path))
   else:args.append(str(file))
  exe=folder/'Tests.exe';r=subprocess.run([CSC,'/nologo','/main:TicketLifecycle0313Tests','/out:'+str(exe)]+args,capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe)],capture_output=True,text=True)
 r=run('production');print(r.stdout+r.stderr);assert r.returncode==0
 before=(O/'baseline/sources/src/CommercialBusiness.cs').read_text(encoding='utf8');admission=(B/'src/TicketAdmission.cs').read_text(encoding='utf8')
 cases=[('closed_direct_registration',{'DirectCreation.cs':caller(before)},'machine creation matches phone'),('no_physical_refusal_record',{'TicketAdmission.cs':admission.replace('return business!=null&&business.AdmissionRefusals!=null&&business.AdmissionRefusals.Contains(id);','return false;')},'rejection records terminal physical visit'),('old_unscoped_finally',{'TicketAdmission.cs':admission.replace('if(!Accepted&&live&&owned){if(declined)TicketAdmission.Refuse(visit);','if(!Accepted&&live){visit.AdmissionLeaving=declined;')},'late cleanup cannot change successor departure')]
 cases += [('missing_departure_cleanup_without_machines',{'CommercialTick.cs':tick.read_text(encoding='utf8').replace('TicketAdmission.RefreshFreeList(b);','')},'removing last machine still clears refusal'),('ownership_captured_before_native_exit',{'TicketAdmission.cs':admission.replace('bool owned=false;','bool owned=visit.AdmissionAction==this;').replace('ReleaseReservation();owned=visit.AdmissionAction==this;ReleaseVisit();','ReleaseReservation();ReleaseVisit();')},'yielding StandardExit cannot authorize stale cleanup')]
 negatives=[]
 for label,replacements,failure in cases:
  q=run(label,replacements);assert q.returncode!=0 and failure in q.stdout+q.stderr,(label,q.stdout,q.stderr);negatives.append(dict(name=label,output=q.stdout+q.stderr))
 session=(B/'src/BusinessSession.cs').read_text(encoding='utf8')
 assert 'TicketAdmission.RefusedHere(Business,sim.SimDescription.SimDescriptionId)'in member(session,'public VisitData Admit(')
 assert 'TicketAdmission.RefusedHere(Business,description.SimDescriptionId)'in member(session,'private void Recruit(')
 tracked=files+[B/'src/BusinessUI.cs',B/'src/CommercialBusiness.cs',B/'src/BusinessSession.cs',B/'src/BusinessSocial.cs',B/'src/BusinessModel.cs']
 result=dict(status='PASS',output=r.stdout,negative_controls=len(negatives),negative_results=negatives,native_game_executed=False,sources={str(p):sha(p)for p in tracked})
 (O/'lifecycle_verification.json').write_text(json.dumps(result,indent=2),encoding='utf8');print('Ticket lifecycle feature PASS; five faulty implementations rejected')
if __name__=='__main__':main()
