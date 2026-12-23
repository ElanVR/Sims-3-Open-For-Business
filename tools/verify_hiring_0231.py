from pathlib import Path
import hashlib,json,subprocess,sys,xml.etree.ElementTree as E
from PIL import ImageFont
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/hiring_0_23_1');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.23.0')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def norm(d):return{k.replace('\\','/'):v for k,v in d.items()}
def main():
 asset=json.loads((O/'manifest.json').read_text(encoding='utf8'));assert len(asset['resources'])==1;row=asset['resources'][0];assert sha(O/row['file'])==row['sha256']
 root=E.parse(O/row['file']).getroot();ids={int(q.attrib['value'],0):o for o in root.iter('object')if(q:=o.find("prop[@name='ControlID']"))is not None}
 fonts=json.loads((B/'local_ts2_ui/font/resources.json').read_text(encoding='utf8'));style=0xd0fc0102;size=next(fonts['sizes_px'][name]for name,value in fonts['styles'].items()if value==style);font=ImageFont.truetype(str(B/'local_ts2_ui/font'/fonts['font']['file']),size)
 bottom=0
 for n,label in enumerate(['Cocina','Carisma','Destreza manual','Atletismo','Lógica','Pintura','Guitarra']):
  o=ids[0xd0fb1560+n];a=list(map(float,o.find("prop[@name='Area']").attrib['value'].split(',')));assert a[0]==256 and a[2]-a[0]==165 and a[1]>bottom and a[3]<=414;bottom=a[3];assert font.getlength(label)<=165 and o.find("prop[@name='WordWrap']").attrib['value']=='0'
 r=subprocess.run([sys.executable,str(B/'tests/run_hiring_tests.py')],capture_output=True,text=True);print(r.stdout,r.stderr);assert not r.returncode
 tests=json.loads((O/'tests.json').read_text());compiled=json.loads((B/'build/compile_manifest.json').read_text());old=json.loads((R/'compile_manifest.json').read_text());sources=norm(compiled['sources']);previous=norm(old['sources'])
 assert compiled['version']=='0.23.1.0'and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
 for file,digest in sources.items():assert sha(B/file)==digest
 changed={k for k in previous if sources.get(k)!=previous[k]};assert changed=={'src/Bootstrap.cs','src/BusinessModel.cs','src/Registry.cs','src/Market.cs','src/BusinessDialog.cs'}
 assert set(sources)-set(previous)=={'src/EmployeeRecruitment.cs'}
 for file,digest in tests['sources'].items():assert sha(B/file)==digest
 assert tests['market_sha256']==sha(B/'src/Market.cs')and tests['oracle_sha256']==sha(O/'badge_oracle.tsv')
 regress=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert len(regress)==59 and all(not r['exit_code']for r in regress)
 assert stamp['status']=='PASS'and stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['report_sha256']==sha(B/'build/ticket_0_21_2_tests.json')
 proof=dict(status='PASS',version='0.23.1',assembly_sha256=compiled['assembly_sha256'],sources=compiled['sources'],tests_sha256=sha(O/'tests.json'),asset_manifest_sha256=sha(O/'manifest.json'),original_badge_cases=2126,regression_suites=59,regression_report_sha256=stamp['report_sha256'],changed_sources=sorted(changed),native_game_executed=False)
 (O/'verification_stamp.json').write_text(json.dumps(proof,indent=2));print('Hiring verification PASS; original badge oracle, production dialog, seven measured rows and 59 regressions')
if __name__=='__main__':main()
