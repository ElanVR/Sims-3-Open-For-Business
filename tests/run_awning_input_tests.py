from pathlib import Path
import json, subprocess, sys
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2')
# Extend the existing builder's native boundary, then exercise the REAL UI,
# queue, geometry rules and builder together. Keep historical fixture intact.
s=(B/'tests/AwningRuntimeBoundary.cs').read_text(encoding='utf8')
s=s.replace('public struct ResourceKey{','public struct ResourceKey{public string Name;public static ResourceKey CreateUILayoutKey(string name,uint group){ResourceKey k=new ResourceKey();k.Name=name;return k;}')
s=s.replace('InstanceId=i;TypeId=t;GroupId=g;','Name=null;InstanceId=i;TypeId=t;GroupId=g;')
s=s.replace('public struct ObjectGuid{','public struct ObjectGuid{public static ObjectGuid InvalidObjectGuid;public static bool operator ==(ObjectGuid a,ObjectGuid b){return a.Id==b.Id;}public static bool operator !=(ObjectGuid a,ObjectGuid b){return a.Id!=b.Id;}public override bool Equals(object o){return o is ObjectGuid&&((ObjectGuid)o).Id==Id;}public override int GetHashCode(){return Id.GetHashCode();}')
s=s.replace('public struct Vector3{','public struct Vector3{public static Vector3 Zero;')
s=s.replace('public static class World{','public static class World{public static bool GetScreenSpacePos(Vector3 p,out Sims3.UI.Vector2 v){v=new Sims3.UI.Vector2(100+p.x*10,300-p.z*10-p.y*20);return true;}public static Vector3 Pick;public static int DisplayLevel;public struct DisplayInfo{public int mCurrent;}public static DisplayInfo LotGetDisplayLevelInfo(ulong id){return new DisplayInfo{mCurrent=DisplayLevel};}public static bool PickFloorAtWindowPoint(int x,int y,ref Vector3 p){p=Pick;return true;}public static ObjectGuid HandToolGetObjectHeld(){return ObjectGuid.InvalidObjectGuid;}public static event EventHandler OnUndoRedoStateChangeCallback;')
s=s.replace('public static class Bootstrap{','public static class Bootstrap{public static bool Ready;public static int Generation=1;')
s=s.replace('namespace Sims3.SimIFace{','namespace Sims3.SimIFace{public struct Color{public uint ARGB;public Color(uint c){ARGB=c;}}')
p=O/'AwningInputNativeBoundary.cs';p.write_text(s,encoding='utf8')
sources=['src/AwningDrag.cs','src/AwningGrid.cs','src/AwningBuilder.cs','src/AwningCatalog.cs','src/AwningToolUI.cs','src/AwningSceneInput.cs','src/AwningMarker.cs','tests/AwningInputBoundary.cs','tests/AwningInputTests.cs']
if '--baseline'in sys.argv:sources[sources.index('src/AwningToolUI.cs')]=str(O/'baseline/AwningToolUI.cs')
if '--baseline'in sys.argv or '--scenario'in sys.argv:sources[-1]='tests/AwningInputBaselineTests.cs'
exe=O/'AwningInputTests.exe'
run=subprocess.run(['C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe','/nologo','/out:'+str(exe),str(p),*[str(B/f)for f in sources]],capture_output=True,text=True)
if not run.returncode:run=subprocess.run([str(exe)],capture_output=True,text=True)
print(run.stdout,run.stderr)
(O/('baseline_failure.json'if '--baseline'in sys.argv else'fixed_scenario.json'if '--scenario'in sys.argv else'input_tests.json')).write_text(json.dumps(dict(status='PASS'if not run.returncode else'FAIL',exit_code=run.returncode,output=run.stdout,stderr=run.stderr,production_sources=sources[:7],in_game_tested=False),indent=2),encoding='utf8')
raise SystemExit(run.returncode)
