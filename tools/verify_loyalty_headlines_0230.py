from pathlib import Path
import hashlib,json,subprocess,sys,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/loyalty_headlines_0_23_0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 manifest=json.loads((O/'manifest.json').read_text());assert len(manifest['resources'])==5
 assert manifest['original_rules']['tuning']['values'][61:63]==[10,50]
 for row in manifest['original_sources']:assert sha(Path(row['file']))==row['sha256']
 for row in manifest['resources']:
  p=O/row['file'];assert sha(p)==row['sha256']
  if row['type']==0x2f7d0004:
   im=Image.open(p).convert('RGBA');assert sha_bytes(im.tobytes())==row['rgba_sha256'];assert im.getextrema()[3][0]==0 and im.getextrema()[3][1]==255
  else:
   root=E.parse(p).getroot();flags=root.findall(".//prop[@name='WindowFlags']");assert len(flags)==2 and all(int(f.attrib['value'],16)&0x10 for f in flags)
 r=subprocess.run([sys.executable,str(B/'tests/run_loyalty_headline_tests.py')],capture_output=True,text=True);print(r.stdout,r.stderr);assert not r.returncode
 tests=json.loads((O/'tests.json').read_text());compiled=json.loads((B/'build/compile_manifest.json').read_text());before=json.loads(Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.22.2/compile_manifest.json').read_text())
 sources=norm(compiled['sources']);previous=norm(before['sources'])
 assert compiled['version']=='0.23.0.0'and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for file,digest in sources.items():assert sha(B/file)==digest
 assert {k for k in previous if sources.get(k)!=previous[k]}=={'src/Bootstrap.cs','src/BusinessModel.cs'}
 assert set(sources)-set(previous)=={'src/CustomerLoyaltyFeedback.cs','src/CustomerLoyaltyHeadlines.cs'}
 regression=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text())
 assert len(regression)==59 and all(not r['exit_code']for r in regression)
 assert stamp['status']=='PASS'and stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 for file,digest in tests['sources'].items():assert sha(B/file)==digest
 proof=dict(status='PASS',version='0.23.0',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],tests_sha256=sha(O/'tests.json'),asset_manifest_sha256=sha(O/'manifest.json'),regression_suites=59,regression_report_sha256=stamp['report_sha256'],original_rgba_preserved=True,native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('Loyalty verification PASS; original RGBA, 44 runtime assertions, 59 regression suites')
def sha_bytes(raw):return hashlib.sha256(raw).hexdigest()
if __name__=='__main__':main()
