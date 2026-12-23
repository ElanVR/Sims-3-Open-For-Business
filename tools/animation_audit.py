"""Selective audit, no bulk extraction; failures stay explicit in the report."""
import json,collections
from animation_catalog import OUT
from ts2_reader import Package
from ts2_anim import decode

def main():
    items=json.loads((OUT/'business_catalog.json').read_text());by_package=collections.defaultdict(list)
    for item in items:by_package[item['package']].append(item)
    results=[]
    for filename,items in by_package.items():
        package=Package(filename);entries={e[:3]:e for e in package.entries}
        for item in items:
            key=tuple(int(n,16)for n in item['tgi']);raw=package.read(entries[key]);row=dict(name=item['name'],tgi=item['tgi'])
            try:
                anim=decode(raw);components=[v for c in anim['channels']for v in c['components']]
                kinds=collections.Counter(c.packed&3 for c in components)
                row.update(decoded=True,duration_ms=anim['duration_ms'],channels=len(anim['channels']),
                    component_kinds=dict(kinds),ik_chains=sum(len(t['ik'])for t in anim['targets']),events=len(anim['events']),
                    needs_tangent_validation=bool(kinds[1]+kinds[2]),skeleton=anim['skeleton'])
            except (ValueError,IndexError,UnicodeError,KeyError)as error:
                row.update(decoded=False,error=str(error))
            results.append(row)
        print(package.path.name,len(items),flush=True)
    report=dict(catalogued=len(results),decoded=sum(r['decoded']for r in results),
        failed=[r for r in results if not r['decoded']],resources=results,in_game_tested=False)
    (OUT/'business_decode_audit.json').write_text(json.dumps(report,indent=2))
    print(json.dumps({k:v for k,v in report.items()if k not in ('resources','failed')}))

if __name__=='__main__':main()
