from pathlib import Path
import subprocess,json,hashlib,re,sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def main():
 files=[B/'ui/employees/scripts/EmployeeMarkers.cs',B/'tests/EmployeeSphereTests.cs'];exe=O/'tests/EmployeeSphereTests.exe'
 for args in[[C,'/nologo','/out:'+str(exe)]+[str(f)for f in files],[str(exe)]]:
  r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 manifest=json.loads((O/'sphere_manifest.json').read_text(encoding='utf8'));source=files[0].read_text(encoding='utf8');assert all(str(k)+'UL'in source for k in manifest['models']);assert 'LoadLayout'not in source
 for row in manifest['resources']:assert hashlib.sha256((O/row['file']).read_bytes()).hexdigest()==row['sha256']
 # Execute the existing safe-namespace probe with this exact new class name,
 # redirecting its sole report into our new stage. It does not launch TS3.
 code=(B/'tools/probe_preview_namespace_0262.py').read_text(encoding='utf8').replace("'ClothingPreviewModel'","'EmployeeStatusSphere'").replace('ElanvrBusiness.ClothingPreviewModel','ElanvrBusiness.EmployeeStatusSphere').replace("(O/'namespace_probe.json')","(Path('"+O.as_posix()+"')/'namespace_probe.json')")
 probe=O/'research/probe_employee_namespace.py';probe.write_text(code,encoding='utf8');p=subprocess.run([sys.executable,str(probe)],capture_output=True,text=True)
 if p.returncode:raise RuntimeError(p.stdout+p.stderr)
 (O/'tests/employee_sphere.json').write_text(json.dumps(dict(result='PASS',output=r.stdout,native_game_tested=False,resource_count=len(manifest['resources']),sources={str(f.relative_to(B)):hashlib.sha256(f.read_bytes()).hexdigest()for f in files}),indent=2),encoding='utf8')
if __name__=='__main__':main()
