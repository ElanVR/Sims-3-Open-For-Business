"""Original Servo repair and brick spectator skeletal scenes in private staging."""
from pathlib import Path
import concurrent.futures
import hashlib
import inspect
import json
import sys

ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
import build_business_scenes_0340 as body
import build_workbench_animations_0350 as motion
import build_workbench_servo_motion_0350 as graphs
from research_workbenches_0350 import O,dump
from ts2_reader import Package

OUT=O/'secondary_motion_0352'
ANIMS=O/'research/animations'


def specs():
    rows=[]
    for phase,suffix in [('Start','start'),('Loop','loop'),('Stop','stop')]:
        a='a2o-servo-repair-repairer-'+suffix
        b='o2a-servo-repair-repairee-'+suffix
        rows.extend([('ServoRepair',phase,'x',a,'a',b),('ServoRepair',phase,'y',b,'a',a)])
    for phase,source in [('Flail','a-servo-malfunction-armsFlail-overlay'),
                         ('Spin','a-servo-malfunction-headSpin-overlay'),
                         ('Break','a-servo-break'),('Broken','a-servo-broken-pose')]:
        rows.append(('ServoFault',phase,'x',source,'a',None))
    for age in ['a','c']:
        rows.extend([
            ('Watch'+age,'Shrug','x',age+'-react-shrug-standing',age,None),
            ('Watch'+age,'Nod','x',age+'-react-nod-single' if age=='a' else 'c-reaction-nod',age,None),
            ('Watch'+age,'Start','x',age+'-react-cheer-start-standing',age,None),
            ('Watch'+age,'Clap','x',age+'-react-cheer-loopClap-standing',age,None),
            ('Watch'+age,'Stop','x',age+'-react-cheer-stop-standing',age,None),
        ])
    rows.append(('Watcha','Approval','x','a-react-acknowledge-approve-locomotion','a',None))
    return rows


def extract():
    names={row[3].lower()+'_anim' for row in specs()}|{'o-screwdriver-pose-rh-servo-repair_anim'}
    catalog=json.loads((ROOT/'research/animations/ts2_catalog.json').read_text(encoding='utf8'))
    selected=[r for r in catalog if r['name'].lower() in names]
    assert {r['name'].lower() for r in selected}==names, names-{r['name'].lower() for r in selected}
    packages={}
    for row in selected:
        path=ANIMS/(row['name']+'.bin')
        if path.exists() and motion.sha(path)==row['sha256']:continue
        package=packages.get(row['package'])
        if package is None:packages.clear();package=Package(row['package']);packages[row['package']]=package
        key=tuple(int(v,16) for v in row['tgi'])
        raw=package.read(next(e for e in package.entries if e[:3]==key))
        assert hashlib.sha256(raw).hexdigest()==row['sha256']
        path.write_bytes(raw)
    dump(OUT/'original_sources.json',selected)


def convert(spec):
    kind,phase,role,source,age,peer=spec
    body.OUT=OUT;body.A=ANIMS
    scope=dict(body.__dict__)
    code=inspect.getsource(body.convert).replace('elanvrOFB0340_','elanvrOFB0352_')
    code=code.replace("count=math.ceil(anim['duration_ms']*.03)+1","count=max(2,math.ceil(anim['duration_ms']*.03)+1)")
    # Sparse overlays and the Servo's receiving role author arms with FK.
    # Dormant hand/foot controllers must not pin those limbs to bind goals.
    code=code.replace('tp,feet=retarget(ss,tgt,sp);',
        "tp,feet=retarget(ss,tgt,sp,feet=any(c['begin'] in [high_hash(s+'_thigh') for s in 'lr'] for c in anim['targets'][0]['ik']));")
    code=code.replace("for s in'lr':\n   p=", "for s in'lr':\n   if not any(c['begin']==high_hash(s+'_upperarm') for c in anim['targets'][0]['ik']):continue\n   p=")
    exec(code,scope)
    task=dict(source=source,source_age=age,target_age=age,role=role,scaled_original=False)
    other=dict(source=peer,source_age='a') if peer else None
    row=scope['convert']((task,other),True)
    row.update(kind=kind,phase=phase,role=role)
    return row


def main():
    OUT.mkdir(exist_ok=True)
    extract()
    with concurrent.futures.ProcessPoolExecutor(max_workers=3) as pool:
        rows=list(pool.map(convert,specs()))
    graphs.OUT=OUT;motion.OUT=OUT
    tool=motion.prop_clip('ServoRepair','Tool','tool','accessoryToolsScrewDriver',
                          'o-screwdriver-pose-rh-servo-repair','r_hand_grip')
    rows.append(tool)
    for kind in ['ServoRepair','ServoFault','Watcha','Watchc']:
        phases={}
        for row in rows:
            if row.get('kind')==kind:phases.setdefault(row['phase'],{})[row['role']]=row
        if kind=='ServoRepair':
            for phase in phases:phases[phase]['tool']=tool
        for phase in list(phases):phases[phase+'2']=dict(phases[phase])
        actors=sorted({actor for state in phases.values() for actor in state})
        rows.append(graphs.graph('ElanvrOFB0352'+kind,phases,actors))
    dump(OUT/'manifest.json',dict(version='0.35.2',resources=rows,native_game_executed=False,
         limitations=['Skeletal conversion; original audio and facial morphs remain unconverted.']))
    print(len(rows),'secondary original animation resources')


if __name__=='__main__':main()
