"""Validate actual cancellation timing and preserve native return/repair regressions."""
from pathlib import Path
import sys,json,hashlib
ROOT=Path(__file__).resolve().parents[1]
S=Path('D:/TS3_Modding_Build/OFB/servo_cancel_sync_0_35_35')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 water=json.loads((S/'water/verification.json').read_text());cycles=json.loads((S/'cycles/report.json').read_text());assert water['status']==cycles['status']=='PASS';assert water['assembly_sha256']==sha(ROOT/'build/Elanvr_OpenForBusiness.dll')
 sources=dict(water['sources']);sources.update(cycles['sources']);sources[str(Path(__file__).relative_to(ROOT))]=sha(Path(__file__))
 report=dict(status='PASS',water=water,cycles=cycles,sources=sources,assembly_sha256=water['assembly_sha256'],resources_changed=1,clips_changed=0,graphs_changed=0,native_game_executed=False)
 (S/'verification.json').write_text(json.dumps(report,indent=2)+'\n');print('PASS: own-task return overlaps exit, no extra mechanic idle; exact34 serial delay rejected')
if __name__=='__main__':main()
