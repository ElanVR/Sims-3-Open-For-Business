"""Execute unchanged community discovery and deferred staffing with native boundaries doubled."""
from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1]
s=(B/'src/ClothingCommunity.cs').read_text(encoding='utf8')
a=s.index('public static class ClothingCommunity');z=s.index('public static bool SelectPurchase(',a)
code=s[:a]+s[a:z]+'public static void Stop(){CreatingStaff.Clear();}'+chr(125)+chr(125)
host=B/'build/CommunityRestaurantProduction.cs';host.write_text(code,encoding='utf8')
exe=B/'build/CommunityRestaurantTests.exe'
files=[host,B/'tests/CommunityRestaurantTests.cs',B/'src/BusinessModel.cs']
p=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo','/out:'+str(exe)]+[str(f)for f in files],capture_output=True,text=True)
print(p.stdout,p.stderr)
if p.returncode:raise SystemExit(p.returncode)
p=subprocess.run([str(exe)],capture_output=True,text=True);print(p.stdout,p.stderr)
(B/'build/community_restaurant_tests.json').write_text(json.dumps(dict(exit_code=p.returncode,output=p.stdout,stderr=p.stderr,native_game_executed=False,production_sha256={f:hashlib.sha256((B/'src'/f).read_bytes()).hexdigest()for f in ['ClothingCommunity.cs','BusinessModel.cs','BusinessSession.cs','Market.cs']}),indent=2),encoding='utf8')
raise SystemExit(p.returncode)
