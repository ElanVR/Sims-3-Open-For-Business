"""Selective, read-only catalogue of installed TS2/TS3 animation resources.

Does not unpack whole game archives. Source resource IDs and SHA256 are kept
so subsequent conversions can be traced back to the installed games.
"""
import hashlib
import json
import struct
from pathlib import Path
from ts2_reader import Package
from dbpf import read_index, read_resource, read_namemap

OUT = Path(__file__).resolve().parents[1] / 'research/animations'
TS2 = Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
TS3 = Path('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages')

def sg_name(data):
    marker = b'\x0bcSGResource\x00\x00\x00\x00\x02\x00\x00\x00'
    p = data.find(marker)
    if p < 0:
        return None
    p += len(marker)
    count = data[p]
    return data[p+1:p+1+count].decode('ascii')

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    catalogue = []
    selected = {'a2o-shppingBag-carry_anim','o2a-shoppingBag-carry_anim',
                'a2a-soc-sell-basic-accept-seller_anim','a-buyObject-low_anim',
                'a2a-cashRegister-ringUp-ringeeHigh-start_anim'}
    origins = {}
    for product in ['Base', 'EP3']:
        resource_dir = 'Sims3D' if product == 'Base' else '3D'
        for path in sorted((TS2/product/'TSData/Res'/resource_dir).glob('*.package')):
            package = Package(path)
            candidates = [e for e in package.entries if e[0] in (0xFB00791E, 0xE519C933)]
            for entry in candidates:
                raw = package.read(entry)
                name = sg_name(raw)
                if not name:
                    continue
                if entry[0] == 0xE519C933 and name.lower() != 'auskel_cres':
                    continue
                catalogue.append(dict(package=str(path), name=name,
                                      tgi=[f'{x:X}' for x in entry[:3]], size=len(raw),
                                      sha256=hashlib.sha256(raw).hexdigest()))
                if name in selected:
                    (OUT/(name+'.bin')).write_bytes(raw)
                    origins[name] = catalogue[-1]
                if name.lower() == 'auskel_cres':
                    (OUT/f'{product}_auskel.cres').write_bytes(raw)
                    if product == 'Base': (OUT/'auSkel_controls.cres').write_bytes(raw)
            if candidates:
                print(product, path.name, len(candidates), flush=True)
    (OUT/'ts2_catalog.json').write_text(json.dumps(catalogue, indent=2), encoding='utf-8')
    business = [x for x in catalogue if any(s in x['name'].lower() for s in
                  ['shoppingbag', 'shppingbag', 'cashregister', 'soc-sell', 'buyobject', 'openclose', 'sales', 'signopen', 'retail', 'restock', 'shop-'])]
    (OUT/'business_catalog.json').write_text(json.dumps(business, indent=2), encoding='utf-8')
    (OUT/'selected_sources.json').write_text(json.dumps(origins, indent=2), encoding='utf-8')
    print('TS2 business animations', len(business), flush=True)
    for path in [TS3/'FullBuild0.package', TS3/'FullBuild1.package', TS3/'DeltaBuild0.package']:
        entries = read_index(path)
        names = read_namemap(path, entries)
        for entry in entries:
            name = names.get(entry[2], 'auRig' if entry[2]==0xD057FCC534C1BCBB else '')
            if entry[0] == 0x8EAF13DE and name.lower() in ('aurig', 'amrig', 'afrig'):
                raw = read_resource(path, entry)
                (OUT/(name+'.rig')).write_bytes(raw)
                print('TS3 skeleton', name, len(raw), hex(entry[2]), flush=True)
    print('\n'.join(x['name'] for x in business if 'shoppingbag' in x['name'].lower()))

if __name__ == '__main__':
    main()
