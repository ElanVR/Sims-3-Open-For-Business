"""Salon scene requests must outlast the longest salon clip (0.36.27).

Real logs (OFBDebug_Export_43326C5D / B0129388) show SacsTimeoutException on
state 'Bad' after ~10.1 sim minutes. The request passed a 10-sim-minute limit
while the TS2 stop-bad clip lasts 12.6 s. SimIFace converts the limit with
ticks = 60*minutes/1.6, and the native default (StateMachineClient.DefaultTimeout,
set in its .cctor) is 60.

Checks:
- SalonAnimation declares PhaseTimeout = 60 (native default) and every
  RequestState in it uses PhaseTimeout, with no literal limit;
- each salon phase lasts, in sim minutes, under half of PhaseTimeout. The
  conversion comes from the logs: a 12.6 s Bad took 10.13 sim minutes.
- control: the old 10-minute limit fails the same rule for Bad.
"""
from pathlib import Path
import json,re,sys
B=Path(__file__).resolve().parents[1]
ASSETS=Path('D:/TS3_Modding_Build/OFB/salon_0_28_0/assets_verification.json')
SIM_MINUTES_PER_SECOND=10.13/12.6  # measured: Bad request, 12.6 s clip, normal speed
def fits(limit,durations):return all(s*SIM_MINUTES_PER_SECOND*2<=limit for s in durations.values())
def main():
 text=(B/'src/SalonAnimation.cs').read_text(encoding='utf8');ok=True
 m=re.search(r'private const int PhaseTimeout=(\d+);',text)
 limit=int(m.group(1))if m else None
 print('PhaseTimeout:',limit);ok&=limit==60
 calls=re.findall(r'RequestState\(([^;]*?)\);',text)
 bad=[c for c in calls if not c.rstrip().endswith('PhaseTimeout')]
 print('RequestState calls:',len(calls),'without PhaseTimeout:',len(bad));ok&=len(calls)>=2 and not bad
 graphs=json.loads(ASSETS.read_text(encoding='utf8'))['graphs']
 for g in graphs:
  d=g['durations'];longest=max(d,key=d.get)
  print(' graph durations (s):',d,'longest',longest,'= %.1f sim min'%(d[longest]*SIM_MINUTES_PER_SECOND))
  ok&=limit is not None and fits(limit,d)
  control=fits(10,d);print('  control, old limit 10 fits:',control);ok&=not control
 print('PASS'if ok else'FAIL');return 0 if ok else 1
if __name__=='__main__':raise SystemExit(main())
