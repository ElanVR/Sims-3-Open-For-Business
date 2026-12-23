"""Preserve transient OFB logs while TS3 runs; never control the game."""
import argparse
import hashlib
import time
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', required=True, type=Path)
    parser.add_argument('--seconds', type=int, default=1800)
    args = parser.parse_args()
    source = Path('D:/Sims 3 Saves/Los Sims 3')
    output = args.output.resolve()
    root = Path('D:/TS3_Modding_Diagnostics').resolve()
    if root not in output.parents:
        raise ValueError('Archive must stay inside the diagnostics directory')
    output.mkdir(parents=True, exist_ok=True)
    baseline = {p.name: p.stat().st_mtime_ns for p in source.glob('ScriptError_*.xml')}
    seen = {}
    deadline = time.monotonic() + max(60, min(args.seconds, 3600))
    print('Live OFB log archive active', flush=True)
    while time.monotonic() < deadline:
        for path in source.glob('ScriptError_*.xml'):
            try:
                if baseline.get(path.name) == path.stat().st_mtime_ns:
                    continue
                if path.stat().st_size > 4 * 1024 * 1024:
                    continue
                raw = path.read_bytes()
                if b'OpenForBusiness' not in raw and b'OFB_Automation' not in raw:
                    continue
                digest = hashlib.sha256(raw).hexdigest()
                if seen.get(path.name) == digest:
                    continue
                (output / path.name).write_bytes(raw)
                seen[path.name] = digest
                if b'<OFB_Automation' in raw or b'<OpenForBusinessRuntimeTest' in raw:
                    print(path.name + ': ' + raw.decode('utf-8', errors='replace')[:1000], flush=True)
            except (FileNotFoundError, PermissionError, OSError):
                pass  # Native writer may still be writing or deleting the file.
        time.sleep(0.5)
    print('Archive finished; preserved=' + str(len(seen)), flush=True)


if __name__ == '__main__':
    main()
