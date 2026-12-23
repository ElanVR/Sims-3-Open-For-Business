"""Exercise the production tool with literal authored XML, in isolated staging.

The baseline probe intentionally rejects values outside uint32. This proves an
asset contract failure, not how TS3's binary XML loader responds to that failure.
The scene and world boundaries remain managed doubles; this is not render proof.
"""
from pathlib import Path
import hashlib
import json
import os
import subprocess
import sys

B = Path(__file__).resolve().parents[1]
O = Path('D:/TS3_Modding_Build/OFB/awning_0_27_0')
CSC = Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def boundary_source():
    s = (B / 'tests/AwningRuntimeBoundary.cs').read_text(encoding='utf8')
    s = s.replace('public struct ResourceKey{', 'public struct ResourceKey{public string Name;public static ResourceKey CreateUILayoutKey(string name,uint group){ResourceKey k=new ResourceKey();k.Name=name;return k;}')
    s = s.replace('InstanceId=i;TypeId=t;GroupId=g;', 'Name=null;InstanceId=i;TypeId=t;GroupId=g;')
    s = s.replace('public struct ObjectGuid{', 'public struct ObjectGuid{public static ObjectGuid InvalidObjectGuid;public static bool operator ==(ObjectGuid a,ObjectGuid b){return a.Id==b.Id;}public static bool operator !=(ObjectGuid a,ObjectGuid b){return a.Id!=b.Id;}public override bool Equals(object o){return o is ObjectGuid&&((ObjectGuid)o).Id==Id;}public override int GetHashCode(){return Id.GetHashCode();}')
    s = s.replace('public struct Vector3{', 'public struct Vector3{public static Vector3 Zero;')
    s = s.replace('public static class World{', 'public static class World{public static bool GetScreenSpacePos(Vector3 p,out Sims3.UI.Vector2 v){v=new Sims3.UI.Vector2(100+p.x*10,300-p.z*10-p.y*20);return true;}public static Vector3 Pick;public static int DisplayLevel;public struct DisplayInfo{public int mCurrent;}public static DisplayInfo LotGetDisplayLevelInfo(ulong id){return new DisplayInfo{mCurrent=DisplayLevel};}public static bool PickFloorAtWindowPoint(int x,int y,ref Vector3 p){p=Pick;return true;}public static ObjectGuid HandToolGetObjectHeld(){return ObjectGuid.InvalidObjectGuid;}public static event EventHandler OnUndoRedoStateChangeCallback;')
    s = s.replace('public static class Bootstrap{', 'public static class Bootstrap{public static bool Ready;public static int Generation=1;')
    s = s.replace('namespace Sims3.SimIFace{', 'namespace Sims3.SimIFace{public struct Color{public uint ARGB;public Color(uint c){ARGB=c;}}')
    return s


BASELINE_PROBE = r'''
using System;using System.IO;using Sims3.SimIFace;using Sims3.UI;
class AwningAssetBaselineProbe
{
 static int Main(){int failed=0;foreach(string name in new[]{"Button","Catalog","Marker"}){
  try{UIManager.LoadLayoutAndAddToWindow(ResourceKey.CreateUILayoutKey("Elanvr.OpenForBusiness.Awning."+name,0),new Window());Console.WriteLine("ASSET_ACCEPTED "+name);}
  catch(InvalidDataException e){Console.WriteLine("ASSET_CONTRACT_REJECT "+name+" "+e.Message);failed++;}
 }Console.WriteLine("Baseline strict XML rejection count="+failed+"; native loader and render not executed");return failed==2?1:2;}
}
'''


def main():
    baseline = '--baseline' in sys.argv
    legacy = '--legacy-baseline' in sys.argv
    scenario = '--scenario' in sys.argv
    name = 'baseline_layout_reproduction' if baseline else 'legacy_baseline' if legacy else 'fixed_scenario' if scenario else 'input_tests'
    folder = O / (name + '_build')
    folder.mkdir(parents=True, exist_ok=True)
    generated = folder / 'AwningInputNativeBoundary.cs'
    generated.write_text(boundary_source(), encoding='utf8')
    sources = [B / ('src/' + n + '.cs') for n in (
        'AwningDrag', 'AwningGrid', 'AwningBuilder', 'AwningCatalog',
        'AwningToolUI', 'AwningSceneInput', 'AwningMarker')]
    sources.append(B / 'tests/AwningInputBoundary.cs')
    if legacy:
        sources[4] = Path('D:/TS3_Modding_Build/OFB/awning_input_0_22_2/baseline/AwningToolUI.cs')
    if baseline:
        probe = folder / 'AwningAssetBaselineProbe.cs'
        probe.write_text(BASELINE_PROBE, encoding='utf8')
        sources.append(probe)
        layout_root = O / 'baseline/ui/awning_tool/layouts'
    else:
        sources.append(B / ('tests/AwningInputBaselineTests.cs' if legacy or scenario else 'tests/AwningInputTests.cs'))
        layout_root = B / 'ui/awning_tool/layouts'
    exe = folder / 'AwningInputTests.exe'
    result = subprocess.run([str(CSC), '/nologo', '/r:System.Xml.dll', '/out:' + str(exe), str(generated), *map(str, sources)], cwd=B, capture_output=True, text=True)
    compiled = result.returncode == 0
    if compiled:
        env = os.environ.copy()
        env['OFB_AWNING_LAYOUT_ROOT'] = str(layout_root)
        result = subprocess.run([str(exe)], cwd=B, env=env, capture_output=True, text=True)
    print(result.stdout, result.stderr)
    expected = 1 if baseline or legacy else 0
    report = dict(
        status='EXPECTED_BASELINE_FAILURE' if (baseline or legacy) and compiled and result.returncode == expected else 'PASS' if compiled and result.returncode == expected else 'FAIL',
        exit_code=result.returncode, expected_exit_code=expected, compiled=compiled,
        output=result.stdout, stderr=result.stderr,
        layout_root=str(layout_root), literal_xml_ids=True, native_loader_executed=False,
        native_game_executed=False,
        sources={str(p.relative_to(B)) if p.is_relative_to(B) else str(p): sha(p) for p in sources},
        generated_boundary_sha256=sha(generated), runner_sha256=sha(Path(__file__)),
        layouts={p.name: sha(p) for p in sorted(layout_root.glob('*.xml')) if not p.name.endswith('.Palette.xml')},
    )
    (O / (name + '.json')).write_text(json.dumps(report, indent=2), encoding='utf8')
    raise SystemExit(result.returncode if compiled else 3)


if __name__ == '__main__':
    main()
