from pathlib import Path
import hashlib,json,subprocess,sys,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));assert len(manifest['resources'])==2
    layout=next(O/r['file']for r in manifest['resources']if r['type']==0x025c95b6);root=E.parse(layout).getroot();ids=[]
    for obj in root.iter('object'):
        p=obj.find("prop[@name='ControlID']");flags=obj.find("prop[@name='WindowFlags']")
        if p is not None:ids.append(int(p.get('value'),0));assert flags is not None and int(flags.get('value'),0)&0x10,'Marker must not swallow input'
    assert len(ids)==len(set(ids))==130
    source=Path(manifest['source_asset']['file']);image=next(O/r['file']for r in manifest['resources']if r['type']==0x2f7d0004)
    assert sha(source)==manifest['source_asset']['sha256']and Image.open(image).convert('RGBA').tobytes()==Image.open(source).convert('RGBA').tobytes()
    for r in manifest['resources']:assert sha(O/r['file'])==r['sha256']
    runs=[]
    for args,expected in [(['--baseline'],1),(['--scenario'],0),([],0)]:
        r=subprocess.run([sys.executable,str(B/'tests/run_awning_input_tests.py'),*args],capture_output=True,text=True)
        print(r.stdout,r.stderr);assert r.returncode==expected,(args,r.returncode);runs.append(dict(args=args,exit_code=r.returncode,output=r.stdout,stderr=r.stderr))
    sources=['src/AwningGrid.cs','src/AwningBuilder.cs','src/AwningCatalog.cs','tests/AwningRuntimeBoundary.cs','tests/AwningRuntimeTests.cs'];exe=O/'AwningRuntimeTests.exe'
    r=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*[str(B/f)for f in sources]],capture_output=True,text=True)
    if not r.returncode:r=subprocess.run([str(exe)],capture_output=True,text=True)
    print(r.stdout,r.stderr);assert not r.returncode
    (O/'builder_tests.json').write_text(json.dumps(dict(exit_code=0,output=r.stdout,stderr=r.stderr,in_game_tested=False),indent=2),encoding='utf8')
    compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'));before=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))
    assert compiled['version']=='0.22.2.0'and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
    current=compiled['sources'];changed=sorted(k.replace('\\','/')for k in before['sources']if before['sources'][k]!=current[k]);added=sorted(k.replace('\\','/')for k in set(current)-set(before['sources']))
    assert changed==['src/AwningToolUI.cs','src/Bootstrap.cs']and added==['src/AwningMarker.cs','src/AwningSceneInput.cs']
    for file,value in current.items():assert sha(B/file)==value,file
    report=dict(status='PASS',version='0.22.2',assembly_sha256=compiled['assembly_sha256'],sources=current,changed_sources=changed,added_sources=added,asset_manifest_sha256=sha(O/'manifest.json'),input_report_sha256=sha(O/'input_tests.json'),builder_report_sha256=sha(O/'builder_tests.json'),baseline_reproduction=runs[0],fixed_reproduction=runs[1],baseline_ui_sha256=sha(O/'baseline/AwningToolUI.cs'),marker_controls_ignore_mouse=True,marker_native_pixels_preserved=True,in_game_tested=False)
    (O/'verification_stamp.json').write_text(json.dumps(report,indent=2),encoding='utf8');print('Awning input verification PASS; exact baseline failure and corrected release scenario; game not executed')
if __name__=='__main__':main()
