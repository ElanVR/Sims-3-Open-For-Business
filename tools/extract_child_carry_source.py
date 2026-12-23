"""Selective TS2 child posture and child skeleton extraction."""
import json
from animation_catalog import OUT,TS2,sg_name
from ts2_reader import Package
items=json.loads((OUT/'business_catalog.json').read_text())
for item in items:
    if item['name']not in ['c2o-shoppingBag-carry_anim','o2c-shoppingBag-carry_anim']:continue
    package=Package(item['package']);key=tuple(int(n,16)for n in item['tgi']);entry=next(e for e in package.entries if e[:3]==key)
    (OUT/(item['name']+'.bin')).write_bytes(package.read(entry));print(item['name'])
for path in (TS2/'Base/TSData/Res/Sims3D').glob('Sims06.package'):
    package=Package(path)
    for e in package.entries:
        if e[0]!=0xE519C933:continue
        raw=package.read(e);name=sg_name(raw)
        if name and name.lower()=='cuskel_cres':(OUT/'cuSkel_controls.cres').write_bytes(raw);print(name)
