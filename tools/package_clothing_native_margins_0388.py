"""0.38.8 on the EXACT 0.38.7 package: the "Comprar ropa" window rebuilt with native TS3 art, plus the
right-margin fix for the two native windows made before it (pets 0.38.5, salon 0.38.7).

User requests (8/12/2026): "ahora haz lo mismo con la de Comprar ropa" (like the pet and salon windows);
redesign feedback (Prendas/Cesta as icon tabs above the card, centred cart totals, taller left panel, the
right margin "una constante en las 3 UIs"); "Ok, está bien, me agrada, solo aplica el fix del margen a las
otras interfaces que re-creaste".
- ClothingCollectionDialog.cs: the Buy kind opens ClothingBuy.NativeSelect (base 0xD0FD6000): TS3 tabs
  0x30/0x31 in TabContainer 0x34, shoes 0x23, page text 0x61, camera puck 0x70-0x73, 4x2 tiles
  0x100+n, stock meter 0x83/0x84. Try/Style keep their layouts.
- OFBLayoutLocalization.cs: the retired ClothingBuy layout's initial-label entry removed (dead).
- Bootstrap.cs: version 0.38.8.

Resources: replaces the DLL; ADDS the clothing native layout (tools/build_clothing_buy_native_ui_0388.py);
REPLACES the pet and salon native layouts with their margin-fixed builds (tools/build_native_margins_0388.py,
same builders with MARGIN_FIX); REMOVES the old ClothingBuy layout and the pictures only it referenced.
No STBL change. Every other resource of 0.38.7 stays byte-identical. One complete .package; no DLL in Overrides.
"""
from pathlib import Path
import sys,json,shutil,hashlib,os,re
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
import project
import package_workbenches_0350 as writer
from package_mod import script_resource,fnv
S=Path('D:/TS3_Modding_Build/OFB/clothing_native_margins_0_38_8');R=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.8')
CLOTHING=Path('D:/TS3_Modding_Build/OFB/clothing_buy_native_ui_0_38_8');MARGINS=Path('D:/TS3_Modding_Build/OFB/native_margins_0_38_8')
BASE=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.38.7/Elanvr_OpenForBusiness_TS3.package')
BASEHASH='d443867d4df986e293a8be1e32453972d758110012fbc428efeeda4a4c3bac89'
EXPECTED_CHANGED={'modules/core/lifecycle/Bootstrap.cs','ui/clothing/scripts/ClothingCollectionDialog.cs','ui/shared/scripts/OFBLayoutLocalization.cs'}
NEW='Elanvr.OpenForBusiness.ClothingBuy.NativeSelect';OLD_NAME='Elanvr.OpenForBusiness.ClothingBuy'
FIXED=['Elanvr.OpenForBusiness.PetShop.NativeSelect','Elanvr.OpenForBusiness.SalonAppearance.NativeSelect']
LAYOUT=0x025c95b6;PNG=0x2f7d0004;OLD_LAYOUT=(LAYOUT,0,fnv(OLD_NAME))
KEY=re.compile(r'key="([0-9a-fA-F]{8}):([0-9a-fA-F]{8}):([0-9a-fA-F]{16})"')
EVIDENCE=('OFB Test Bench (lab DLL + layouts over 0.38.7), real OS mouse clicks (tools/bench_mouse.py): '
 'clothing_buy_native run 20261208_100009: 23/23 control checks PASS (tiles, add x2, pages, rotate, face/body, 4 categories, '
 'gender/age filters, cart tab, cart item, remove, store tab) and accept returned the garment; video frames reviewed. '
 'MARGIN_BENCH')
MARGIN_EVIDENCE=os.environ.get('OFB_MARGIN_BENCH','')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def hraw(b):return hashlib.sha256(b).hexdigest()
def read(p):return json.loads(Path(p).read_text(encoding='utf8'))
def dump(p,d):p.parent.mkdir(exist_ok=True,parents=True);p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def refs(xml):return {(int(t,16),int(g,16),int(i,16))for t,g,i in KEY.findall(xml)}
def main():
 assert MARGIN_EVIDENCE,'Set OFB_MARGIN_BENCH to the pets_native/salon_native margin bench result first'
 basehash=sha(BASE);assert basehash==BASEHASH;original=writer.table(BASE)
 prior=read(BASE.with_suffix('.manifest.json'))['production_source_hashes']
 sources={r['new']:writer.digest(B/r['new'])for r in project.current_sources()}
 for r in project.current_sources():assert os.path.samefile(B/r['new'],B/r['old']),r
 changed=sorted(n for n,h in sources.items()if n in prior and prior[n]!=h);added=sorted(set(sources)-set(prior))
 assert set(changed)==EXPECTED_CHANGED and not added and set(prior)<=set(sources),(changed,added)
 writer.BASE=BASE;writer.VERSION='0.38.8.0';dll,dllhash,stamp=writer.check_build()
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
 kept=dict(original);extra={};replaced_rows=[]
 # 1. The clothing native layout (new key).
 ui=read(CLOTHING/'manifest.json');assert ui['version']=='0.38.8'and ui['layout']==NEW and len(ui['resources'])==1
 r,=ui['resources'];key=(r['type'],r['group'],r['instance']);raw=(CLOTHING/r['file']).read_bytes();assert hraw(raw)==r['sha256'],r['file']
 assert r['replaces_sha256']is None and key not in original and key==(LAYOUT,0,fnv(NEW)),('native resource collides',key);extra[key]=raw
 # 2. Pet and salon native layouts: margin-fixed builds replace the shipped ones (same keys).
 for folder,name in zip(['pets','salon'],FIXED):
  m=read(MARGINS/folder/'manifest.json');assert m['version']=='0.38.8',(folder,m.get('version'))
  lab,=read(MARGINS/folder/'lab_manifest.json')['resources'];key=(lab['type'],lab['group'],lab['instance'])
  assert key==(LAYOUT,0,fnv(name))and key in original and hraw(raw_of(key))==lab['replaces_sha256'],(name,'base layout differs')
  raw=(MARGINS/folder/lab['file']).read_bytes();assert hraw(raw)==lab['sha256']!=lab['replaces_sha256']
  # Pictures the builder regenerates must equal the shipped ones (only the layout changes).
  for png in (MARGINS/folder).glob('*.png'):
   k=(PNG,0,int(png.stem,16));assert k in original and raw_of(k)==png.read_bytes(),('regenerated picture missing or different',png.name)
  del kept[key];extra[key]=raw;replaced_rows.append(dict(layout=name,old_sha256=lab['replaces_sha256'],new_sha256=lab['sha256']))
 # 3. Retire the old ClothingBuy window: its layout and the pictures only it referenced.
 layouts={k:(extra[k] if k in extra else raw_of(k)).decode('utf8','replace')for k in set(original)|set(extra) if k[0]==LAYOUT}
 assert OLD_LAYOUT in layouts;own=set(original)
 old_refs=refs(layouts[OLD_LAYOUT])&own;other=set().union(*[refs(x)&own for k,x in layouts.items()if k!=OLD_LAYOUT])
 retired=sorted(old_refs-other);assert all(k[0]==PNG for k in retired),retired
 retired_rows=[dict(type=k[0],group=k[1],instance=k[2],sha256=hraw(raw_of(k)))for k in [OLD_LAYOUT]+retired]
 for k in [OLD_LAYOUT]+retired:del kept[k]
 code=''.join(p.read_text(encoding='utf8',errors='replace')for p in (B/'src').glob('*.cs'))
 literals={int(h,16)for h in re.findall(r'0x([0-9a-fA-F]{16})',code)};names={fnv(s)for s in re.findall(r'"([^"\r\n]{1,200})"',code)}
 assert not({k[2]for k in retired}&(literals|names)),'code still references a retired picture'
 assert '"%s"'%OLD_NAME not in code,'code still opens the retired layout'
 # Every picture the three native layouts use ships with us or is installed game art.
 after=set(kept)|set(extra);used=set().union(*[refs(layouts[(LAYOUT,0,fnv(n))])for n in [NEW]+FIXED])
 ours={k for k in used if k[0]==PNG and k in own};assert ours<=after,sorted(ours-after)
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
 report=dict(status='PASS',version='0.38.8',package_sha256=sha(pending),assembly_sha256=dllhash,assembly_version='0.38.8.0',resources=count,
  replaced_resources=3,replaced=dict(dll=1,layout=2),added_resources=1,added=dict(layout=1),removed_resources=removed,removed=dict(layout=1,png=len(retired)),
  unchanged_previous_resources=len(original)-3-removed,base=str(BASE),base_sha256=basehash,regression_suites=stamp['test_suites'],
  native_game_evidence=EVIDENCE.replace('MARGIN_BENCH',MARGIN_EVIDENCE),changed_source_files=changed,added_source_files=added,production_source_hashes=sources,
  native_layout=dict(name=NEW,sha256=ui['resources'][0]['sha256'],size=ui['size'],builder='tools/build_clothing_buy_native_ui_0388.py'),
  margin_fix=dict(builder='tools/build_native_margins_0388.py',rule='panels end at W-35 so the light dialog interior leaves 10 px on both sides',layouts=replaced_rows),
  layout_images=dict(game=len(game),own=len(ours)),retired_window=dict(layout=OLD_NAME,resources=retired_rows),strings=dict(added=[],tables_changed=0),
  targeted_tests=dict(bench='OFB Test Bench clothing_buy_native + pets_native/salon_native (real mouse, tools/bench_mouse.py)',
   clothing_ui='tests/run_clothing_ui_flow_tests.py / run_clothing_ui_selection_tests.py (native Buy layout doubles)',
   text_catalog='tools/verify_text_catalog_03626.py',massage_fixes='tools/verify_massage_fixes_0372.py',massage_lemonade='tools/verify_massage_lemonade_0370.py',workbench_scans='verify_workbench_cutouts_03632 / verify_workbench_uv_selectors_03631'),
  known_issues=['Garment thumbnails and the 3D view appear progressively while TS3 renders them.',
   'In the cart tab the hidden filter rows leave empty space above the grid.',
   'The thin divider between the cart count and the total is faint on the white card.'],
  native_game_executed='test bench (lab DLL); user validation pending')
 pending.rename(out);dump(out.with_suffix('.manifest.json'),report)
 for r in project.current_sources():
  src=B/r['new'];dest=S/'checkpoint/sources'/r['new'];dest.parent.mkdir(exist_ok=True,parents=True);shutil.copy2(src,dest)
 for name in['Elanvr_OpenForBusiness.dll','compile_manifest.json','ticket_0_21_2_tests.json','ticket_0_21_2_stamp.json']:shutil.copy2(B/'build'/name,S/name)
 for doc,name in[(B/'docs/ROPA_INTERFAZ_NATIVA_0_38_8.md','LEEME.md'),(B/'docs/ropa_interfaz_nativa_0_38_8.jpg','ropa_interfaz_nativa.jpg'),
  (B/'docs/PELUQUERIA_INTERFAZ_NATIVA_0_38_7.md','PELUQUERIA_INTERFAZ_NATIVA.md'),(B/'docs/peluqueria_interfaz_nativa_0_38_7.jpg','peluqueria_interfaz_nativa.jpg'),
  (B/'docs/VISTA_PREVIA_3D_0_38_6.md','VISTA_PREVIA_3D.md'),(B/'docs/MASCOTAS_INTERFAZ_NATIVA_0_38_5.md','MASCOTAS_INTERFAZ_NATIVA.md'),(B/'docs/mascotas_interfaz_nativa_0_38_5.jpg','mascotas_interfaz_nativa.jpg'),
  (B/'docs/MASAJES_NEGOCIO_0_38_3.md','MASAJES_NEGOCIO.md'),(B/'docs/GERENTES_0_38_2.md','GERENTES.md'),(B/'docs/HORARIO_NEGOCIO_0_38_1.md','HORARIO_NEGOCIO.md')]:
  if doc.exists():shutil.copy2(doc,R/name)
 dump(S/'delivery.json',report);print('PASS:',count,'resources; DLL + pet/salon layouts replaced, native clothing window added (1), old window removed (%d); all other resources byte-identical'%removed);print(report['package_sha256'])
if __name__=='__main__':main()
