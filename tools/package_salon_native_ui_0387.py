"""0.38.7 on the EXACT 0.38.6 package: the salon "Cambiar apariencia" window rebuilt with native TS3 art
replaces the TS2-converted one.

User requests (8/12/2026): "genera una nueva interfaz nativa, bonita, bien integrada para Cambiar
apariencia" (like the pet purchase window), then "Yes, replace it" after the bench photos.
- SalonAppearanceDialog.cs: always opens SalonAppearance.NativeSelect (the old layout path removed);
  native IDs 0x09 customer name, 0x32/0x33 previous zone + zone name, 0x72/0x73 camera rotation.
- ClothingSimPreview.cs: AdjustView (the puck's rotate petals also turn humans).
- OFBLayoutLocalization.cs: the retired layout's initial-label entry removed (dead).
- Bootstrap.cs: version 0.38.7.

Resources: replaces the DLL; ADDS the native layout (tools/build_salon_native_ui_0387.py, every image
is installed TS3 art or the pet window's camera ring already in the package); REMOVES the old
SalonAppearance layout and the pictures only it referenced. No STBL change (no new strings).
Every other resource of 0.38.6 stays byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource,fnv
S=Path('D:/TS3_Modding_Build/OFB/salon_native_ui_0_38_7');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.7')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.6/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='b672dc27bbb3e936a5c9baad4b508982087dd87323fae2ffb6158f6f90a85652'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','ui/salon/scripts/SalonAppearanceDialog.cs','ui/shared/scripts/OFBLayoutLocalization.cs','ui/shared/sim_preview/scripts/ClothingSimPreview.cs'}
NEW='Elanvr.OpenForBusiness.SalonAppearance.NativeSelect';OLD_NAME='Elanvr.OpenForBusiness.SalonAppearance'
LAYOUT=0x025c95b6;PNG=0x2f7d0004;OLD_LAYOUT=(LAYOUT,0,fnv(OLD_NAME))
KEY=re.compile(r'key="([0-9a-fA-F]{8}):([0-9a-fA-F]{8}):([0-9a-fA-F]{16})"')
EVIDENCE=('OFB Test Bench salon_native scenario (lab DLL + native layout over 0.38.6), real OS mouse clicks (tools/bench_mouse.py), '
 'run 20261208_084816: 25/25 control checks PASS (hair tile, pages, dyes, rotate left/right, body/face, all 7 tabs, makeup zones next/prev, '
 'makeup/glasses/eyebrow tiles, remove, body-hair zone) and accept returned the selection; RESULT PASS; video frames reviewed.')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def hraw(b):return hashlib.sha256(b).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def refs(xml):return {(int(t,16),int(g,16),int(i,16))for t,g,i in KEY.findall(xml)}
def main():
 basehash=sha(BASE);assert basehash==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and not added and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.38.7.0';dll,dllhash,stamp=writer.check_build()
 import verify_ticket_0_21_2 as regression
 assert stamp['inputs']==regression.inputs(),'Regression inputs changed after tests'
 import verify_text_catalog_03626 as catalog_check
 assert catalog_check.main()==0,'Localizable literal missing from the catalog'
 import verify_workbench_uv_selectors_03631 as uv_check
 import verify_workbench_cutouts_03632 as cut_check
 import verify_massage_lemonade_0370 as ml_check
 assert ml_check.main([])==0,'Massage/lemonade contract failed'
 import verify_massage_fixes_0372 as fix_check
 assert fix_check.main([])==0,'0.37.2 massage/lemonade fix contract failed'
 base=open(BASE,'rb')
 def raw_of(key):e=original[key];base.seek(e[3]);return base.read(e[4])
 kept=dict(original);extra={}
 # 1. The native layout (new key; it references no picture of its own except the shipped pet ring).
 ui=read(S/'manifest.json');assert ui['version']=='0.38.7'and ui['layout']==NEW and len(ui['resources'])==1
 for r in ui['resources']:
  key=(r['type'],r['group'],r['instance']);raw=(S/r['file']).read_bytes();assert hraw(raw)==r['sha256'],r['file']
  assert r['replaces_sha256']is None and key not in original and key==(LAYOUT,0,fnv(NEW)),('native resource collides',key);extra[key]=raw
 # 2. Retire the old window: its layout and the pictures only it referenced.
 layouts={k:raw_of(k).decode('utf8','replace')for k in original if k[0]==LAYOUT}
 assert OLD_LAYOUT in layouts;own=set(original)
 old_refs=refs(layouts[OLD_LAYOUT])&own;other=set().union(*[refs(x)&own for k,x in layouts.items()if k!=OLD_LAYOUT])
 new_xml=extra[(LAYOUT,0,fnv(NEW))].decode('utf8');used=refs(new_xml)
 retired=sorted(old_refs-other-used);assert all(k[0]==PNG for k in retired),retired
 retired_rows=[dict(type=k[0],group=k[1],instance=k[2],sha256=hraw(raw_of(k)))for k in [OLD_LAYOUT]+retired]
 for k in [OLD_LAYOUT]+retired:del kept[k]
 # No production code names a retired picture (key literal or hashed name) or opens the old layout.
 code=''.join(p.read_text(encoding='utf8',errors='replace')for p in (B/'src').glob('*.cs'))
 literals={int(h,16)for h in re.findall(r'0x([0-9a-fA-F]{16})',code)};names={fnv(s)for s in re.findall(r'"([^"\r\n]{1,200})"',code)}
 assert not({k[2]for k in retired}&(literals|names)),'code still references a retired picture'
 assert '"%s"'%OLD_NAME not in code,'code still opens the retired layout'
 # Every picture of ours the new layout uses ships; the others are installed game art.
 after=set(kept)|set(extra);ours={k for k in used if k[0]==PNG and k in own};assert ours<=after
 game={k for k in used if k[0]==PNG}-own
 import native_image_index as nii
 idx=nii.index();missing=['%016x'%k[2]for k in game if '%016x'%k[2]not in idx];assert not missing,('layout image not in the game',missing)
 base.close()
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 removed=1+len(retired)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original)-removed+1,(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.7',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.7.0',resources=count,
  replaced_resources=1,replaced=dict(dll=1),added_resources=1,added=dict(layout=1),removed_resources=removed,removed=dict(layout=1,png=len(retired)),
  unchanged_previous_resources=len(original)-1-removed,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  native_layout=dict(name=NEW,sha256=ui['resources'][0]['sha256'],size=ui['size'],builder='tools/build_salon_native_ui_0387.py',game_images=len(game),own_images=len(ours)),
  retired_window=dict(layout=OLD_NAME,resources=retired_rows),strings=dict(added=[],tables_changed=0),
  targeted_tests=dict(bench='OFB Test Bench salon_native (real mouse, tools/bench_mouse.py)',text_catalog='tools/verify_text_catalog_03626.py',massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',workbench_scans='verify_workbench_cutouts_03632 / verify_workbench_uv_selectors_03631'),
  known_issues=['Part thumbnails and the 3D view repaint about a second after a change while TS3 renders them.',
   'Legacy 0.28.x salon verifiers (verify_salon_modal_0286 / acceptance_0287 / runtime_0284, tests/SalonModalUiTests.cs) still target the retired TS2 layout; they are not part of the 59-suite gate.'],
  native_game_executed='test bench (lab DLL); user validation pending')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/PELUQUERIA_INTERFAZ_NATIVA_0_38_7.md','LEEME.md'),(B/'docs/peluqueria_interfaz_nativa_0_38_7.jpg','peluqueria_interfaz_nativa.jpg'),(B/'docs/VISTA_PREVIA_3D_0_38_6.md','VISTA_PREVIA_3D.md'),(B/'docs/MASCOTAS_INTERFAZ_NATIVA_0_38_5.md','MASCOTAS_INTERFAZ_NATIVA.md'),(B/'docs/mascotas_interfaz_nativa_0_38_5.jpg','mascotas_interfaz_nativa.jpg'),(B/'docs/MASAJES_NEGOCIO_0_38_3.md','MASAJES_NEGOCIO.md'),(B/'docs/GERENTES_0_38_2.md','GERENTES.md'),(B/'docs/HORARIO_NEGOCIO_0_38_1.md','HORARIO_NEGOCIO.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced, native salon window added (1), old window removed (%d); all other resources byte-identical'%removed);print(report['package_sha256'])
if __name__=='__main__':main()
