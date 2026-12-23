"""Build a disposable fixture-only laboratory package; never install here."""
import argparse, hashlib, json, re, subprocess, sys
from pathlib import Path

BASE = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(BASE))
from package_mod import script_resource, write_dbpf
from dbpf import read_index, read_resource

def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--save', required=True)
    p.add_argument('--input', required=True, type=Path)
    p.add_argument('--out', required=True, type=Path)
    args = p.parse_args()
    if not re.fullmatch(r'Elanvr_OFB_Auto_[A-Za-z0-9_]+\.sims3', args.save):
        raise ValueError('A specifically named automation copy is required')
    args.out.mkdir(parents=True, exist_ok=True)
    sources = list((BASE/'src').glob('*.cs'))
    bootstrap = args.out/'Bootstrap.lab.cs'
    text = (BASE/'src/Bootstrap.cs').read_text()
    if text.count('Ready=true;') != 1: raise ValueError('Startup hook changed')
    text = text.replace('Ready=true;', 'Ready=true;try{Elanvr.OFBAutomation.Driver.OnFixtureReady();}catch(Exception ex){Error("AutomationLab",ex);}')
    bootstrap.write_text(text, encoding='utf8')
    sources = [bootstrap if s.name == 'Bootstrap.cs' else s for s in sources]
    driver = args.out/'Driver.lab.cs'
    text = (BASE/'automation/Driver.cs').read_text().replace('__FIXTURE__', args.save)
    text = re.sub(r'^\[assembly:.*\]\s*$', '', text, flags=re.M)
    driver.write_text(text, encoding='utf8')
    scene = args.out/'CheckoutScene.lab.cs'
    text = (BASE/'src/CheckoutScene.cs').read_text()
    text = text.replace('Record("bind x");', 'mDriver.EventFired+=delegate(StateMachineClient sm,IEvent ev){if(ev.EventSubType==3||ev.EventSubType==5||ev.EventSubType==8||ev.EventSubType==9)Record("native-event:"+ev.EventSubType+":"+ev.EventId+":"+ev.EventMessage);};Record("bind x");')
    text = text.replace('Record("cash:"+id);if(!Ready||prop.HasBeenDestroyed||!prop.ParentToSlot(actor,slot)){mFailed=true;return;}', 'Record("cash:"+id);bool ready=Ready;bool parented=ready&&!prop.HasBeenDestroyed&&prop.ParentToSlot(actor,slot);Record("cash-attach:"+id+"; ready="+ready+"; destroyed="+prop.HasBeenDestroyed+"; parented="+parented+"; buyerExit="+mBuyer.ExitReason+"; cashierExit="+mCashier.ExitReason);if(!parented){mFailed=true;return;}')
    text = text.replace('mDriver.FlushEventQueue();Record("complete:"+state);', 'mDriver.FlushEventQueue();Record("complete:"+state+"; ready="+Ready+"; buyerExit="+mBuyer.ExitReason+"; cashierExit="+mCashier.ExitReason);')
    scene.write_text(text, encoding='utf8')
    sources = [scene if s.name == 'CheckoutScene.cs' else s for s in sources]
    dll = args.out/'Elanvr_OpenForBusiness.dll'
    refs = ['mscorlib','System','System.Xml','Sims3GameplaySystems','Sims3GameplayObjects','Sims3StoreObjects','UI','SimIFace','ScriptCore','Sims3Metadata']
    command = [r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/noconfig','/nostdlib+','/target:library','/platform:anycpu','/define:GAME','/optimize+',f'/out:{dll}']
    command += [f'/reference:{BASE}/local_refs/{name}.dll' for name in refs]
    result = subprocess.run(command+[str(s) for s in sources]+[str(driver)],capture_output=True,text=True)
    print(result.stdout+result.stderr)
    if result.returncode: raise SystemExit(result.returncode)
    original = [(e[0],e[1],e[2],read_resource(args.input,e)) for e in read_index(args.input)]
    if sum(t==0x073faa07 for t,g,i,b in original)!=1: raise ValueError('Expected one production assembly')
    resources = [(t,g,i,script_resource(dll.read_bytes()) if t==0x073faa07 else b) for t,g,i,b in original]
    package = args.out/'Elanvr_OpenForBusiness_LAB_ONLY.package'
    write_dbpf(package,resources)
    manifest = dict(fixture=args.save,source_package_sha256=hashlib.sha256(args.input.read_bytes()).hexdigest(),package_sha256=hashlib.sha256(package.read_bytes()).hexdigest(),unchanged_nonassembly_resources=sum(t!=0x073faa07 for t,g,i,b in resources),never_saves=True,production_checkout_unchanged_except_observation=True,in_game_tested=False)
    (args.out/'lab_manifest.json').write_text(json.dumps(manifest,indent=2))
    print(json.dumps(manifest,indent=2))

if __name__=='__main__': main()
