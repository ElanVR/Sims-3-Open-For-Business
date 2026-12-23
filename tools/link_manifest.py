"""Save / restore the NTFS links that Git does not keep (23/12/2026).

    python tools/link_manifest.py save      # writes .project/links.json (run before each upload)
    python tools/link_manifest.py restore   # after cloning: recreates the junctions and the hardlinks
    python tools/link_manifest.py check     # reports what differs from .project/links.json

- Junctions: compatibility aliases inside the project (`src`-style `local_ts3_*` names, `local_refs`, ...) and views
  of build folders on D:. A junction whose target is missing on this computer is reported and skipped.
- Hardlinks: `src/*.cs`, `src/Bootstrap.cs` and the other compatibility copies share their bytes with the canonical
  sources in `modules/` and `ui/`. A clone has two separate copies; `restore` links them again so an edit to one is an
  edit to both, as the project's tools expect.
"""
import json
import os
import stat
import subprocess
import sys
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MANIFEST = ROOT / '.project' / 'links.json'
SKIP = {'.git'}


def scan():
    junctions, groups = [], defaultdict(list)
    for dp, dn, fn in os.walk(ROOT):
        for d in list(dn):
            p = Path(dp) / d
            if d in SKIP:
                dn.remove(d)
                continue
            try:
                attrs = os.lstat(p).st_file_attributes
            except OSError:
                continue
            if attrs & stat.FILE_ATTRIBUTE_REPARSE_POINT:
                target = Path(os.path.realpath(p))
                try:
                    rel = target.relative_to(ROOT).as_posix()
                    junctions.append(dict(path=p.relative_to(ROOT).as_posix(), target=rel, inside=True))
                except ValueError:
                    junctions.append(dict(path=p.relative_to(ROOT).as_posix(), target=str(target).replace('\\', '/'), inside=False))
                dn.remove(d)
        for f in fn:
            p = Path(dp) / f
            try:
                st = os.stat(p)
            except OSError:
                continue
            if st.st_nlink > 1:
                groups[(st.st_dev, st.st_ino)].append(p.relative_to(ROOT).as_posix())
    hard = sorted(sorted(g) for g in groups.values() if len(g) > 1)
    return sorted(junctions, key=lambda j: j['path']), hard


def save():
    junctions, hard = scan()
    MANIFEST.write_text(json.dumps(dict(junctions=junctions, hardlinks=hard), indent=1) + '\n', encoding='utf8', newline='\n')
    print('saved', len(junctions), 'junctions and', len(hard), 'hardlink groups to', MANIFEST.relative_to(ROOT))


def restore():
    m = json.loads(MANIFEST.read_text(encoding='utf8'))
    made = missing = linked = 0
    for j in m['junctions']:
        p = ROOT / j['path']
        target = ROOT / j['target'] if j['inside'] else Path(j['target'])
        if p.exists():
            continue
        if not target.exists():
            missing += 1
            continue
        p.parent.mkdir(parents=True, exist_ok=True)
        subprocess.run(['cmd', '/c', 'mklink', '/J', str(p), str(target)], check=True, capture_output=True)
        made += 1
    for group in m['hardlinks']:
        first = ROOT / group[0]
        if not first.exists():
            continue
        for other in group[1:]:
            q = ROOT / other
            if q.exists() and os.path.samefile(first, q):
                continue
            if q.exists():
                assert q.read_bytes() == first.read_bytes(), 'different content, not linking: ' + other
                q.unlink()
            q.parent.mkdir(parents=True, exist_ok=True)
            os.link(first, q)
            linked += 1
    print('junctions made:', made, '; targets missing on this computer:', missing, '; hardlinks restored:', linked)


def check():
    m = json.loads(MANIFEST.read_text(encoding='utf8'))
    junctions, hard = scan()
    print('junctions', len(junctions), 'saved', len(m['junctions']), '; hardlink groups', len(hard), 'saved', len(m['hardlinks']))
    return 0 if junctions == m['junctions'] and hard == m['hardlinks'] else 1


if __name__ == '__main__':
    cmd = sys.argv[1] if len(sys.argv) > 1 else 'check'
    sys.exit({'save': save, 'restore': restore, 'check': check}[cmd]() or 0)
