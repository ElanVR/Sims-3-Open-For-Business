"""Execute real admission accounting/state transitions against native boundaries."""
from pathlib import Path
import subprocess,json,sys,re
B=Path(__file__).resolve().parents[1]
def member(file,label):
 s=(B/'src'/file).read_text(encoding='utf8');a=s.index(label);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
methods=['public static bool RefusedHere(','public static bool Refuse(','public static bool Controlled(','public static bool Considering(','public static bool Remains(','public static void RefreshFreeList(','public static bool Gate(','public static void Recover(','public static bool Exempt(VisitData','public static bool Exempt(Sim','private static double[] Motives(','public static void End(','public static TicketMachine ExistingMachine(','public static bool PendingUse(','public static bool Queue(','public static bool Tick(','public static bool Subscribe(VisitData v,TicketMachine machine)','public static bool Subscribe(VisitData v,TicketMachine machine,int quotedRate)','public static bool Charge(','private sealed class TicketTransfer:']
code='using Elanvr.OpenForBusiness;using System;using System.Collections.Generic;using Sims3.Gameplay.Core;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Autonomy;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;namespace Elanvr.OpenForBusiness{public static partial class TicketAdmission{'+''.join(member('TicketAdmission.cs',m)for m in methods)+'}}'
code+='namespace Sims3.Gameplay.Objects.ElanvrBusiness{public partial class TicketMachine{'+re.search(r'public bool Enabled=[^;]+;',(B/'src/CommercialObjects.cs').read_text(encoding='utf8')).group()+'private ulong User;private Elanvr.OpenForBusiness.TicketUse UserAction;'+''.join(member('CommercialObjects.cs',m)for m in ['public bool AvailableTo(','public bool Claim(','public void Release(','public bool ClaimUse(','public void ReleaseUse('])+'}}'
host=B/'build/CommercialAdmissionHost.cs';host.write_text(code,encoding='utf8')
exe=B/'build/CommercialAdmissionTests.exe';files=[host,B/'tests/CommercialAdmissionTests.cs',B/'src/TicketAdmissionRules.cs',B/'src/OriginalCustomerTuning.cs',B/'src/Transaction.cs']
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe)]+list(map(str,files)),capture_output=True,text=True);print(p.stdout,p.stderr)
if not p.returncode:p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
(B/'build/commercial_admission_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False),indent=2),encoding='utf8');sys.exit(p.returncode)
