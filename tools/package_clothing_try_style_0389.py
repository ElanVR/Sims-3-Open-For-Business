"""0.38.9 on the EXACT 0.38.8 package: "Probarse ropa" and "Cambiar estilo de vestir" rebuilt with native
TS3 art (like Buy in 0.38.8), plus garment thumbnails that show the colour actually applied to the Sim.

User requests (8/12/2026): "ahora quiero que hagas lo mismo con la interfaz de 'Probarse Ropa' y 'Cambiar
estilo de vestir'"; "verificar por que al seleccionar una prenda ... la ropa que se aplica al sim si es la
prenda seleccionada pero no con la coloracion que se ve en el thumbnail del boton"; TS2 differences approved
("Si, apruebo").
- ClothingCollectionDialog.cs: Try opens ClothingTry.NativeSelect (base 0xD0FD7000, 4x2 tiles, no 3D view as
  in TS2), Style opens ClothingStyle.NativeSelect (base 0xD0FD8000, 4x3 tiles, 3D view + camera puck).
  Thumbnails: CAS ThumbnailKey takes the preset ID (CASUtils.PartDataGetPresetId), not the preset index
  (all 780 multi-preset base-game parts have IDs != indices); owned garments find their preset comparing
  designs normalised like CASCompositorController; a design with no preset is thumbnailed through a
  temporary design preset of the part (PartDataAddDesignPreset -> ID), removed when the window closes.
- OFBLayoutLocalization.cs: the retired ClothingTry / ClothingStyle initial-label entries removed (dead).
- Bootstrap.cs: version 0.38.9.

Resources: replaces the DLL; ADDS the two native layouts (tools/build_clothing_try_style_native_ui_0389.py);
REMOVES the old ClothingTry / ClothingStyle layouts and the pictures only they referenced. No STBL change.
Every other resource of 0.38.8 stays byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource,fnv
S=Path('D:/TS3_Modding_Build/OFB/clothing_try_style_0_38_9');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.9')
UI=Path('D:/TS3_Modding_Build/OFB/clothing_try_style_native_ui_0_38_9')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.8/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='d9a7af09f1b7b5e9c347029f45b62635a92ffec5659de0d9b23872d1a6ad9746'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','ui/clothing/scripts/ClothingCollectionDialog.cs','ui/shared/scripts/OFBLayoutLocalization.cs'}
NEW=['Elanvr.OpenForBusiness.ClothingTry.NativeSelect','Elanvr.OpenForBusiness.ClothingStyle.NativeSelect']
OLD_NAMES=['Elanvr.OpenForBusiness.ClothingTry','Elanvr.OpenForBusiness.ClothingStyle']
OTHER_NATIVE=['Elanvr.OpenForBusiness.ClothingBuy.NativeSelect','Elanvr.OpenForBusiness.PetShop.NativeSelect','Elanvr.OpenForBusiness.SalonAppearance.NativeSelect']
LAYOUT=0x025c95b6;PNG=0x2f7d0004;OLD_LAYOUTS=[(LAYOUT,0,fnv(n))for n in OLD_NAMES]
KEY=re.compile(r'key="([0-9a-fA-F]{8}):([0-9a-fA-F]{8}):([0-9a-fA-F]{16})"')
EVIDENCE=('OFB Test Bench (lab DLL + layouts over 0.38.8), real OS mouse clicks (tools/bench_mouse.py): '
 'clothing_try_native run 20261208_122710 12/12 and run 20261208_141034 PASS (15 clicks: tiles, pages, 4 categories, accept); '
 'clothing_style_native run 20261208_125848 PASS and run 20261208_135415 PASS (16 clicks: tiles, rotate, face/body, 4 categories, accept), '
 'thumbnail colour = colour worn by the 3D preview checked frame by frame (brown plaid top, dark jeans). '
 'Temporary design preset path (CAS-recoloured designs): run 20261208_133610 showed PartDataAddDesignPreset answers the index; '
 'fixed to the ID, not re-exercised in game (no unmatched design in the bench Sim).')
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
 writer.BASE=BASE;writer.VERSION='0.38.9.0';dll,dllhash,stamp=writer.check_build()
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
 kept=dict(original);extra={};ui_rows=[]
 # 1. The two native layouts (new keys).
 ui=read(UI/'manifest.json');assert ui['version']=='0.38.9'and ui['layouts']==NEW and len(ui['resources'])==2
 for r,name in zip(ui['resources'],NEW):
  key=(r['type'],r['group'],r['instance']);raw=(UI/r['file']).read_bytes();assert hraw(raw)==r['sha256'],r['file']
  assert r['replaces_sha256']is None and key not in original and key==(LAYOUT,0,fnv(name)),('native resource collides',key)
  extra[key]=raw;ui_rows.append(dict(name=name,sha256=r['sha256'],size=r['size'],controls=r['controls'],tiles=r['tiles']))
 # 2. Retire the old Try / Style windows: their layouts and the pictures only they referenced.
 layouts={k:(extra[k] if k in extra else raw_of(k)).decode('utf8','replace')for k in set(original)|set(extra) if k[0]==LAYOUT}
 own=set(original);assert all(k in layouts for k in OLD_LAYOUTS)
 old_refs=set().union(*[refs(layouts[k])&own for k in OLD_LAYOUTS])
 other=set().union(*[refs(x)&own for k,x in layouts.items()if k not in OLD_LAYOUTS])
 retired=sorted(old_refs-other);assert all(k[0]==PNG for k in retired),retired
 retired_rows=[dict(type=k[0],group=k[1],instance=k[2],sha256=hraw(raw_of(k)))for k in OLD_LAYOUTS+retired]
 for k in OLD_LAYOUTS+retired:del kept[k]
 code=''.join(p.read_text(encoding='utf8',errors='replace')for p in (B/'src').glob('*.cs'))
 literals={int(h,16)for h in re.findall(r'0x([0-9a-fA-F]{16})',code)};names={fnv(s)for s in re.findall(r'"([^"\r\n]{1,200})"',code)}
 assert not({k[2]for k in retired}&(literals|names)),'code still references a retired picture'
 for n in OLD_NAMES:assert '"%s"'%n not in code,'code still opens the retired layout '+n
 # Every picture the native layouts use ships with us or is installed game art.
 after=set(kept)|set(extra);used=set().union(*[refs(layouts[(LAYOUT,0,fnv(n))])for n in NEW+OTHER_NATIVE])
 ours={k for k in used if k[0]==PNG and k in own};assert ours<=after,sorted(ours-after)
 game={k for k in used if k[0]==PNG}-own
 import native_image_index as nii
 idx=nii.index();missing=['%016x'%k[2]for k in game if '%016x'%k[2]not in idx];assert not missing,('layout image not in the game',missing)
 base.close()
 script,=[k for k in kept if k[0]==writer.SCRIPT];replacement=script_resource(dll)
 R.mkdir(exist_ok=True,parents=True);out=R/'Elanvr_OpenForBusiness_TS3.package';pending=out.with_suffix('.package.pending');assert not out.exists()and not pending.exists()
 writer.pack(kept,extra,script,replacement,pending)
 removed=len(OLD_LAYOUTS)+len(retired)
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original)-removed+2,(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.9',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.9.0',resources=count,
  replaced_resources=1,replaced=dict(dll=1),added_resources=2,added=dict(layout=2),removed_resources=removed,removed=dict(layout=len(OLD_LAYOUTS),png=len(retired)),
  unchanged_previous_resources=len(original)-1-removed,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  native_layouts=dict(builder='tools/build_clothing_try_style_native_ui_0389.py',layouts=ui_rows),
  thumbnails=dict(rule='CAS ThumbnailKey uses the preset ID (PartDataGetPresetId), as CASClothingRow; owned designs matched after SimBuilder preset-entry normalisation; unmatched designs use a temporary PartDataAddDesignPreset removed on close',
   evidence='780/780 multi-preset base-game CASP parts have preset IDs different from their indices'),
  layout_images=dict(game=len(game),own=len(ours)),retired_windows=dict(layouts=OLD_NAMES,resources=retired_rows),strings=dict(added=[],tables_changed=0),
  ts2_differences_approved=['Try keeps no 3D view (as TS2)','separate shoes category button','square tiles 4x2 (Try) / 4x3 (Style)','"n / m" pager with arrows instead of the slider','camera puck in Style (CAS ring approved for pets)','categories at the top left of the panel'],
  targeted_tests=dict(bench='OFB Test Bench clothing_try_native / clothing_style_native (real mouse, tools/bench_mouse.py)',
   clothing_ui='tests/run_clothing_ui_flow_tests.py / run_clothing_ui_selection_tests.py (native Try/Style layout doubles, thumbnail preset IDs, temporary design preset cleanup)',
   text_catalog='tools/verify_text_catalog_03626.py',massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',workbench_scans='verify_workbench_cutouts_03632 / verify_workbench_uv_selectors_03631'),
  known_issues=['Garment thumbnails and the 3D view appear progressively while TS3 renders them.',
   'The temporary design preset for CAS-recoloured garments (no matching preset) has not been exercised in game yet.',
   'The salon and employee uniform windows still build garment thumbnails with the preset index.'],
  native_game_executed='test bench (lab DLL); user validation pending')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/ROPA_PROBAR_ESTILO_NATIVA_0_38_9.md','LEEME.md'),(B/'docs/ropa_probar_estilo_nativa_0_38_9.jpg','ropa_probar_estilo_nativa_0_38_9.jpg'),(B/'docs/ropa_miniaturas_color_0_38_9.jpg','ropa_miniaturas_color_0_38_9.jpg'),
  (B/'docs/ROPA_INTERFAZ_NATIVA_0_38_8.md','ROPA_INTERFAZ_NATIVA.md'),(B/'docs/ropa_interfaz_nativa_0_38_8.jpg','ropa_interfaz_nativa.jpg'),
  (B/'docs/PELUQUERIA_INTERFAZ_NATIVA_0_38_7.md','PELUQUERIA_INTERFAZ_NATIVA.md'),(B/'docs/peluqueria_interfaz_nativa_0_38_7.jpg','peluqueria_interfaz_nativa.jpg'),
  (B/'docs/VISTA_PREVIA_3D_0_38_6.md','VISTA_PREVIA_3D.md'),(B/'docs/MASCOTAS_INTERFAZ_NATIVA_0_38_5.md','MASCOTAS_INTERFAZ_NATIVA.md'),(B/'docs/mascotas_interfaz_nativa_0_38_5.jpg','mascotas_interfaz_nativa.jpg'),
  (B/'docs/MASAJES_NEGOCIO_0_38_3.md','MASAJES_NEGOCIO.md'),(B/'docs/GERENTES_0_38_2.md','GERENTES.md'),(B/'docs/HORARIO_NEGOCIO_0_38_1.md','HORARIO_NEGOCIO.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced, native Try/Style windows added (2), old windows removed (%d); all other resources byte-identical'%removed);print(report['package_sha256'])
if __name__=='__main__':main()
