"""Read a preserved native OFB log; no game process is accessed."""
from pathlib import Path
import hashlib,json,re,xml.etree.ElementTree as E
O=Path('D:/TS3_Modding_Build/OFB/staff_0_29_3')
def fields(text):return dict(re.findall(r'(\w+)=([^;\n]+)',text))
def main():
 path=O/'logs/OFBDebug_Export_62536E69.xml';raw=path.read_bytes();root=E.fromstring(raw);states={};sims={};assignments=[];errors=[];closed=False;started=False
 for number,e in enumerate(root,1):
  assert int(e.get('sequence'))==number
  text=e.text or '';f=fields(text)
  if text.startswith('BUSINESS;') and 'STAFF' in f:states[(f.get('lot'),f['STAFF'])]=dict(f,sequence=e.get('sequence'))
  if text.startswith('SIM;'):sims[f.get('id')]=dict(f,sequence=e.get('sequence'))
  if text.startswith('MANAGER_ASSIGN;'):
   before=states.get((f['lot'],f['worker']),{});assignments.append(dict(sequence=e.get('sequence'),local_time=e.get('localTime'),sim_minutes=e.get('simMinutes'),order=f,worker_before=before,manager_action=sims.get(f['manager'],{}),cashier_reassigned=before.get('job')=='Cashier' and f.get('task')!='Cashier'))
  if e.get('source')=='ERROR':errors.append(dict(sequence=e.get('sequence'),text=text))
  started|=text.startswith('DEBUG_ON;');closed|=text.startswith('DEBUG_OFF;')
 proof=dict(status='ANALYZED',log=str(path),sha256=hashlib.sha256(raw).hexdigest(),bytes=len(raw),entries=len(root),debug_on=started,debug_off=closed,complete_xml=True,manager_orders=assignments,cashier_reassignments=sum(a['cashier_reassigned'] for a in assignments),errors=errors)
 (O/'logs/analysis.json').write_text(json.dumps(proof,ensure_ascii=False,indent=2),encoding='utf8');print(json.dumps({k:v for k,v in proof.items()if k not in ('manager_orders','errors')},indent=2))
if __name__=='__main__':main()
