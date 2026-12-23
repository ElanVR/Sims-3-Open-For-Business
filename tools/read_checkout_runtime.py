"""Read real TS3 checkout observations; never simulate or execute gameplay."""
import argparse
import json
import re
import xml.etree.ElementTree as ET
from pathlib import Path


def reports(directory, limit):
    paths = sorted(directory.glob('ScriptError_*.xml'), key=lambda p: p.stat().st_mtime, reverse=True)
    found = []
    for path in paths:
        # Some game logs contain bytes after the XML document. Only parse the
        # exact diagnostic root and bound each read; ignore unrelated logs.
        with path.open('rb') as stream:
            text = stream.read(4 * 1024 * 1024).decode('utf-8-sig', errors='replace')
        match = re.search(r'<OpenForBusinessRuntimeTest(?:\s[^>]*)?>', text)
        end = text.find('</OpenForBusinessRuntimeTest>', match.end()) if match else -1
        if end < 0:
            continue
        try:
            root = ET.fromstring(text[match.start():end + len('</OpenForBusinessRuntimeTest>')])
        except ET.ParseError:
            continue
        body = ''.join(root.itertext()).strip()
        status = re.search(r'OFB runtime: (PASS|FAIL|INCONCLUSIVE)\b', body)
        found.append(dict(path=str(path), version=root.get('version'),
                          result=status.group(1) if status else 'UNCLASSIFIED',
                          in_game=True, report=body))
        if len(found) >= limit:
            break
    return found


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--directory', type=Path, default=Path('D:/Sims 3 Saves/Los Sims 3'))
    parser.add_argument('--limit', type=int, default=3)
    parser.add_argument('--json', action='store_true')
    args = parser.parse_args()
    data = reports(args.directory, max(1, min(20, args.limit)))
    if args.json:
        print(json.dumps(dict(runtime_reports=data, observed_runs=len(data)), indent=2, ensure_ascii=False))
    elif not data:
        print('No real-game checkout reports found. No runtime test can be marked passed.')
    else:
        for report in data:
            print(report['path'])
            print('Loaded version:', report['version'], 'Result:', report['result'])
            print(report['report'])


if __name__ == '__main__':
    main()
