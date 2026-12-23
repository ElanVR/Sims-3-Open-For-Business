from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_ticket_0_21_2 import OUT,OLD,sha
def main():
 m=json.loads((OUT/'manifest.json').read_text());assert not m['asset_audit_pending']and m['asset_audit']['status']=='PASS'and m['package_sha256']==sha(OUT/'Elanvr_OpenForBusiness_TS3.package')
 shutil.copyfile(B/'docs/ELECTRON_TICKET_0_21_2.md',OUT/'LEEME.md')
 shutil.copyfile(OLD.parent/'LEEME.md',OUT/'CATALOGO_0_21_1.md')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  s=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('0.21.1','0.21.2').replace('catalog_0_21_1','ticket_0_21_2')
  (OUT/name).write_text(s,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 shutil.copyfile(B/'tools/install_ticket_0_21_2.ps1',OUT/'Instalar_candidata.ps1')
 print('Candidate ready:',m['package_sha256'],'; suites:',m['total_local_suites'],'; game not executed')
if __name__=='__main__':main()
