"""Package tested 0.11.7 plus four flag-only checkout JAZZ repairs."""
import argparse,hashlib,json,shutil,struct,sys
from pathlib import Path
BASE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(BASE))
from package_mod import script_resource,write_dbpf
from dbpf import read_index,read_resource
from checkout_object_graphs import from_package,KEYS
BASELINE_SHA='087d9752f0e271d3db611a787aab7aa03903d349ccacbcefdd840c1543a41363'
def digest(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--input',type=Path,default=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.6/Elanvr_OpenForBusiness_TS3.package'))
    parser.add_argument('--out',type=Path,default=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.7'))
    args=parser.parse_args()
    if digest(args.input)!=BASELINE_SHA:raise ValueError('Unexpected 0.11.6 baseline')
    compile_stamp=json.loads((BASE/'build/compile_manifest.json').read_text())
    test_stamp=json.loads((BASE/'build/verification_stamp.json').read_text())
    dll=BASE/'build/Elanvr_OpenForBusiness.dll';assembly=digest(dll)
    if compile_stamp['version']!='0.11.7.0' or compile_stamp['assembly_sha256']!=assembly or test_stamp['assembly_sha256']!=assembly:raise ValueError('Wrong or untested assembly')
    sources={str(p.relative_to(BASE)):digest(p)for p in sorted((BASE/'src').glob('*.cs'))}
    tests={str(p.relative_to(BASE)):digest(p)for p in sorted((BASE/'tests').glob('*'))if p.suffix in ('.cs','.py','.tsv')}
    if sources!=compile_stamp['sources']or tests!=test_stamp['tests']or digest(BASE/'build/test_report.json')!=test_stamp['report_sha256']:raise ValueError('Sources or tests changed after verification')
    reports=json.loads((BASE/'build/test_report.json').read_text())
    if any(r['exit_code']for r in reports):raise ValueError('Failed verification')
    replacements,changes=from_package(args.input)
    graph_report=json.loads((BASE/'build/checkout_object_graph_report.json').read_text())
    if changes!=graph_report['changes']:raise ValueError('Graph bit edits differ from verified resources')
    old={(e[0],e[1],e[2]):read_resource(args.input,e)for e in read_index(args.input)}
    if len(old)!=434 or sum(k[0]==0x073faa07 for k in old)!=1:raise ValueError('Unexpected baseline resource table')
    resources=[(*key,script_resource(dll.read_bytes())if key[0]==0x073faa07 else replacements.get(key,raw))for key,raw in old.items()]
    args.out.mkdir(parents=True,exist_ok=True);package=args.out/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,resources)
    new={(e[0],e[1],e[2]):read_resource(package,e)for e in read_index(package)}
    changed={k for k in old if old[k]!=new.get(k)}
    if set(old)!=set(new)or changed!={k for k in old if k[0]==0x073faa07}|set(KEYS):raise ValueError('Unexpected asset mutation')
    payload=next(raw for key,raw in new.items()if key[0]==0x073faa07)
    blocks=struct.unpack_from('<H',payload,69)[0];offset=71+blocks*8;binary=dll.read_bytes()
    if payload[offset:offset+len(binary)]!=binary or any(payload[offset+len(binary):]):raise ValueError('Packaged script differs from tested DLL')
    manifest=dict(version='0.11.7',candidate=True,package=package.name,sha256=digest(package),assembly_sha256=assembly,baseline_sha256=BASELINE_SHA,resources=434,approved_resources_unchanged=429,checkout_graphs_changed=4,graph_changes=changes,test_suites=len(reports),automatic_fixture_driver=False,automatic_exit=False,in_game_tested=False,runtime_pass=False,
      changes=['Use one controlling actor request and unilateral object states for the shared two-Sim/register/cash choreography, following native TattooChair; preserve all motion CLIPs and models byte-for-byte','Reserve CriticalNPCBehavior priority for held nonselectable shoppers; keep emergency interruption and explicit cancellation','Avoid native NPC personal-inventory purge using authenticated family storage or native nonpurging personal insertion','Confirm exact original object membership and survival for the entire basket before funds transfer','Report original product identity, destination membership and destruction per item; record current and pending interaction priorities','Capture scene evidence after Reset/Dispose has drained queued native events'],
      observed_baseline=dict(version='0.11.6',test_zip='D:/TS3_Modding_Diagnostics/manual_0_11_6/20261011_122037_464.zip',paid=2,clean=5,started=5,passed=False,reason='Dorie interrupted by HigherPriorityNext and then two route failures; originalGoodsTransferred=False for both observed commits; native Money returned before prop events in Fiona cycle. Included crash files are from previous 09:07 run.'),
      limitation='Managed production tests, native source/graph audits and package checks pass. The changes have not been tested in TS3; actual SACS playback, routing and rendering remain pending user testing.',commands=['ofbtest start 3','ofbtest status','ofbtest dump','ofbtest stop','ofbtest help'])
    (args.out/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    for name in ('compile_manifest.json','verification_stamp.json','test_report.json','checkout_rebuild_report.json','checkout_object_graph_report.json'):
        shutil.copyfile(BASE/'build'/name,args.out/name)
    shutil.copyfile(BASE/'docs/DIAGNOSTICO_PAGO_0_11_7.md',args.out/'LEEME_DIAGNOSTICO.md')
    shutil.copyfile(BASE/'docs/PAGO_0_11_7_DIAGNOSTICO_REAL.md',args.out/'CAMBIOS_PAGO.md')
    for name in ('Recoger_diagnostico.cmd','Recoger_diagnostico.ps1'):shutil.copyfile(BASE/'diagnostics'/name,args.out/name)
    print(json.dumps({k:v for k,v in manifest.items()if k!='graph_changes'},indent=2))
if __name__=='__main__':main()
