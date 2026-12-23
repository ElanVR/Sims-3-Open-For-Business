"""Record completed native-resource audit and package the review material."""
from pathlib import Path
import sys,json,hashlib,shutil
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from build_catalog_repairs_0_21_1 import OUT,OLD,sha
def main():
 report=json.loads((B/'build/catalog_repairs_audit.json').read_text());assert report['status']=='PASS';m=json.loads((OUT/'manifest.json').read_text());assert m['package_sha256']==sha(OUT/'Elanvr_OpenForBusiness_TS3.package');tests=json.loads((B/'build/shop_fixtures_0_21_0_tests.json').read_text());assert len(tests)==57 and all(t['exit_code']==0 for t in tests)
 m.update(asset_audit_pending=False,asset_audit=report,total_local_suites=58,rendering_verified_in_game=False);(OUT/'manifest.json').write_text(json.dumps(m,indent=2),encoding='utf8')
 for file in ['catalog_repairs_audit.json','catalog_swatch_encoding.json','fixture_runtime_tests.json','shop_fixtures_0_21_0_stamp.json']:shutil.copyfile(B/'build'/file,OUT/file)
 shutil.copyfile(B/'docs/CATALOGO_0_21_1.md',OUT/'LEEME.md');shutil.copyfile(OLD.parent/'LEEME.md',OUT/'EXPOSITORES_0_21_0.md');shutil.copyfile(B/'build/catalog_repair_preview.png',OUT/'VISTA_EXTERNA_COLORES.png')
 for name in ['Recoger_diagnostico.cmd','Recoger_diagnostico.ps1']:
  source=(OLD.parent/name).read_text(encoding='utf-8-sig').replace('shop_fixtures_0_21_0','catalog_0_21_1').replace('0.21.0','0.21.1');(OUT/name).write_text(source,encoding='utf-8-sig'if name.endswith('.ps1')else'utf8')
 print('0.21.1 ready:',m['package_sha256'],'; 57 regression suites + native-resource audit passed; game not executed')
if __name__=='__main__':main()
