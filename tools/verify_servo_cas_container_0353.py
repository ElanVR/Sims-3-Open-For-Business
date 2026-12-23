"""Reject the prior envelope using native CAS donors, then decode the payloads."""
import hashlib,json,struct,subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
OUT=Path('D:/TS3_Modding_Build/OFB/servo_visibility_0_35_3')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def valid(raw,tag):
    if struct.unpack_from('<5I',raw)!=(3,0 if tag=='GEOM' else 1,0,0,1):return False
    return tag!='GEOM' or raw[20:36]==bytes(16)
def main():
    m=json.loads((OUT/'assets_manifest.json').read_text());checks=0;rejected=0
    for row in m['resources']:
        new=Path(row['file']);old=Path(row['previous_file']);donor=Path(row['native_donor'])
        assert sha(new)==row['sha256'] and sha(old)==row['previous_sha256'] and sha(donor)==row['native_donor_sha256']
        fixed=new.read_bytes();original=old.read_bytes();native=donor.read_bytes();tag=row['tag']
        assert valid(native,tag) and valid(fixed,tag) and not valid(original,tag)
        assert fixed[36:]==original[36:] and fixed[8:20]==original[8:20]
        if tag=='VPXY':assert fixed[20:36]==original[20:36]
        checks+=5;rejected+=1
    exe=ROOT/'build/object_tools/WorkbenchCasMeshProbe0350.exe'
    r=subprocess.run([str(exe),'--geometry',*[row['file'] for row in m['resources']]],capture_output=True,text=True,check=True)
    decoded=json.loads(r.stdout);assert len(decoded)==16
    old_meshes=json.loads(Path('D:/TS3_Modding_Build/OFB/workbenches_0_35_0/servo_cas/independent_geometry.json').read_text())
    by={Path(row['file']).name:row for row in old_meshes}
    for item in decoded:
        prior=by[Path(item['file']).name];assert item['chunks']==prior['chunks']
        checks+=1
    report=dict(status='PASS',checks=checks,resources=16,previous_envelopes_rejected=rejected,
        mesh_payloads_byte_identical=True,native_game_executed=False,
        native_contract='Native TS3 CAS RCOL version 3; GEOM anonymous private root, VPXY named public root',
        sources={'tools/verify_servo_cas_container_0353.py':sha(__file__)})
    (OUT/'cas_verification.json').write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
    print('CAS envelope PASS:',checks,'checks;',rejected,'previous invalid envelopes rejected; all decoded chunk data unchanged')
if __name__=='__main__':main()
