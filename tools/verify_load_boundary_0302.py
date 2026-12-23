"""Check real compiled IL, with the rejected 0.30.0 assembly as negative control."""
from pathlib import Path
import json,hashlib,struct,subprocess,re
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/load_crash_0_30_2')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def checks(il):
 end=il.index('// end of method BusinessData::.ctor');start=il.rfind('\n\t.method ',0,end)
 return dict(no_named_culture_creation='System.Globalization.CultureInfo::GetCultureInfo' not in il and not re.search(r'newobj[^\n]+CultureInfo::\.ctor\(string',il),persistent_business_constructor_has_no_localization='OFBLocalization' not in il[start:end])
def read_il(dll,out):
 result=subprocess.run([str(B/'tools/ilspy/ilspycmd.exe'),'-il',str(dll)],capture_output=True,check=True)
 out.write_bytes(result.stdout);return result.stdout.decode('utf-8-sig')
def main():
 raw=Path('D:/TS3_Modding_Build/OFB/localization_0_30_0/after/Script_0.30.0.bin').read_bytes();blocks=struct.unpack_from('<H',raw,69)[0];old=O/'baseline_0.30.0.dll';old.write_bytes(raw[71+blocks*8:]);assert old.read_bytes()[:2]==b'MZ'
 current=B/'build/Elanvr_OpenForBusiness.dll';good=checks(read_il(current,O/'compiled.il'));bad=checks(read_il(old,O/'baseline_0.30.0.il'));assert all(good.values()) and not any(bad.values())
 report=dict(version='0.30.2',status='PASS',compiled_checks=good,negative_control_0_30_0=bad,assembly_sha256=sha(current),inputs={str(Path(__file__)):sha(__file__)},native_game_executed=False,limits='Confirms removal of call paths; does not prove native save loading succeeds.')
 (O/'load_boundary_verification.json').write_text(json.dumps(report,indent=2));print('Compiled load boundary PASS; 0.30.0 rejected at both boundaries.')
if __name__=='__main__':main()
