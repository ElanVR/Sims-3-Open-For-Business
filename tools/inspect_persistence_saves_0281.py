"""Read-only inventory of mod type names in existing saved script resources."""
from pathlib import Path
import collections
import hashlib
import json
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from dbpf import read_index, read_resource

O = Path('D:/TS3_Modding_Build/OFB/persistence_0_28_1/save_evidence')

def main():
    O.mkdir(exist_ok=True)
    rows = []
    for folder in Path('D:/Sims 3 Saves/Los Sims 3/Saves').iterdir():
        if not folder.is_dir():
            continue
        for source in folder.glob('*.nhd'):
            matches, errors = [], []
            for entry in read_index(source):
                # Save type tables and persisted script heap are in large resources.
                if entry[5] < 64:
                    continue
                try:
                    data = read_resource(source, entry)
                except Exception as ex:
                    errors.append(dict(type=hex(entry[0]), error=str(ex)))
                    continue
                needles = ['Elanvr.OpenForBusiness', 'Registry', 'SaveData', 'BusinessData', 'BusinessSession']
                hits = {}
                for name in needles:
                    positions = []
                    for encoding in ['utf8', 'utf-16le']:
                        needle = name.encode(encoding)
                        start = 0
                        while True:
                            at = data.find(needle, start)
                            if at < 0:
                                break
                            positions.append(dict(offset=at, encoding=encoding))
                            start = at + len(needle)
                    if positions:
                        hits[name] = positions
                if 'Elanvr.OpenForBusiness' in hits:
                    matches.append(dict(type=hex(entry[0]), group=hex(entry[1]), instance=hex(entry[2]),
                        size=len(data), sha256=hashlib.sha256(data).hexdigest(), hits=hits))
                    target = O / folder.name / (hex(entry[0]) + '_' + hex(entry[2]) + '.bin')
                    target.parent.mkdir(exist_ok=True)
                    target.write_bytes(data)
            row = dict(file=str(source), sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
                last_write=source.stat().st_mtime, matches=matches, errors=errors)
            rows.append(row)
            print(folder.name, [(m['type'], {k:len(v)for k,v in m['hits'].items()})for m in matches], 'errors',len(errors),flush=True)
    (O / 'report.json').write_text(json.dumps(rows,indent=2),encoding='utf8')

if __name__ == '__main__':
    main()
