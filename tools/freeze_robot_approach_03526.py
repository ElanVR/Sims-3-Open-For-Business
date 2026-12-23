"""Freeze canonical inputs before the full regression; no production mutations."""
from pathlib import Path
import sys,json,hashlib,shutil,os
ROOT=Path(__file__).resolve().parents[1];sys.path.insert(0,str(ROOT));import project
S=Path('D:/TS3_Modding_Build/OFB/robot_approach_0_35_26');C=S/'checkpoint'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 files=set()
 for row in project.current_sources():
  p=ROOT/row['new'];assert os.path.samefile(p,ROOT/row['old']),row;files.add(p)
  dest=C/'sources'/row['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(p,dest)
 for folder in ['tools','tests']:
  files.update(p for p in(ROOT/folder).rglob('*')if p.suffix in ['.py','.cs']and '__pycache__'not in p.parts)
 files.update(ROOT.glob('*.py'));files.update([ROOT/'.project/current_sources.json',ROOT/'docs/PUERTAS_Y_APROXIMACION_ROBOTS_0_35_26.md'])
 data={p.relative_to(ROOT).as_posix():sha(p)for p in sorted(files)};(S/'frozen_inputs.json').write_text(json.dumps(data,indent=2)+'\n',encoding='utf8');print('Frozen inputs:',len(data))
if __name__=='__main__':main()
