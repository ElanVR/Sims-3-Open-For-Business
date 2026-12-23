from pathlib import Path
import hashlib,json,shutil,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1]
O=Path('D:/TS3_Modding_Build/OFB/employee_yield_0_30_15')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 baseline=O/'baseline';baseline.mkdir(exist_ok=True)
 previous=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14')
 for src,dst in [(previous/'candidate/Elanvr_OpenForBusiness_TS3.package',baseline/'Elanvr_OpenForBusiness_TS3.package'),(previous/'compile_manifest.json',baseline/'compile_manifest.json'),(B/'.project/current_release.json',baseline/'current_release.json')]:
  if dst.exists():assert sha(src)==sha(dst)
  else:shutil.copyfile(src,dst)
 log=O/'research/OFBDebug_Export_29C1C080.xml';root=ET.parse(log).getroot()
 print(root.tag, [(e.tag,e.attrib)for e in list(root)[:2]])
 rows=[]
 for e in root.iter():
  t=(e.text or '').strip()
  if not t:continue
  if ('id=17470871381261611024;'in t and t.startswith('SIM;')) or ('party=1;'in t and (' Seat;'in t or ' Host;'in t or 'SEAT_'in t or 'ESCORT'in t)):
   rows.append(dict(attrs=e.attrib,text=t))
 (O/'research/session_evidence.json').write_text(json.dumps(dict(trace=str(log),sha256=sha(log),selected=rows),indent=2),encoding='utf8')
 print('Selected',len(rows),'entries; trace hash',sha(log))
 for r in rows[-8:]:print(r)
if __name__=='__main__':main()
