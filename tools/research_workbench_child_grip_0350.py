"""Native child hand-slot calibration; retain original child remote animation."""
import sys,hashlib
from pathlib import Path
from research_workbenches_0350 import B,O,dump
sys.path.insert(0,str(B))
from dbpf import read_index,read_resource,read_namemap
def main():
 p=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package');entries=read_index(p);names=read_namemap(p,entries);e=next(e for e in entries if e[0]==0x0355e0a6 and names.get(e[2])=='cuBottomShortsPEnormal');raw=read_resource(p,e);out=O/'research/child_remote';out.mkdir(exist_ok=True);f=out/'cuBottomShortsPEnormal.bond';f.write_bytes(raw);dump(out/'native_grip.json',dict(package=str(p),tgi=list(e[:3]),name=names[e[2]],file=str(f),sha256=hashlib.sha256(raw).hexdigest(),source_age='child',native_game_executed=False));print('Native child hand-slot BOND extracted:',names[e[2]])
if __name__=='__main__':main()
