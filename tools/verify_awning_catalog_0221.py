"""Check the adapted native layout and run both production awning test hosts."""
from pathlib import Path
import hashlib,json,subprocess,sys,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_foundation_0_22_1')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
    manifest=json.loads((O/'manifest.json').read_text(encoding='utf8'));record=manifest['resources'][0]
    path=O/record['file'];assert sha(path)==record['sha256']
    root=E.parse(path).getroot();native=E.parse(manifest['native_source']).getroot()
    def find(r,cid):return next(o for o in r.iter('object') if (p:=o.find("prop[@name='ControlID']")) is not None and int(p.get('value'),0)==cid)
    old=find(native,697088);panel=find(root,0xd0fb9010)
    assert E.canonicalize(E.tostring(old.find("prop[@name='FillDrawable']")),strip_text=True)==E.canonicalize(E.tostring(panel.find("prop[@name='FillDrawable']")),strip_text=True)
    grid=find(root,0xd0fb9012);assert grid.get('cls')=='ExpandableCatalogGrid'
    assert grid.find("prop[@name='LayoutName']").get('value')=='BuildExpandableCatalogGrid'
    assert grid.find("prop[@name='VisibleRows']").get('value')=='2'
    ids=[int(p.get('value'),0)for p in root.iter('prop')if p.get('name')=='ControlID'and int(p.get('value'),0)]
    assert len(ids)==len(set(ids))and all(i>=0xd0fb9000 for i in ids)
    for cid in [0x20,0x21,0x23,0x24]:assert find(root,0xd0fb9000+cid) is not None
    assert 'Foundations:Normal'not in path.read_text(encoding='utf8')and 'Diagonal'not in path.read_text(encoding='utf8')
    for prop in root.iter('prop'):
        if 'count'in prop.attrib:assert len(prop)==int(prop.get('count')),(prop.attrib,len(prop))
    # Compile the original production grid/builder regression host to THIS new
    # stage. Never overwrite the frozen 0.22.0 reports or test executables.
    exe=O/'AwningRuntimeTests.exe';sources=['src/AwningGrid.cs','src/AwningBuilder.cs','src/AwningCatalog.cs','tests/AwningRuntimeBoundary.cs','tests/AwningRuntimeTests.cs']
    run=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),*[str(B/f)for f in sources]],capture_output=True,text=True)
    if not run.returncode:run=subprocess.run([str(exe)],capture_output=True,text=True)
    (O/'builder_tests.json').write_text(json.dumps(dict(exit_code=run.returncode,stdout=run.stdout,stderr=run.stderr,in_game_tested=False),indent=2),encoding='utf8')
    print(run.stdout,run.stderr);assert run.returncode==0
    run=subprocess.run([sys.executable,str(B/'tests/run_awning_catalog_tests.py')],capture_output=True,text=True)
    print(run.stdout,run.stderr);assert run.returncode==0
    compiled=json.loads((B/'build/compile_manifest.json').read_text(encoding='utf8'))
    assert compiled['version']=='0.22.1.0'and compiled['assembly_sha256']==sha(B/'build/Elanvr_OpenForBusiness.dll')
    before=json.loads((O/'baseline/compile_manifest.json').read_text(encoding='utf8'))['sources'];current=compiled['sources']
    changed=sorted(k.replace('\\','/')for k in before if before[k]!=current[k]);added=sorted(k.replace('\\','/')for k in set(current)-set(before))
    assert changed==['src/AwningToolUI.cs','src/Bootstrap.cs']and added==['src/AwningDrag.cs']
    assert set(before)<=set(current)
    for file,value in current.items():assert sha(B/file)==value,file
    report=dict(status='PASS',version='0.22.1',layout_sha256=sha(path),asset_manifest_sha256=sha(O/'manifest.json'),assembly_sha256=compiled['assembly_sha256'],sources=current,changed_sources=changed,added_sources=added,builder_report_sha256=sha(O/'builder_tests.json'),catalog_report_sha256=sha(O/'catalog_tests.json'),native_build_layout_overwritten=False,in_game_tested=False)
    (O/'verification_stamp.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print('Awning foundation catalog verification PASS')
if __name__=='__main__':main()
