"""Read the supplied small diagnostic ZIP without extracting or editing it."""
from pathlib import Path
import hashlib, json, re, zipfile, sys

B = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(B / 'tools'), str(B)]
from build_business_animations import rcol_chunks
from s3py.helpers import FNV32
import struct

ZIP = Path('D:/TS3_Modding_Diagnostics/clothing_0_15_2/20261014_062617_847.zip')

def main():
    with zipfile.ZipFile(ZIP) as archive:
        members = archive.namelist()
        text = next(archive.read(n).decode('utf-8-sig') for n in members
                    if n.endswith('.xml') and b'CLOTHING_FAILURES' in archive.read(n))
        failures = text.split('CLOTHING_FAILURES', 1)[1].split('CLOTHING_RECENT', 1)[0]
        stages = [s.strip() for s in failures.splitlines() if 'CLOTHING_STAGE' in s]
        report = dict(zip=str(ZIP), zip_sha256=hashlib.sha256(ZIP.read_bytes()).hexdigest(),
                      version='0.15.2', files=len(members),
                      crash_files=[n for n in members if n.endswith(('.mdmp', '.dmp')) or '/xcpt' in n],
                      user_report='Booth romance cancelled; no crash in this test',
                      retained_failures=stages,
                      recent_completed_phases=len(re.findall(r'nativeComplete=True', text)),
                      interpretation={
                          'try_on': 'Two failures immediately after collect garments, at carry garments',
                          'wardrobe': 'Two failures at choose existing outfit; no picker return details retained',
                          'romance': 'Two attempts return false; terminal linked finish overwrote the failed phase',
                          'unknown': 'The exact wardrobe and romance cancellation causes are not recoverable from this ZIP'},
                      fixed_carry_contract={
                          'runtime_role': 'trashbag', 'old_serialized_role': 'trashpile',
                          'native_code': 'research/customer_audit/NativeCarrySystem.cs: EnterWhileHolding calls Enter, which calls SetActor(objectName,target)',
                          'regression_test': 'Actual native carry methods and packed actor hashes; old role reproduces failure'},
                      runtime_fix_verified=False)
    raw = (B / 'local_ts3_clothing_animations/ClothingParcelCarry.jazz').read_bytes()
    roles = [struct.unpack_from('<I', raw, p + 8)[0] for p, n in rcol_chunks(raw) if raw[p:p+4] == b'S_AD']
    assert FNV32.hash('trashbag') in roles and FNV32.hash('trashpile') not in roles
    report['fixed_carry_contract']['new_serialized_role_hash'] = FNV32.hash('trashbag')
    report['fixed_carry_contract']['new_graph_sha256'] = hashlib.sha256(raw).hexdigest()
    out = B / 'research/clothing/diagnostic_20261014_062617_847.json'
    out.write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding='utf8')
    print(json.dumps(report, indent=2, ensure_ascii=False))

if __name__ == '__main__':
    main()
