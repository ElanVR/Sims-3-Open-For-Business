"""0.38.11 on the EXACT 0.38.10 package: "Planificar uniforme de trabajo" rebuilt with native TS3 art.

User request (8/12/2026): "Bien, ahora haz lo mismo con la interfaz de Planificar Uniforme de Trabajo por favor"
(after the native pet, salon and clothing windows). Underwear tab icon: the user chose TS3's swimwear icon
("Icono de bañador de TS3": TS3's CAS has no underwear category or icon).
- BusinessUniformDialog.cs: opens Uniform.NativeSelect (base 0xD0FD9000, 712x536, 4x3 square tiles, create /
  saved as skewer tabs in TabContainer 0x34, shoes on their own button 0x23, camera puck with rotate petals);
  the TS2 page slider is gone.
- OFBLayoutLocalization.cs: the retired Uniform initial-label entries removed (dead).
- Bootstrap.cs: version 0.38.11.

Resources: replaces the DLL; ADDS the native layout (tools/build_uniform_native_ui_03811.py); REMOVES the old
Uniform layout and the pictures only it referenced. No STBL change. Every other resource of 0.38.10 stays
byte-identical. One complete .package; no DLL in Overrides.
Dry run: OFB_PACKAGE_OUT=<scratch dir> packs and checks there, without docs, checkpoint or delivery files.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource,fnv
S=Path('D:/TS3_Modding_Build/OFB/uniform_native_0_38_11');R=Path(os.environ.get('OFB_PACKAGE_OUT')or'D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.11');DRY=bool(os.environ.get('OFB_PACKAGE_OUT'))
UI=Path('D:/TS3_Modding_Build/OFB/uniform_native_ui_0_38_11')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.10/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='369a01325d8c3ae0e81bc7e6ea0c37ff4544d8b67ebe206683a630a21b2e9c37'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','ui/employees/uniforms/scripts/BusinessUniformDialog.cs','ui/shared/scripts/OFBLayoutLocalization.cs'}
NEW=['Elanvr.OpenForBusiness.Uniform.NativeSelect']
OLD_NAMES=['Elanvr.OpenForBusiness.Uniform']
OTHER_NATIVE=['Elanvr.OpenForBusiness.ClothingTry.NativeSelect','Elanvr.OpenForBusiness.ClothingStyle.NativeSelect','Elanvr.OpenForBusiness.ClothingBuy.NativeSelect','Elanvr.OpenForBusiness.PetShop.NativeSelect','Elanvr.OpenForBusiness.SalonAppearance.NativeSelect']
LAYOUT=0x025c95b6;PNG=0x2f7d0004;OLD_LAYOUTS=[(LAYOUT,0,fnv(n))for n in OLD_NAMES]
KEY=re.compile(r'key="([0-9a-fA-F]{8}):([0-9a-fA-F]{8}):([0-9a-fA-F]{16})"')
EVIDENCE=os.environ.get('OFB_BENCH_EVIDENCE')or'bench pending (user: "Ahora no"); offline: layout builder checks, compile, 59-suite gate'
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
 writer.BASE=BASE;writer.VERSION='0.38.11.0';dll,dllhash,stamp=writer.check_build()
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
 ui=read(UI/'manifest.json');assert ui['version']=='0.38.11'and ui['layout']==NEW[0]and len(ui['resources'])==1
 for r,name in zip(ui['resources'],NEW):
  key=(r['type'],r['group'],r['instance']);raw=(UI/r['file']).read_bytes();assert hraw(raw)==r['sha256'],r['file']
  assert r['replaces_sha256']is None and key not in original and key==(LAYOUT,0,fnv(name)),('native resource collides',key)
  extra[key]=raw;ui_rows.append(dict(name=name,sha256=r['sha256'],size=ui['size'],controls=ui['controls'],tiles=12,underwear_icon=ui['underwear_icon']))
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
 count=writer.round_trip(pending,kept,extra,script,replacement);assert count==len(original)-removed+1,(count,len(original))
 n,left=cut_check.scan(pending);assert not left,left
 n,left=uv_check.scan(pending);assert not left,left
 report=dict(status='PASS',version='0.38.11',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.11.0',resources=count,
  replaced_resources=1,replaced=dict(dll=1),added_resources=1,added=dict(layout=1),removed_resources=removed,removed=dict(layout=len(OLD_LAYOUTS),png=len(retired)),
  unchanged_previous_resources=len(original)-1-removed,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE,changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  native_layouts=dict(builder='tools/build_uniform_native_ui_03811.py',layouts=ui_rows),
  layout_images=dict(game=len(game),own=len(ours)),retired_windows=dict(layouts=OLD_NAMES,resources=retired_rows),strings=dict(added=[],tables_changed=0),
  ts2_differences=['square tiles 4x3 (12 per page) instead of 3x3 tall tiles (approved pattern: clothing / salon)','"n / m" pager with arrows instead of the slider','separate shoes button (approved)',
   'camera puck with rotate petals instead of side / front toggle (approved ring)','create / saved as skewer tabs (Buy pattern)','employee / uniform name under the title (salon pattern)',
   'underwear tab with the TS3 swimwear icon (user choice)'],
  targeted_tests=dict(bench='OFB Test Bench uniform_native (real mouse, tools/bench_mouse.py)',
   text_catalog='tools/verify_text_catalog_03626.py',massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',workbench_scans='verify_workbench_cutouts_03632 / verify_workbench_uv_selectors_03631'),
  known_issues=['Garment thumbnails and the 3D view appear progressively while TS3 renders them.',
   'The temporary design preset for CAS-recoloured garments (no matching preset) has not been exercised in game yet.'],
  native_game_executed='test bench (lab DLL)' if os.environ.get('OFB_BENCH_EVIDENCE') else 'not yet (bench pending)')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 if DRY:print('DRY RUN PASS:',count,'resources;',report['package_sha256']);return
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/UNIFORMES_INTERFAZ_NATIVA_0_38_11.md','LEEME.md'),(B/'docs/uniformes_interfaz_nativa_0_38_11.jpg','uniformes_interfaz_nativa_0_38_11.jpg'),
  (B/'docs/MINIATURAS_PELUQUERIA_UNIFORMES_0_38_10.md','MINIATURAS_PELUQUERIA_UNIFORMES.md'),(B/'docs/miniaturas_peluqueria_0_38_10.jpg','miniaturas_peluqueria_0_38_10.jpg'),
  (B/'docs/ROPA_PROBAR_ESTILO_NATIVA_0_38_9.md','ROPA_PROBAR_ESTILO_NATIVA.md'),(B/'docs/ropa_probar_estilo_nativa_0_38_9.jpg','ropa_probar_estilo_nativa_0_38_9.jpg'),(B/'docs/ropa_miniaturas_color_0_38_9.jpg','ropa_miniaturas_color_0_38_9.jpg'),
  (B/'docs/ROPA_INTERFAZ_NATIVA_0_38_8.md','ROPA_INTERFAZ_NATIVA.md'),(B/'docs/ropa_interfaz_nativa_0_38_8.jpg','ropa_interfaz_nativa.jpg'),
  (B/'docs/PELUQUERIA_INTERFAZ_NATIVA_0_38_7.md','PELUQUERIA_INTERFAZ_NATIVA.md'),(B/'docs/peluqueria_interfaz_nativa_0_38_7.jpg','peluqueria_interfaz_nativa.jpg'),
  (B/'docs/VISTA_PREVIA_3D_0_38_6.md','VISTA_PREVIA_3D.md'),(B/'docs/MASCOTAS_INTERFAZ_NATIVA_0_38_5.md','MASCOTAS_INTERFAZ_NATIVA.md'),(B/'docs/mascotas_interfaz_nativa_0_38_5.jpg','mascotas_interfaz_nativa.jpg'),
  (B/'docs/MASAJES_NEGOCIO_0_38_3.md','MASAJES_NEGOCIO.md'),(B/'docs/GERENTES_0_38_2.md','GERENTES.md'),(B/'docs/HORARIO_NEGOCIO_0_38_1.md','HORARIO_NEGOCIO.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL replaced, native uniform window added, old window removed (%d resources); all other resources byte-identical'%removed);print(report['package_sha256'])
if __name__=='__main__':main()
