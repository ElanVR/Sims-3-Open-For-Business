"""Build a temporary TS3 test driver for a specifically named copied save."""
import argparse, hashlib, json, re, subprocess, sys
from pathlib import Path

BASE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(BASE))
from package_mod import fnv, script_resource, name_map, write_dbpf

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--save',required=True)
    parser.add_argument('--out',type=Path,default=Path('D:/TS3_Modding_Diagnostics/automation_lab'))
    args=parser.parse_args()
    if not re.fullmatch(r'Elanvr_OFB_Auto_[A-Za-z0-9_]+\.sims3',args.save):raise ValueError('Only a named automation fixture is allowed')
    args.out.mkdir(parents=True,exist_ok=True)
    source=args.out/'Driver.cs'
    source.write_text((BASE/'automation/Driver.cs').read_text().replace('__FIXTURE__',args.save),encoding='utf8')
    dll=args.out/'Elanvr_OFBAutomation.dll'
    csc=r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe'
    refs=['mscorlib','System','System.Xml','Sims3GameplaySystems','Sims3GameplayObjects','UI','SimIFace','ScriptCore','Sims3Metadata']
    command=[csc,'/nologo','/noconfig','/nostdlib+','/target:library','/platform:anycpu','/optimize+',f'/out:{dll}']
    command += [f'/reference:{BASE}/local_refs/{name}.dll' for name in refs]
    command += [f'/reference:{BASE}/build/Elanvr_OpenForBusiness.dll',str(source)]
    result=subprocess.run(command,capture_output=True,text=True)
    print(result.stdout+result.stderr)
    if result.returncode:raise SystemExit(result.returncode)
    assembly=fnv('Elanvr.OFBAutomation.Assembly');tuning=fnv('Elanvr.OFBAutomation.Driver')
    resources=[(0x073faa07,0,assembly,script_resource(dll.read_bytes())),(0x0333406c,0,tuning,b'<?xml version="1.0"?><base><Current_Tuning><kEnabled value="True" /></Current_Tuning></base>'),(0x0166038c,0,fnv('Elanvr.OFBAutomation.Names'),name_map({assembly:'Elanvr.OFBAutomation.Assembly',tuning:'Elanvr.OFBAutomation.Driver'}))]
    package=args.out/'Elanvr_OFB_Automation_TEST_ONLY.package';write_dbpf(package,resources)
    report=dict(fixture=args.save,package=str(package),sha256=hashlib.sha256(package.read_bytes()).hexdigest(),main_assembly_sha256=hashlib.sha256((BASE/'build/Elanvr_OpenForBusiness.dll').read_bytes()).hexdigest(),never_saves=True,only_named_fixture=True,in_game_tested=False)
    (args.out/'driver_manifest.json').write_text(json.dumps(report,indent=2))
    print(json.dumps(report,indent=2))

if __name__=='__main__':main()
