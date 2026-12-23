"""Strict render-only overlay onto the approved gameplay baseline."""
from pathlib import Path
import json,hashlib,sys,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_surfaces_0_21_3 import OLD,BASELINE,O,sha,key,MODELS
from dbpf import read_index,read_resource
from package_mod import write_dbpf,script_resource
OUT=OLD.parent.parent/'Abren_Negocios_TS3_0.21.3'
def packed(path):return{e[:3]:read_resource(path,e)for e in read_index(path)}
def normalized(x):return{k.replace(chr(92),'/'):v for k,v in x.items()}
def overlays():
 result={}
 for path in [O/'manifest.json',O/'specular/manifest.json']:
  m=json.loads(path.read_text())
  for r in m['resources']:result[key(r)]=r
 return result
def main():
 assert sha(OLD.read_bytes())==BASELINE
 compiled=json.loads((B/'build/compile_manifest.json').read_text());assert compiled['version']=='0.21.3.0'
 actualsources={p.relative_to(B).as_posix():sha(p.read_bytes())for p in(B/'src').glob('*.cs')}
 assert normalized(compiled['sources'])==actualsources and compiled['assembly_sha256']==sha((B/'build/Elanvr_OpenForBusiness.dll').read_bytes())
 previous=normalized(json.loads((OLD.parent/'compile_manifest.json').read_text())['sources']);assert set(previous)==set(actualsources)
 changed={k for k in actualsources if actualsources[k]!=previous[k]};assert changed=={'src/Bootstrap.cs','src/ClothingDiagnostics.cs'},changed
 for s in changed:assert sha((B/s).read_bytes().replace(b'0.21.3',b'0.21.2'))==previous[s],'Gameplay code changed'
 gate=json.loads((B/'build/ticket_0_21_2_tests.json').read_text());assert len(gate)==59 and all(x['exit_code']==0 for x in gate)
 stamp=json.loads((B/'build/ticket_0_21_2_stamp.json').read_text());assert stamp['assembly_sha256']==compiled['assembly_sha256']and stamp['status']=='PASS'
 old=packed(OLD);data=dict(old);changes=overlays();allowed=MODELS|{0x00b2d882,0x0333406c,0x319e4f1d}
 for k,r in changes.items():
  raw=(O/r['file']).read_bytes();assert sha(raw)==r['sha256']and k[0]in allowed
  assert r.get('previous_sha256')==(sha(old[k])if k in old else None),(k,'Wrong baseline')
  data[k]=raw
 script=next(k for k in old if k[0]==0x073faa07);data[script]=script_resource((B/'build/Elanvr_OpenForBusiness.dll').read_bytes())
 OUT.mkdir(exist_ok=True);p=OUT/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(p,[(*k,v)for k,v in data.items()])
 back=packed(p);assert back==data and set(old)<=set(back)
 assert all(old[k]==back[k]for k in old if k not in changes and k!=script)
 report=dict(version='0.21.3',candidate=True,package_sha256=sha(p.read_bytes()),baseline_sha256=BASELINE,resources=len(data),new_resources=len(set(data)-set(old)),changed_resources=sum(old[k]!=data[k]for k in old),unchanged_resources=sum(old[k]==data[k]for k in old),gameplay_unchanged=True,source_changes=sorted(changed),regression_suites=len(gate),asset_audit_pending=True,in_game_tested=False,saves_changed=False,caches_changed=False,game_controlled=False)
 (OUT/'manifest.json').write_text(json.dumps(report,indent=2))
 for name in ['compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copyfile(B/'build'/name,OUT/name)
 (OUT/'surface_assets.json').write_text(json.dumps(list(changes.values()),indent=2));print(json.dumps(report,indent=2))
if __name__=='__main__':main()
