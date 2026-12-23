from pathlib import Path
import sys,json,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from package_surfaces_0_21_3 import OUT,OLD,O,sha
def main():
 m=json.loads((OUT/'manifest.json').read_text());assert not m['asset_audit_pending']and m['asset_audit']['status']=='PASS'
 assert sha((OUT/'Elanvr_OpenForBusiness_TS3.package').read_bytes())==m['package_sha256']
 shutil.copyfile(B/'docs/MATERIALES_0_21_3.md',OUT/'LEEME.md')
 shutil.copyfile(O/'manifest.json',OUT/'surface_models_and_alpha.json');shutil.copyfile(O/'specular/manifest.json',OUT/'specular_assets.json');shutil.copyfile(O/'specular/audit.json',OUT/'specular_audit.json')
 shutil.copyfile(B/'research/material_audit_0213/package_readback/result.json',OUT/'native_models_audit.json')
 shutil.copyfile(B/'research/material_audit_0213/specular_source_samples.json',OUT/'source_specular_samples.json')
 shutil.copyfile(B/'research/surface_audit_0213/alpha_equality.json',OUT/'source_alpha_masks.json')
 shutil.copyfile(B/'research/surface_preview_0213/contact_sheet.png',OUT/'Vista_externa_materiales.png')
 shutil.copyfile(B/'tools/install_surfaces_0_21_3.ps1',OUT/'Instalar_candidata.ps1')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  s=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('0.21.2','0.21.3').replace('ticket_0_21_2','surfaces_0_21_3')
  (OUT/name).write_text(s,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print('Ready:',m['package_sha256'],'; game rendering not tested')
if __name__=='__main__':main()
