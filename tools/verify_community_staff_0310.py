from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0/tests');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def main():
 files=[B/'modules/shared/employees/CommunityStaff.cs',B/'tests/CommunityStaffTests.cs'];exe=O/'CommunityStaffTests.exe'
 for args in[[C,'/nologo','/out:'+str(exe)]+[str(f)for f in files],[str(exe)]]:
  r=subprocess.run(args,capture_output=True,text=True);print(r.stdout,r.stderr);assert r.returncode==0
 (O/'community_staff.json').write_text(json.dumps(dict(result='PASS',output=r.stdout,native_game_tested=False,sources={str(f.relative_to(B)):hashlib.sha256(f.read_bytes()).hexdigest()for f in files}),indent=2),encoding='utf8')
if __name__=='__main__':main()
