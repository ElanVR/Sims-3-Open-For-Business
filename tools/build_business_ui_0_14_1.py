"""Tracker-only artwork update over the exact installed 0.14.0 package."""
from pathlib import Path
import hashlib, io, json, shutil, sys
from PIL import Image

B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from package_mod import fnv, script_resource, write_dbpf
from dbpf import read_index, read_resource

PREVIOUS=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.0/Elanvr_OpenForBusiness_TS3.package')
SHA='19c7e97a7e9c8172e1f424ce3e3d7a6c3b1b7b693554e86c678710130bff0642'
OUT=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.14.1')
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def main():
    if digest(PREVIOUS)!=SHA:raise ValueError('Previous package changed')
    dll=B/'build/Elanvr_OpenForBusiness.dll'
    compile=json.loads((B/'build/compile_manifest.json').read_text())
    stamp=json.loads((B/'build/verification_stamp.json').read_text())
    reports=json.loads((B/'build/test_report.json').read_text())
    sources={str(p.relative_to(B)):digest(p)for p in sorted((B/'src').glob('*.cs'))}
    tests={str(p.relative_to(B)):digest(p)for p in sorted((B/'tests').glob('*'))if p.suffix in('.cs','.py','.tsv')}
    if compile['version']!='0.14.1.0' or compile['sources']!=sources or compile['assembly_sha256']!=digest(dll) or stamp['assembly_sha256']!=digest(dll) or stamp['tests']!=tests or stamp['report_sha256']!=digest(B/'build/test_report.json') or any(r['exit_code']for r in reports):raise ValueError('Changed or unverified production build')
    audit=json.loads((B/'build/ui_tracker_audit.json').read_text())
    if audit['status']!='PASS' or any(digest(B/p)!=sha for p,sha in audit['files'].items()):raise ValueError('UI inputs changed after verification')
    old={e[:3]:read_resource(PREVIOUS,e)for e in read_index(PREVIOUS)}
    if len(old)!=540:raise ValueError('Unexpected previous resource table')
    script=next(k for k in old if k[0]==0x073faa07)
    tracker=(0x025c95b6,0,fnv('Elanvr.OpenForBusiness.Tracker'))
    new=dict(old);new[script]=script_resource(dll.read_bytes());new[tracker]=(B/'assets/Elanvr.OpenForBusiness.Tracker.xml').read_bytes()
    images=json.loads((B/'local_ts2_ui/converted/resources.json').read_text())
    added=[]
    for key,r in images.items():
        k=(0x2f7d0004,0,int(key,16));raw=(B/'local_ts2_ui/converted'/r['file']).read_bytes()
        if k in old:
            if raw!=old[k]:raise ValueError('Original encoded UI image changed: '+key)
        else:
            if 'sample'not in r and r['instance']not in(0xabba7605,0xabba8002):raise ValueError('Unexpected new artwork: '+key)
            new[k]=raw;added.append(dict(tgi=list(k),file=r['file'],sha256=hashlib.sha256(raw).hexdigest(),source_instance=r['instance']))
    if len(added)!=404:raise ValueError('Unexpected new UI resource count')
    OUT.mkdir(parents=True,exist_ok=True);package=OUT/'Elanvr_OpenForBusiness_TS3.package'
    write_dbpf(package,[(*k,v)for k,v in new.items()])
    actual={e[:3]:read_resource(package,e)for e in read_index(package)}
    changed={k for k in old if old[k]!=actual[k]}
    if actual!=new or changed!={script,tracker}:raise ValueError('Non-UI changes in packaged assets')
    manifest=dict(version='0.14.1',candidate=True,in_game_tested=False,runtime_pass=False,complete_one_to_one=False,sha256=digest(package),assembly_sha256=digest(dll),previous_sha256=SHA,resources=len(actual),test_suites=len(reports),previous_non_script_resources_byte_identical=538,previous_image_resources_byte_identical=221,changed_previous_resources=[list(k)for k in sorted(changed)],added=added,added_resource_bytes=sum(len(actual[tuple(r['tgi'])])for r in added),features=['Native HUD/BuildBuy category parents and preserved original local geometry','Original front-to-back pane/puck/portrait/glass composition','Transparent tracker corners pass world clicks','Visitor-first loyalty portraits with original shopping cart and on-lot border','Portrait double-click uses native camera focus','Original Spanish TS2 rank monikers and current review information','Five previous community sessions plus current; daily sessions at home; bounded persistent cash history','Original green/red cash atlas sampled to original tube masks','Tool overlay follows tools-pane visibility; paused simulator deferral','Same business retains pane/selection when changing active household Sim'],limitations=['Native TS3 rendering/category order, UI scale and modal transitions require user runtime confirmation','Original TS2 C++ event binding has not been recovered; exact shortcut/hover/expanded-popup parity remains uncertified','TS3 notification tray requires a reserved location below its visible native bounds','Older saves reconstruct only sessions retained in their existing bounded ledger; unavailable old history cannot be recovered'],game_controlled=False,saves_changed=False)
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    for name in('compile_manifest.json','verification_stamp.json','test_report.json','ui_tracker_audit.json'):
        shutil.copyfile(B/'build'/name,OUT/name)
    shutil.copyfile(B/'build/ui_previews_0.14.1/Paneles.png',OUT/'Vista_estatica_UI.png')
    shutil.copyfile(B/'docs/UI_NEGOCIOS_0_14_1.md',OUT/'LEEME_UI.md')
    for name in('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):
        text=(PREVIOUS.parent/name).read_text(encoding='utf-8-sig').replace('business_0_14_0','business_0_14_1').replace('0.14.0','0.14.1')
        (OUT/name).write_text(text,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
    print(json.dumps({k:v for k,v in manifest.items()if k not in('added','features','limitations')},indent=2))

if __name__=='__main__':main()
