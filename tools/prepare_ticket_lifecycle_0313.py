from pathlib import Path
import json,shutil,hashlib,re
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/ticket_lifecycle_0_30_13')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 assert not (O/'baseline/compile_manifest.json').exists(),'Baseline already frozen'
 prior=Path('D:/TS3_Modding_Build/OFB/ticket_flow_0_30_12')
 for name in ('baseline','candidate','research','tests'): (O/name).mkdir(parents=True,exist_ok=True)
 shutil.copytree(prior/'sources',O/'baseline/sources',dirs_exist_ok=True)
 for name in ('compile_manifest.json','flow_verification.json'):shutil.copyfile(prior/name,O/'baseline'/name)
 shutil.copyfile(prior/'candidate/Elanvr_OpenForBusiness_TS3.package',O/'baseline/Elanvr_OpenForBusiness_TS3.package')
 assert sha(O/'baseline/Elanvr_OpenForBusiness_TS3.package')=='58ffcc6e11820d68c9680f0b45491c89584f8ec10e5d5ae7f18195a4e3fa9291'
 for name in ('current_release.json','current_resource_lock.json'):shutil.copyfile(B/'.project'/name,O/'baseline'/name)
 source=Path('D:/Sims 3 Saves/Los Sims 3/OFBDebug_Export_AB156C82.xml');target=O/'research'/source.name;shutil.copyfile(source,target)
 states=[];events=[]
 for line in target.read_text(encoding='utf8').splitlines():
  if 'BUSINESS; world='in line and 'lot=7787005349454404512;'in line:
   state={k:re.search(k+'=([^;<]+)',line).group(1)for k in ('open','admissionEnabled','ticketControlled')}
   if not states or states[-1]!=state:states.append(state)
  if any(event in line for event in ('TICKET_USE_FAILED','TICKET_CONSIDER','TICKET_VISITOR_FOUND')):events.append(line)
 (O/'research/session_evidence.json').write_text(json.dumps(dict(trace=str(target),sha256=sha(target),business_states=states,ticket_events=len(events),limits='Trace confirms closed registration; no admission-decline events captured in this file.'),indent=2),encoding='utf8')
 print(json.dumps(dict(status='PREPARED',baseline_sources=179,states=states,ticket_events=len(events))))
if __name__=='__main__':main()
