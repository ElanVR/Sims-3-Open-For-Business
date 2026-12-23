"""Measure original topology and execute production masks with TS3 Quaternion.

Only creates files in the new 0.27.1 stage. Does not run historical exporters.
"""
from pathlib import Path
import hashlib,json,subprocess,sys,shutil
import numpy as np
B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B/'tools'),str(B)]
O=Path('D:/TS3_Modding_Build/OFB/awning_orientation_0_27_1')
R=O/'research'; R.mkdir(parents=True,exist_ok=True)
import build_commercial_objects as C
from build_trade_objects import skeleton
from animation_retarget import rotate,COORDINATES
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def main():
    styles=json.loads((B/'local_ts3_commercial_objects/manifest.json').read_text(encoding='utf8'))['awning_styles']
    pieces=['HCap','HCapPole','QCap','HCorner','HExt','HT','QT','QExt','Isolated']
    rows=[]
    for style in styles:
        for piece in pieces:
            if piece=='Isolated':continue
            stem=style+piece; cres=C.original(stem+'_cres');mesh=C.original(stem+'_tslocator_gmdc')
            source,_=skeleton(cres);world=source.world(source.bind());p,q=world.get('root_rot',world[source.names[0]])
            groups=C.subsets(stem+'_tslocator_gmdc','root_rot')
            vertices=np.array([rotate(q,np.array(v))+p for g in groups for v in g['vertices']])
            roof=vertices[vertices[:,2]>2]
            native=np.array([rotate(COORDINATES,v)for v in roof])
            high=roof[roof[:,2]>roof[:,2].max()-.02]
            rows.append(dict(style=style,piece=piece,source_cres=str(cres),source_cres_sha256=sha(cres),source_mesh=str(mesh),source_mesh_sha256=sha(mesh),
                source_roof_min=roof.min(axis=0).tolist(),source_roof_max=roof.max(axis=0).tolist(),
                source_top_centroid=high.mean(axis=0).tolist(),native_roof_min=native.min(axis=0).tolist(),native_roof_max=native.max(axis=0).tolist()))
    # HCap open side is the negative TS2 Y edge. All thirteen cap bodies end
    # before positive Y=.35, while their opposite attachment reaches Y=-.425.
    caps=[r for r in rows if r['piece']=='HCap']
    assert len(caps)==13 and all(r['source_roof_min'][1]<-.42 and r['source_roof_max'][1]<.35 for r in caps)
    # Every QCap has its high/interior corner at TS2 (+X,-Y).
    qc=[r for r in rows if r['piece']=='QCap']
    assert len(qc)==13 and all(r['source_top_centroid'][0]>.08 and r['source_top_centroid'][1]<-.08 for r in qc)
    iface=B/'infrastructure/references/ts3/SimIFace.dll'
    code=subprocess.check_output([str(B/'tools/ilspy/ilspycmd.exe'),'-t','Sims3.SimIFace.Quaternion',str(iface)],text=True,encoding='utf8')
    quaternion=R/'Sims3.SimIFace.Quaternion.cs';quaternion.write_text(code,encoding='utf8')
    assert 'Vector3.CrossProduct(unitY, forward)'in code and 'xf.at = new Vector4(forward)'in code
    build=R/'topology_tests';build.mkdir(exist_ok=True)
    shutil.copyfile(iface,build/'SimIFace.dll')
    compiler=Path('C:/Windows/Microsoft.NET/Framework/v4.0.30319/csc.exe')
    exe=build/'AwningOrientationTests0271.exe'
    command=[str(compiler),'/nologo','/out:'+str(exe),'/reference:'+str(iface),str(B/'tests/AwningOrientationTests0271.cs'),str(B/'modules/core/build_buy/AwningGrid.cs'),str(B/'modules/shared/objects/awnings/scripts/AwningCatalog.cs')]
    baseline_grid=O/'baseline/sources/src/AwningGrid.cs'
    baseline_exe=build/'AwningOrientationBaseline0270.exe'
    baseline_command=list(command);baseline_command[2]='/out:'+str(baseline_exe);baseline_command[-2]=str(baseline_grid)
    baseline_compile=subprocess.run(baseline_command,capture_output=True,text=True)
    if baseline_compile.returncode:raise RuntimeError(baseline_compile.stdout+baseline_compile.stderr)
    baseline_run=subprocess.run([str(baseline_exe)],capture_output=True,text=True)
    (R/'topology_baseline_0270.log').write_text(baseline_run.stdout+baseline_run.stderr,encoding='utf8')
    assert baseline_run.returncode!=0 and 'measured open edge for HCap: actual=1; wanted=4'in baseline_run.stderr
    result=subprocess.run(command,capture_output=True,text=True)
    (R/'topology_compile.log').write_text(result.stdout+result.stderr,encoding='utf8')
    if result.returncode:raise RuntimeError(result.stdout+result.stderr)
    executed=subprocess.run([str(exe)],capture_output=True,text=True)
    (R/'topology_tests.log').write_text(executed.stdout+executed.stderr,encoding='utf8')
    report=dict(version='0.27.1',styles=styles,source_cases=rows,source_cases_count=len(rows),
        measured_base_masks=dict(HCap=4,HCapPole=4,QCap=12,HCorner=6,HExt=5,HT=11,QT=11,QExt_high_edge=4),
        measurement_notes=['HCap and QCap asymmetry checked across all 13 styles.','HCorner/HExt/HT/QT/QExt connection directions inspected in awningSlantBlue GMDC+CRES; ornate finials are not reliable height probes.','COORDINATES maps TS2 (x,y,z) to TS3 (-x,z,y).','Native Quaternion MakeFromForwardVector uses Cross(UnitY,forward); positive quarter turn maps +Z to +X.','Isolated mirrors HCap on original Y and is symmetric under a half turn.'],
        native_quaternion=dict(assembly=str(iface),assembly_sha256=sha(iface),decompiled=str(quaternion),decompiled_sha256=sha(quaternion)),
        production_grid=dict(path=str(B/'modules/core/build_buy/AwningGrid.cs'),sha256=sha(B/'modules/core/build_buy/AwningGrid.cs')),
        baseline_reproduction=dict(version='0.27.0',grid_path=str(baseline_grid),grid_sha256=sha(baseline_grid),exit_code=baseline_run.returncode,stdout=baseline_run.stdout,stderr=baseline_run.stderr,expected_failure='measured open edge for HCap: actual=1; wanted=4'),
        executable=dict(path=str(exe),sha256=sha(exe),exit_code=executed.returncode,stdout=executed.stdout,stderr=executed.stderr),
        native_game_render_executed=False)
    (R/'topology_contract.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(executed.stdout,end='')
    if executed.returncode:print(executed.stderr);raise SystemExit(executed.returncode)
if __name__=='__main__':main()
