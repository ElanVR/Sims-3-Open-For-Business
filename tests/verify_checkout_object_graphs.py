"""Audit native object choreography and exact candidate checkout resources.

This inspects native graphs/code, packaged motion clocks and allowed bit edits;
it does not simulate the proprietary SACS/animation scheduler.
"""
import hashlib,json,struct,sys
from pathlib import Path
BASE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(BASE/'tools'))
from checkout_object_graphs import chunks,root_flag_offset,from_package,KEYS
from verify_trade_synchronization import inspect
from clip_verify import read_clip
from dbpf import read_index,read_resource
from s3py.helpers import FNV32

def verify():
    checks=0
    def check(value,label):
        nonlocal checks
        if not value:raise AssertionError(label)
        checks+=1
    native=Path('D:/TS3_Modding_Diagnostics/comparison_0_9_6_to_0_11_5/Native_tattoochairreal.jazz')
    native_code=native.with_name('NativeTattooChair.cs')
    raw=native.read_bytes();source=native_code.read_text(encoding='utf-8-sig')
    root=[o for o,n in chunks(raw)if raw[o:o+4]==b'S_SM'][0]
    check(struct.unpack_from('<I',raw,root_flag_offset(raw,root))[0]&1,'native multi-actor TattooChair graph is UnilateralActor')
    check('AnimateSim("Tattoo");' in source and 'SetActor(Target.ActorForTattooed, instanceActor);' in source,'native owner starts both Sims from one request')
    x,y=FNV32.hash('x'),FNV32.hash('y')
    pairs=[s for s in inspect(raw).values()if {x,y}.issubset({p['actor']for p in s['plays']})]
    check(any(len(s['plays'])>=4 for s in pairs),'native object phase includes both Sims and accessory objects')
    check(all(not s['flags']&0x40 for s in pairs),'native unilateral Sim/object phases are not bilateral Synchronized states')
    check(any(all(not p['flags']&0x800 for p in s['plays'])for s in pairs if len(s['plays'])>=4),'native object choreography does not require social CLIP names')
    package=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.6/Elanvr_OpenForBusiness_TS3.package')
    resources={(e[0],e[1],e[2]):read_resource(package,e)for e in read_index(package)}
    replacements,changes=from_package(package);phases=[]
    for key,modified in replacements.items():
        original=resources[key]
        check(len(original)==len(modified),'graph length and RCOL offsets unchanged')
        allowed=set()
        for change in next(c['changes']for c in changes if tuple(c['key'])==key):allowed.update(range(change['offset'],change['offset']+4))
        check(all(a==b or n in allowed for n,(a,b)in enumerate(zip(original,modified))),'only root/state flags may change')
        for offset,length in chunks(original):
            if original[offset:offset+4]not in (b'S_SM',b'S_St'):check(original[offset:offset+length]==modified[offset:offset+length],'decision/play/actor chunks byte-identical')
        root=[o for o,n in chunks(modified)if modified[o:o+4]==b'S_SM'][0]
        check(struct.unpack_from('<I',modified,root_flag_offset(modified,root))[0]==1,'candidate uses single-owner object phase')
        states=inspect(modified)
        for name in ('Start','Loop1','Loop2','Money'):
            state=states[FNV32.hash(name)];plays=state['plays'];actors={p['actor']for p in plays}
            check({x,y}.issubset(actors)and len(actors)==len(plays),'both Sims appear exactly once in shared phase')
            check(not state['flags']&0x48,'checkout object phase is finite and not bilateral')
            if name=='Money':check(actors=={FNV32.hash(n)for n in ('x','y','register','customerCash','cashierCash')},'all five checkout actors start from same phase roots')
            clocks=[]
            for play in plays:
                check(not play['flags']&0x882,'finite nonsocial clips cannot loop or independently interrupt')
                check(play['speed']==1 and play['timing_priority']==10000,'same timing speed/priority')
                obj=play['actor']not in (x,y)
                check(bool(play['flags']&0x2000)==obj,'accessory tracks retain ObjectOnly binding')
                clip=read_clip(resources[0x6b20c4f3,0,play['instance']])
                check(FNV32.hash(clip['actor'])==play['actor'],'actual packaged CLIP actor matches Play binding')
                clocks.append((clip['frames'],clip['dt']))
            check(len(set(clocks))==1,'every actor has the same phase duration')
            phases.append(dict(graph=KEYS[key],phase=name,actors=len(plays),frames=clocks[0][0]))
    return dict(assertions=checks,changes=changes,phases=phases,native_graph=str(native),native_graph_sha256=hashlib.sha256(native.read_bytes()).hexdigest(),native_source=str(native_code),native_source_sha256=hashlib.sha256(native_code.read_bytes()).hexdigest(),in_game_tested=False,limitation='Root/state contract and byte preservation checked; SACS playback and rendering require TS3.')

if __name__=='__main__':
    report=verify();(BASE/'build/checkout_object_graph_report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(str(report['assertions'])+' native object graph assertions passed (byte/clock audit; no TS3 runtime)')
