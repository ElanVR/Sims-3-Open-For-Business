"""Match native CAS RCOL envelopes; retain the original meshes byte for byte."""
from pathlib import Path
import hashlib,json,struct,sys
ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'tools')]
from research_workbenches_0350 import O,dump
OUT=Path('D:/TS3_Modding_Build/OFB/servo_visibility_0_35_3')
def sha(path):return hashlib.sha256(Path(path).read_bytes()).hexdigest()
def main():
    OUT.mkdir(exist_ok=True)
    manifest=json.loads((O/'servo_cas/manifest.json').read_text(encoding='utf8'))
    native=json.loads((O/'research/servo_native/mesh_metadata.json').read_text(encoding='utf8'))
    donors={tag:Path(next(row['file'] for row in native if row['chunks'][0]['tag']==tag)) for tag in ['GEOM','VPXY']}
    rows=[]
    for row in manifest['resources']:
        kind=row['type']
        if kind not in [0x015a1849,0x736884f1]:continue
        source=O/'servo_cas'/row['file'];assert sha(source)==row['sha256']
        tag='GEOM' if kind==0x015a1849 else 'VPXY'
        native_raw=donors[tag].read_bytes();raw=source.read_bytes();fixed=bytearray(raw)
        assert struct.unpack_from('<5I',native_raw)==(3,0 if tag=='GEOM' else 1,0,0,1)
        assert struct.unpack_from('<5I',raw)==(0,1,0,0,1)
        struct.pack_into('<II',fixed,0,3,0 if tag=='GEOM' else 1)
        if tag=='GEOM':
            assert native_raw[20:36]==bytes(16)
            fixed[20:36]=native_raw[20:36]
        assert fixed[36:]==raw[36:]
        path=OUT/source.name;path.write_bytes(fixed)
        rows.append(dict(row,file=str(path),sha256=sha(path),previous_file=str(source),previous_sha256=sha(source),
                         native_donor=str(donors[tag]),native_donor_sha256=sha(donors[tag]),tag=tag))
    assert len(rows)==16
    dump(OUT/'assets_manifest.json',dict(version='0.35.3',resources=rows,native_game_executed=False,
        scope='RCOL version/public-root only; all chunk payloads and other resources unchanged'))
    print(len(rows),'CAS containers matched native envelope; all chunk payloads unchanged')
if __name__=='__main__':main()
