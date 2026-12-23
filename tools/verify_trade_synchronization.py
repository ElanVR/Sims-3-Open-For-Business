"""Audit the actual shared Jazz decision graphs and their packed clip clocks.

Native social_askFor has one synchronized state with parallel x/y Play roots,
both using TimingNormal. This checks that contract without inventing a SACS
simulation or claiming that an offline graph inspection proves engine timing.
No animation resources are generated or modified.
"""
import hashlib,json,struct,sys
from pathlib import Path
from animation_retarget import BASE
from build_business_animations import rcol_chunks
from clip_verify import read_clip
from s3py.helpers import FNV32


def inspect(raw):
    parts=rcol_chunks(raw)
    chunks=[raw[p:p+n]for p,n in parts]
    actors={i:struct.unpack_from('<II',c,8)for i,c in enumerate(chunks)if c[:4]==b'S_AD'}
    states={}
    for c in chunks:
        if c[:4]!=b'S_St':continue
        name,flags,dg=struct.unpack_from('<III',c,8)
        graph=chunks[dg&0xfffffff]
        if graph[:4]!=b'S_DG':raise AssertionError('state decision graph missing')
        count=struct.unpack_from('<I',graph,12)[0]
        roots=[v&0xfffffff for v in struct.unpack_from('<'+'I'*count,graph,16)]
        entries=[]
        for index in roots:
            node=chunks[index]
            if node[:4]!=b'Play':continue
            # Parse variable ActorSlot/ActorSuffix/Unicode fields instead of
            # assuming our empty template's fixed Play flags offset.
            count=struct.unpack_from('<I',node,40)[0];p=56+16*count
            suffixes=struct.unpack_from('<I',node,p)[0];p+=4+8*suffixes
            assert struct.unpack_from('<I',node,p)[0]==0xdeadbeef;p+=20
            for _ in range(2):
                n=struct.unpack_from('<I',node,p)[0]
                p+=4+(2*n+2 if n else 0);p=(p+3)//4*4
            assert struct.unpack_from('<I',node,p)[0]==0xdeadbeef;p+=4
            actor_index=struct.unpack_from('<I',node,p+28)[0]&0xfffffff
            entries.append(dict(node=index,actor=actors[actor_index][0],
                actor_flags=actors[actor_index][1],instance=struct.unpack_from('<Q',node,8)[0],
                flags=struct.unpack_from('<I',node,p)[0],speed=struct.unpack_from('<f',node,p+24)[0],
                timing_priority=struct.unpack_from('<I',node,p+32)[0]))
        states[name]=dict(flags=flags,roots=roots,plays=entries)
    return states


def verify():
    checks=0
    def check(value,message):
        nonlocal checks
        if not value:raise AssertionError(message)
        checks+=1
    native=Path('D:/TS3_Modding_Diagnostics/trade_0_10/social_askFor.jazz')
    native_states=inspect(native.read_bytes())
    x,y=FNV32.hash('x'),FNV32.hash('y')
    native_pair=[s for s in native_states.values()if {p['actor']for p in s['plays']}=={x,y}]
    check(bool(native_pair),'primary native social contains both actors in a shared state')
    for state in native_pair:
        check(bool(state['flags']&0x40),'native pair state is Synchronized')
        check(all(p['flags']&0x60==0 for p in state['plays']),'native pair uses TimingNormal, not an invented clock master/slave')
        check(all(p['actor_flags']==0 for p in state['plays']),'native actor definitions use zero flags')
    folder=BASE/'local_ts3_trade_animations'
    manifest=json.loads((folder/'manifest.json').read_text())
    clips={c['instance']:read_clip((folder/c['file']).read_bytes())for c in manifest['clips']}
    phases=[]
    for resource in manifest['resources']:
        if resource['type']!=0x02d5df13:continue
        states=inspect((folder/resource['file']).read_bytes())
        paired='Checkout'in resource['name']
        for name in ('Start','Loop','Loop1','Loop2','Loop3','Money','End'):
            state=states.get(FNV32.hash(name))
            if not state:continue
            plays=state['plays'];actors={p['actor']for p in plays}
            check(len(actors)==len(plays),'one Play root per actor, no duplicate start in '+resource['name']+'/'+name)
            check(x in actors,'shared phase includes controlling Sim')
            if paired:
                check(y in actors and bool(state['flags']&0x40),'checkout pair shares a Synchronized decision graph')
                check(not state['flags']&8,'checkout phase must not be a looping state')
            if name=='Money':
                check(actors=={FNV32.hash(n)for n in ('x','y','register','customerCash','cashierCash')},'Money includes all five actors in the same decision graph')
            clocks=[]
            for play in plays:
                check(play['actor_flags']==0,'actor definition agrees with native shared social')
                check(play['flags']&0x60==0,'TimingNormal preserved for shared phase')
                if paired:check(not play['flags']&0x82,'checkout phase cannot LoopAsNeeded or interrupt before ending')
                check(play['speed']==1 and play['timing_priority']==10000,'all participants retain the same native clock speed and timing priority')
                check(play['instance']in clips,'root resolves to a packaged CLIP')
                clip=clips[play['instance']]
                check(FNV32.hash(clip['actor'])==play['actor'],'CLIP binding agrees with Play actor')
                clocks.append((clip['frames'],clip['dt']))
            check(len(set(clocks))==1,'all participating CLIPs share frame count and frame duration')
            phases.append(dict(graph=resource['name'],state=name,parallel_actors=len(plays),frames=clocks[0][0]))
    report=dict(assertions=checks,phases=phases,native_graph=str(native),
        native_graph_sha256=hashlib.sha256(native.read_bytes()).hexdigest(),
        in_game_tested=False,
        conclusion='Checkout phases are finite shared graphs. Use native AnimateJoinSims: request x without yield, then y with yield. The prior global-plus-timer protocol was desynchronized in real 0.10.6 logs.',
        limitation='Inspection confirms graph and clip structure; actual playback synchronization requires a TS3 runtime test.')
    return report


if __name__=='__main__':
    report=verify()
    destination=BASE/'build'
    destination.mkdir(exist_ok=True)
    (destination/'shared_graph_report.json').write_text(json.dumps(report,indent=2))
    print(json.dumps(dict(assertions=report['assertions'],phases=len(report['phases']),in_game_tested=False),indent=2))
