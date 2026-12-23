"""Frame strip around the pickup->carry handoff of a test bench run.

Usage: python tools/bench_handoff_frames.py <run dir> [seconds before] [seconds after] [fps]
Prints each event as video time (CARRY_WALK is logged when the route ENDS) and
writes <run>/handoff_strip.png (8 frames per row, row-major).
"""
import sys,re,json,subprocess,datetime,pathlib
run=pathlib.Path(sys.argv[1]);pre=float(sys.argv[2]) if len(sys.argv)>2 else 3;post=float(sys.argv[3]) if len(sys.argv)>3 else 5;fps=sys.argv[4] if len(sys.argv)>4 else '4'
r=json.load(open(run/'run.json',encoding='utf8'))
v0=datetime.datetime.fromisoformat(r['video_started'])
log=next((run/'logs').glob('OFBDebug_Export_*.xml')).read_text(encoding='utf8',errors='replace')
log=log[log.index('STEP_BEGIN; pickup_carry'):]
NAMES=('ANIM_HANDOFF_BEGIN','PICKUP_CARRY_HANDOFF','PICKUP_CARRY_ENTERED','ANIM_HANDOFF_END','PICKUP_RESULT','CARRY_HOLD','CARRY_WALK','CARRY_DROP')
ev={}
for m in re.finditer(r'<entry [^>]*localTime="([^"]+)"[^>]*>([^<]*)</entry>',log):
    for n in NAMES:
        if n in m.group(2) and n not in ev:
            t=datetime.datetime.fromisoformat(m.group(1)).replace(tzinfo=None);ev[n]=(t-v0).total_seconds()
for k,s in sorted(ev.items(),key=lambda x:x[1]):print('%-22s video t=%.2f'%(k,s))
anchor=ev.get('PICKUP_CARRY_HANDOFF',ev.get('PICKUP_RESULT'))
out=run/'handoff_strip.png';start=max(0,anchor-pre)
vf='fps=%s,crop=560:560:240:0,scale=280:280,tile=8x4'%fps
subprocess.run(['ffmpeg','-y','-loglevel','error','-ss','%.2f'%start,'-t','%.2f'%(pre+post),'-i',str(run/'bench.mp4'),'-vf',vf,'-frames:v','1',str(out)],check=True)
print('strip',out,'start %.2f anchor %.2f, %s fps, row-major 8 per row'%(start,anchor,fps))
