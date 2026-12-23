from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from package_collection_0_21_4 import OUT,OLD,sha
def main():
 m=json.loads((OUT/'manifest.json').read_text());assert m['asset_audit']['status']=='PASS'and sha(OUT/'Elanvr_OpenForBusiness_TS3.package')==m['package_sha256']
 shutil.copyfile(B/'docs/COLECCION_0_21_4.md',OUT/'LEEME.md');shutil.copyfile(B/'tools/install_collection_0_21_4.ps1',OUT/'Instalar_candidata.ps1')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  s=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('0.21.3','0.21.4').replace('surfaces_0_21_3','collection_0_21_4')
  (OUT/name).write_text(s,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print('Verified candidate ready:',m['package_sha256'])
if __name__=='__main__':main()
