"""Local DBPF2 build with authored code and artwork extracted from the user's TS2."""
from pathlib import Path
import argparse,hashlib,json,struct,zipfile,re,sys

BASE=Path(__file__).resolve().parent
ROOT=BASE.parents[1]

def fnv(text):
    value=0xcbf29ce484222325
    for byte in text.lower().encode('utf8'):value=((value*0x100000001b3)^byte)&0xffffffffffffffff
    return value

def script_resource(dll):
    blocks=(len(dll)+511)//512
    if not 0<blocks<=65535:raise ValueError('Invalid assembly size')
    return struct.pack('<BI',1,0x2bc4f79f)+bytes(64)+struct.pack('<H',blocks)+bytes(blocks*8)+dll.ljust(blocks*512,b'\0')

def string_table(strings):
    result=bytearray(struct.pack('<4sBH I H I',b'STBL',2,0,len(strings),0,0))
    for key,value in sorted(strings.items()):
        encoded=value.encode('utf-16-le');result+=struct.pack('<QI',fnv(key),len(encoded)//2)+encoded
    return bytes(result)

def name_map(names):
    result=bytearray(struct.pack('<II',1,len(names)))
    for key,name in sorted(names.items()):
        encoded=name.encode('utf8');result+=struct.pack('<QI',key,len(encoded))+encoded
    return bytes(result)

def write_dbpf(path,resources):
    keys=[(t,g,i)for t,g,i,p in resources]
    if len(set(keys))!=len(keys):raise ValueError('Duplicate resource TGI in package')
    result=bytearray(96);entries=[]
    for typ,group,instance,payload in resources:
        result+=bytes((-len(result))%4);offset=len(result);result+=payload
        entries.append(struct.pack('<8I',typ,group,instance>>32,instance&0xffffffff,offset,len(payload)|0x80000000,len(payload),0x00010000))
    result+=bytes((-len(result))%4);index_pos=len(result);index=struct.pack('<I',0)+b''.join(entries);result+=index
    result[:4]=b'DBPF';struct.pack_into('<II',result,4,2,0);struct.pack_into('<I',result,36,len(entries));struct.pack_into('<I',result,44,len(index));struct.pack_into('<I',result,60,3);struct.pack_into('<I',result,64,index_pos)
    path.write_bytes(result)

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--out',type=Path,default=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.11.2'));args=parser.parse_args();out=args.out.resolve();out.mkdir(parents=True,exist_ok=True)
    dll=(BASE/'build/Elanvr_OpenForBusiness.dll').read_bytes()
    if dll[:2]!=b'MZ':raise ValueError('Compile the DLL first')
    compile_stamp=json.loads((BASE/'build/compile_manifest.json').read_text());test_stamp=json.loads((BASE/'build/verification_stamp.json').read_text())
    digest=hashlib.sha256(dll).hexdigest()
    if compile_stamp['version']!='0.11.2.0' or compile_stamp['assembly_sha256']!=digest or test_stamp['assembly_sha256']!=digest:raise ValueError('Assembly version, build and tested binary must match')
    actual_sources={str(p.relative_to(BASE)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sorted((BASE/'src').glob('*.cs'))}
    if actual_sources!=compile_stamp['sources']:raise ValueError('Source changed after compilation')
    actual_tests={str(p.relative_to(BASE)):hashlib.sha256(p.read_bytes()).hexdigest()for p in sorted((BASE/'tests').glob('*'))if p.suffix in ('.cs','.py','.tsv')}
    if actual_tests!=test_stamp['tests']or hashlib.sha256((BASE/'build/test_report.json').read_bytes()).hexdigest()!=test_stamp['report_sha256']:raise ValueError('Tests or report changed after verification')
    sys.path.insert(0,str(BASE/'tools'))
    from verify_trade_synchronization import verify as verify_shared_graph
    shared_graph_report=verify_shared_graph()
    (BASE/'build/shared_graph_report.json').write_text(json.dumps(shared_graph_report,indent=2),encoding='utf8')
    strings={'Elanvr/OpenForBusiness:Name':'Nombre','Elanvr/OpenForBusiness:State':'Estado y detalles',
             'Elanvr.OpenForBusiness.CashRegister.Name':'Caja registradora â€” Abren Negocios',
             'Elanvr.OpenForBusiness.CashRegister.Description':'La caja exclusiva para tus negocios. ColÃ³cala sobre una encimera, asigna un cajero o atiÃ©ndela con el propietario. Cobra la mercancÃ­a real de Abren Negocios; no vende productos predeterminados. Disponible para viviendas y locales comunitarios.',
             'Elanvr.OpenForBusiness.RestockSign.Name':'Agotado â€” Abren Negocios',
             'Elanvr.OpenForBusiness.RestockSign.Description':'Este cartel conserva el puesto del artÃ­culo elegido por un cliente. Usa Reponer mercancÃ­a para llenar el mismo espacio. Se genera automÃ¡ticamente; no se compra por separado.',
             'Elanvr.OpenForBusiness.OpenClosedSign.Name':'Letrero "Abierto/Cerrado" de Guerra y Comercio',
             'Elanvr.OpenForBusiness.OpenClosedSign.Description':'El letrero original de Abren Negocios. Abre o cierra el negocio al pÃºblico, convoca empleados y envÃ­a al personal a casa. Todos los letreros del solar muestran el mismo estado: verde, abierto; rojo, cerrado. ColÃ³calo en una pared de una vivienda o local registrado como negocio.'}
    script=fnv('Elanvr.OpenForBusiness.Assembly');bootstrap=fnv('Elanvr.OpenForBusiness.Bootstrap');table=fnv('Elanvr.OpenForBusiness.Strings.v1')&0x00ffffffffffffff
    strings.update({'Elanvr.OpenForBusiness.CustomerBag.Name':'Bolsa de compras','Elanvr.OpenForBusiness.CustomerBag.Description':'Conserva las compras pendientes. El personal puede recoger una bolsa abandonada sin cobrar al cliente.', 'Elanvr.OpenForBusiness.BusinessAward.Name':'Premio Â«Lo mejor de lo mejorÂ»','Elanvr.OpenForBusiness.BusinessAward.Description':'Concedido por la reseÃ±a favorable de un crÃ­tico comercial cuya experiencia ha alcanzado al menos tres estrellas. Modelo de certificado nativo de Los Sims 3.'})
    resources=[(0x073faa07,0,script,script_resource(dll)),(0x0333406c,0,bootstrap,b'<?xml version="1.0" encoding="utf-8"?><base><Current_Tuning><kInstantiator value="True" /></Current_Tuning></base>')]
    names={script:'Elanvr.OpenForBusiness.Assembly',bootstrap:'Elanvr.OpenForBusiness.Bootstrap'}
    for language,label in [(0,'Fallback'),(0x13,'SpanishSpain'),(0x14,'SpanishMexico')]:
        instance=(language<<56)|table;resources.append((0x220557da,0,instance,string_table(strings)));names[instance]='Elanvr.OpenForBusiness.Strings.'+label
    register_dir=BASE/'local_ts3_register';register=json.loads((register_dir/'manifest.json').read_text(encoding='utf8'))
    for typ,kind in [(0x319e4f1d,'OBJD'),(0x02dc343f,'OBJK')]:
        instance=register['keys'][kind];resources.append((typ,0,instance,(register_dir/('BusinessRegister.'+kind.lower())).read_bytes()));names[instance]='Elanvr.OpenForBusiness.CashRegister.'+kind
    instance=fnv('Elanvr.OpenForBusiness.CashRegister.ProductMap');resources.append((0xf3a38370,0,instance,struct.pack('<IIQQ',1,1,fnv(register['name']),register['keys']['OBJD'])));names[instance]='Elanvr.OpenForBusiness.CashRegister.ProductMap'
    trade_objects=json.loads((BASE/'local_ts3_trade_objects/manifest.json').read_text())
    trade_animations=json.loads((BASE/'local_ts3_trade_animations/manifest.json').read_text())
    trade_report=json.loads((BASE/'build/trade_port_report.json').read_text())
    placement_report=json.loads((BASE/'build/register_placement_report.json').read_text())
    for resource,h in placement_report['asset_sha256'].items():
        if hashlib.sha256((BASE/'local_ts3_trade_objects'/resource).read_bytes()).hexdigest()!=h:raise ValueError('Register placement changed after verification: '+resource)
    if trade_report['object_animation_capabilities']['register_objk_sha256']!=hashlib.sha256((BASE/'local_ts3_register/BusinessRegister.objk').read_bytes()).hexdigest():raise ValueError('Register animation capabilities changed after verification')
    trade_regression=json.loads((BASE/'build/trade_regression_report.json').read_text())
    for resource,h in trade_regression['verified_sha256'].items():
        if hashlib.sha256((BASE/resource).read_bytes()).hexdigest()!=h:raise ValueError('Approved trade resource changed after regression verification: '+resource)
    trade_hashes={str(folder)+'/'+r['file']:r['sha256']for folder,m in [('local_ts3_trade_objects',trade_objects),('local_ts3_trade_animations',trade_animations)]for r in m['resources']}
    if trade_report['asset_sha256']!=trade_hashes:raise ValueError('Trade assets changed after verification')
    for source,h in trade_animations['source_sha256'].items():
        if hashlib.sha256((BASE/'research/register_port'/(source+'_anim.bin')).read_bytes()).hexdigest()!=h:raise ValueError('Original animation source changed')
    for source,h in trade_animations['exporter_sha256'].items():
        if hashlib.sha256((BASE/'tools'/source).read_bytes()).hexdigest()!=h:raise ValueError('Trade animation exporter changed after build')
    for directory,asset in [('local_ts3_trade_objects',trade_objects),('local_ts3_trade_animations',trade_animations)]:
        for r in asset['resources']:
            payload=(BASE/directory/r['file']).read_bytes()
            if hashlib.sha256(payload).hexdigest()!=r['sha256']:raise ValueError('Trade payload changed: '+r['file'])
            resources.append((r['type'],r['group'],r['instance'],payload));names[r['instance']]=r.get('name','Elanvr.OpenForBusiness.Trade.'+r['file'])
    props=[o for o in trade_objects['objects']if 'keys'in o];instance=fnv('Elanvr.OpenForBusiness.TradeProps.ProductMap')
    resources.append((0xf3a38370,0,instance,struct.pack('<II',1,len(props))+b''.join(struct.pack('<QQ',fnv(o['name']),o['keys']['OBJD'])for o in props)));names[instance]='Elanvr.OpenForBusiness.TradeProps.ProductMap'
    signs_dir=BASE/'local_ts3_restock_signs';signs=json.loads((signs_dir/'manifest.json').read_text(encoding='utf8'))
    for entry in signs['resources']:
        payload=(signs_dir/entry['file']).read_bytes()
        if hashlib.sha256(payload).hexdigest()!=entry['sha256']:raise ValueError('Restock asset changed after verification: '+entry['file'])
        resources.append((entry['type'],entry['group'],entry['instance'],payload));names[entry['instance']]='Elanvr.OpenForBusiness.RestockSign.'+entry['file']
    instance=fnv('Elanvr.OpenForBusiness.RestockSign.ProductMap');payload=struct.pack('<II',1,len(signs['objects']))+b''.join(struct.pack('<QQ',fnv(o['name']),o['keys']['OBJD'])for o in signs['objects']);resources.append((0xf3a38370,0,instance,payload));names[instance]='Elanvr.OpenForBusiness.RestockSign.ProductMap'
    open_dir=BASE/'local_ts3_open_closed';open_sign=json.loads((open_dir/'manifest.json').read_text(encoding='utf8'))
    for entry in open_sign['resources']:
        payload=(open_dir/entry['file']).read_bytes()
        if hashlib.sha256(payload).hexdigest()!=entry['sha256']:raise ValueError('Open/closed asset changed: '+entry['file'])
        resources.append((entry['type'],entry['group'],entry['instance'],payload));names[entry['instance']]='Elanvr.OpenForBusiness.OpenClosedSign.'+entry['file']
    instance=fnv('Elanvr.OpenForBusiness.OpenClosedSign.ProductMap');resources.append((0xf3a38370,0,instance,struct.pack('<IIQQ',1,1,fnv(open_sign['name']),open_sign['keys']['OBJD'])));names[instance]='Elanvr.OpenForBusiness.OpenClosedSign.ProductMap'
    customer_assets={}
    for directory,label in [('local_ts3_customer_bags','CustomerBag'),('local_ts3_customer_award','BusinessAward')]:
        asset_dir=BASE/directory;asset=json.loads((asset_dir/'manifest.json').read_text());customer_assets[label]=asset
        for entry in asset['resources']:
            payload=(asset_dir/entry['file']).read_bytes()
            if hashlib.sha256(payload).hexdigest()!=entry['sha256']:raise ValueError('Customer asset changed: '+entry['file'])
            resources.append((entry['type'],entry['group'],entry['instance'],payload));names[entry['instance']]='Elanvr.OpenForBusiness.'+label+'.'+entry['file']
        objects=asset.get('objects',[asset]);instance=fnv('Elanvr.OpenForBusiness.'+label+'.ProductMap')
        resources.append((0xf3a38370,0,instance,struct.pack('<II',1,len(objects))+b''.join(struct.pack('<QQ',fnv(o['name']),o['keys']['OBJD'])for o in objects)));names[instance]='Elanvr.OpenForBusiness.'+label+'.ProductMap'
    animation_dir=BASE/'local_ts3_animations';animation=json.loads((animation_dir/'manifest.json').read_text())
    animation_test=json.loads((BASE/'build/animation_test_report.json').read_text())
    if animation_test['asset_sha256']!={r['file']:r['sha256']for r in animation['resources']} or animation_test['source_sha256']!=animation['source_sha256']:raise ValueError('Animations changed after verification')
    if animation_test['carry_mesh_sha256']!=hashlib.sha256((BASE/'local_ts3_customer_bags/Carry.json').read_bytes()).hexdigest():raise ValueError('Carry geometry changed after animation verification')
    for entry in animation['resources']:
        payload=(animation_dir/entry['file']).read_bytes()
        if hashlib.sha256(payload).hexdigest()!=entry['sha256']:raise ValueError('Animation asset changed: '+entry['file'])
        resources.append((entry['type'],entry['group'],entry['instance'],payload));names[entry['instance']]=entry.get('name',animation['clip']) if entry['type']==0x6B20C4F3 else animation['graph'] if entry['type']==0x02D5DF13 else 'Elanvr.OpenForBusiness.ShoppingBag.RightArmMask'
    for layout in sorted((BASE/'assets').glob('*.xml')):
        instance=fnv(layout.stem);resources.append((0x025c95b6,0,instance,layout.read_bytes()));names[instance]=layout.stem
    images=BASE/'local_ts2_ui/converted';image_manifest=json.loads((images/'resources.json').read_text())
    for key,entry in sorted(image_manifest.items()):
        instance=int(key,16);resources.append((0x2f7d0004,0,instance,(images/entry['file']).read_bytes()));names[instance]='Elanvr.OpenForBusiness.TS2.Image.'+key
    resources.append((0x2f7d0004,0,0xd04d5c83bfa3cd2a,(BASE/'assets/EmployeeSphere.png').read_bytes()));names[0xd04d5c83bfa3cd2a]='Elanvr.OpenForBusiness.EmployeeSphere'
    fonts=BASE/'local_ts2_ui/font';font_manifest=json.loads((fonts/'resources.json').read_text());font=font_manifest['font']
    resources.append((0x062e9ee0,0,font['instance'],(fonts/font['file']).read_bytes()));names[font['instance']]='Elanvr.OpenForBusiness.TS2.Font'
    for css in font_manifest['css']:
        resources.append((css['type'],css['group'],css['instance'],(fonts/css['file']).read_bytes()));names[css['instance']]='Elanvr.OpenForBusiness.TS2.Styles.'+css['file']
    resources.append((0x0166038c,0,fnv('Elanvr.OpenForBusiness.Names'),name_map(names)))
    package=out/'Elanvr_OpenForBusiness_TS3.package';write_dbpf(package,resources)
    reports=json.loads((BASE/'build/test_report.json').read_text())
    assertion_counts=[re.findall(r'(?m)^(\d+) [^\r\n]*assertions passed',r['output'])for r in reports]
    if not all(assertion_counts):raise ValueError('Missing assertion totals in verification report')
    assertions=sum(int(n)for counts in assertion_counts for n in counts)
    if any(r['exit_code']for r in reports):raise ValueError('Offline test suite failed')
    manifest={
        'name':'Abren Negocios para TS3','version':'0.11.2','date':'2026-10-10',
        'status':'Diagnostic candidate with early shutdown invalidation, isolated cleanup and support for the temporary autonomous integration driver. Checkout and normal shutdown still require TS3 runtime evidence.',
        'package':package.name,'bytes':package.stat().st_size,'sha256':hashlib.sha256(package.read_bytes()).hexdigest(),
        'assembly_sha256':hashlib.sha256(dll).hexdigest(),
        'compiled_against':'Original local TS3 1.67.2.024002 game assemblies; Windows .NET 3.5 compiler',
        'installed':False,'in_game_tested':False,'offline_assertions':assertions,
        'resources':[f'{t:08X}:{g:08X}:{i:016X}'for t,g,i,p in resources],
        'requires':['The Sims 3 for Windows with script-mod framework','World Adventures for native register placement/footprint resources; Ambitions for styling/crafting','Seasons and Into the Future for optional wildflowers and bot production'],
        'exclusive_register':register,
        'restock_signs':signs,
        'open_closed_sign':open_sign,
        'customer_assets':customer_assets,
        'register_catalog':{'name':strings['Elanvr.OpenForBusiness.CashRegister.Name'],'price':750,'category':'Electronics / Misc','placement':'Counter surface; residential and community lots','native_model_reused':True,'vanilla_registers_overridden':False},
        'ea_assemblies_bundled':False,'local_ts2_ui_images_bundled':len(image_manifest),'local_ts2_font_bundled':True,'css_existing_styles_changed':False,
        'ui_artwork_provenance':'Extracted read-only from this userâ€™s local TS2 Legacy Collection. Local build; the source ZIP excludes artwork and font binaries.',
        'implementation':['Household-owned residential/community businesses','Original TS2 OFB tracker artwork and geometry, five adjacent panes, hiring, perk tree and percentage-price dialogs; original font converted to CFF; alpha hit testing for overlapping price segments','Actual merchandise transfer and atomic one-payment baskets governed by shopping motive and funds, with no three-item cap','Catalog restock from a persisted template and real crafted replacements','NPC customers and workers with restored autonomy/roles','Loyalty stars, business rank and highest-rank anti-farming','Seven practice badge tracks and bounded teaching','Five branches with five distinct advantage descriptions and TS3-adapted effects','Employee jobs, wages, breaks, morale, quit and manager','Actual native cooking, food handover and makeover callbacks','Hourly admission, schedules and manager operation in an open world','Saved business registry, stock and talent data'],
        'not_completed':['In-game startup, routing, animation, UI and persistence validation; pixel-exact runtime certification','Remaining TS2 dialogs: individual custom price, wage, uniform and business-specific confirmations; current fallback dialogs still use TS3 UI','Restaurant groups, table reservation, host seating, order taking, eating and native-style bills','Exact reporter lifecycle and review expiry across closures; native TS3 certificate used for the physical award','Custom uniform design and native UI runtime verification','Buy-mode wholesale pricing, original 25-perk equivalence and pass-along reward knowledge','Object-specific retail whitelist, original per-object Crapness inputs, bot commerce, complex crafted item variants and cross-world/property transfer compatibility','Ordinary social relationship changes feeding the buy bar and exact sales animations; native TS3 picker used to choose a different product to show','Original fixed GUID tier mapping and vacation/nightlife customer population branches; TS3 open-world/trait/relationship adapters require runtime validation'],
        'research':{'EP3_matched_BHAV_BCON':980,'EP9_matched_BHAV_BCON':1562,'EP3_business_Lua':93,'EP9_business_Lua':92,'note':'Read-only bytecode disassembly and selective semantic reconstruction, not a complete decompilation of native engine functions'},
        'verification_note':'Domain tests execute authored logic and duty/bootstrap tests use simulator doubles; metadata checks only reflect the assembly. None execute the TS3 simulator.'}
    manifest['implementation'] += ['Exclusive native-model register with original mesh/material references, private OBJD/OBJK and name-to-product mapping','One checkout per cashier and till, FIFO dispatch, cash badge processing speed','Customer approach opposite the native cashier slot, floor-height counter anchor and collision-checked wider fallback; failed linked checkout cleanup','Balanced local/world autonomy suspension during NPC shifts, critical-need breaks and automatic-hours dismissal after pending checkouts']
    manifest['implementation'] += ['Original local TS2 meshes and texture for five out-of-stock signs, registered as private TS3 objects','Immediate basket escrow and sign creation; shelf restock remains independent of payment','Exact containment slot or floor position/orientation; blocked locations never fall back to nearby positions','Sale-tool yellow tint, dark non-sale objects and translucent catalog-item previews','Business actions in inventory phone interactions shared by HUD and native Sim smartphone menu','Cashier social prevention, incoming-social filtering, needs breaks retaining workplace access and automatic return','Persisted pending cleanup: catalog wholesale refund or original crafted goods returned to owner inventory']
    manifest['implementation'] += ['Original TS2 Open/Closed Sign of War and Commerce: original wall geometry, CRES transforms and two unmodified state textures; private catalog object for 20 simoleons','Routed owner-family/qualified-manager sign controls: open/close, summon employees, send staff home; independent public and staff states','All signs on a business lot synchronize on state changes and load; closed business clears tracked customer visits and unpaid baskets','Between-shift rest reconstructed from original wage percentage/modifier tables, using TS3 mood, mod fair wages and world clock']
    manifest['not_completed'] += ['Open/closed sign in-game placement, pathfinding, model switch and save/load validation','Original TS2 sign-flipping skeletal animation; currently a native TS3 object gesture','Exact equivalence of the TS2 employee-state input used by rest eligibility to TS3 mood; local bytecode math reconstructed, cross-engine input adapted']
    manifest['fixes_0_7_1']=['Runtime model switch uses MODL while OBJK instantiation retains VPXY','Atlas UV precision overshoot does not double the scale beyond 1/32767','Native min-Z wall-edge flags and a rigid wall transform attach the original mounting bracket at z=-0.495; existing signs should be replaced in Buy mode']
    manifest['not_completed'] += ['Runtime appearance/anchoring of the five newly converted sign variants and exact-position tests in the user world','Dynamic shadows of the converted signs; original TS2 shadow quads are not rendered','Exact TS2 throw/impatience animations and abandoned-bag expiry; native TS3 carry/put-down/pick-up animations need in-game checks','Crafted-product translucent previews when a safe visual template is unavailable; original Buy-mode catalog/wholesale integration']
    manifest['fixes_0_8_0']=['Customer/staff portraits explicitly invalidate after image replacement; failed loads retry; duplicate IDs suppressed','Actual native wall FTPT replaces floor-donor footprint; wall restock mesh rigidly rotates to native min-Z wall plane','Direct employee management pie actions and per-employee uniforms selected from existing TS3 outfits','Packaged sphere UI art, satisfaction colors, projected screen-to-window coordinates and shift visibility cleanup']
    manifest['customer_reconstruction_0_9_0']=['Original EP9 interest, advertisement, loyalty-by-profit, hidden shopping motive and diminishing-return tables','Original consideration-history upgrade algorithm, including Lua list-removal behavior; TS3 catalog families supply tier inputs','Physical private bags in three price grades; abandoned escrow, animated native put-down and employee cleanup','Per-register physical FIFO queue, successive patience penalties and blocked-register retries','Original environment and loyalty decay share one persisted sixty-minute lockout','Reporter notes accumulate per finished activity, native physical award uses persisted delivery retry','Original window product selection and 75/65 branches; native exterior-window routing for idle open-world passers-by','Paid retail customers can keep shopping with a fresh receipt while preserving their shopping motive and history','Save recovery prevents duplicate situation roles and retains original unpaid merchandise references']
    manifest['fixes_0_9_1']=['Native SimCarryingObjectPosture subclass retains carrying-object commodity across business interactions and prevents automatic cleanup drops','Deferred parent/unparent hooks select Carry/Pile models without changing escrow ownership; dropped visit bag is picked up with a real native route','Balanced local autonomy hold while an NPC basket or reserved checkout is active; ordinary incoming socials and distractions filtered, emergencies and player commands preserved','One continuous physical FIFO wait interaction updates position when customers ahead finish, and releases for checkout, abandonment, deletion or world change','Converted donor DropShadow groups disabled and ShadowCaster flag removed; runtime baked drop shadows disabled on signs and bags','SACS drop animation failure falls back to a recoverable abandoned pile; exit errors do not prevent merchandise recovery']
    manifest['fixes_0_9_2']=['Wall signs clone native PaintingHomeSweetHome catalog and proxy, preserving painting footprint, rig and slots; packed rear planes match the native proxy in both LODs','Same physical shopping bag retained through checkout routing, animation and processing; settlement removes it only on successful completion','BusinessSocialReceiver keeps both native conversation halves inside the business duty filters; Browse and WaitForHelp yield without changing product interest','Five-minute conversation timer begins after native synchronization; controlled seller receives acceptance, rejection or failure feedback']
    manifest['fixes_0_9_3']=['Native CarryTrash custom carry contract selects hanging-bag hand pose rather than palm-up CarryGeneric','Permanent bag removal requests Exit, clears carry graph and unlinks matching posture even under a native social; employee cleanup uses the same path','Merchandise no longer requires personal ItemComp; decorations on surfaces, empty tables, doors, windows and household electronics allowed; native family-inventory transfer remains validated before charging','Unique objects are not cloned; unsupported clone falls back to one-off sale; native pre-leaving spatial hook runs before putting merchandise into escrow']
    manifest['animations']=animation
    manifest['fixes_0_9_4']=['Original static TS2 shopping-bag pose retargeted to native TS3 adult rig; private CLIP and right-arm mask with original carry transitions retained','Original accessory and hand-grip transforms applied to Carry mesh only; Pile model retained unchanged','Decoder, analytic limb IK, independent packed CLIP reader and three full-body non-production prototypes; time-varying interpolation and paired targets remain unverified']
    manifest['fixes_0_9_5']=['Guard native null-precondition posture transitions: CustomIdle and FollowParent no longer enter the null-unsafe generic posture scorer','Restore native right-arm IK targets, all ten export weights, elbow pole and complete right-arm mask; original TS2 finger pose retained','Separate original adult and child carry CLIPs with native age resolution; normal CAS BOND hand/thigh offsets included in calibration']
    manifest['fixes_0_9_6']=['Replace both native CarryTrash object carry nodes with private adult/child prop clips; actual donor rig transformBone retains bind pose instead of native 104.86-degree trash-bag rotation','Retain 0.9.5 body pose, fingers, IK controllers, mask and calibrated bag geometry; regression exercises object animation tracks as well as Sim and mesh transforms']
    manifest['trade_objects']=trade_objects;manifest['trade_animations']=trade_animations
    manifest['fixes_0_10_0']=['Explicit ownership/reset/disposal of shopping bag carry drivers, including lost/replaced native references, direct deletion and reset errors','Stop payment animation before settled bag removal; cleanup cannot restore a destroyed bag posture','Original TS2 cash register visible mesh, drawer bone, textures and hierarchy converted to private TS3 resources; counter routing retained','Original low/high adult/child checkout phases, per-item processing, cash hand events, animated drawer; exact sounds, facial morphs and runtime timing remain unverified','Original generic clipboard/pen restock sequence with original accessory meshes, animated pages, hand events and cleanup','Temporary payment/restock props removed on world recovery; no transaction commits when required animation events are missing']
    manifest['register_catalog']['native_model_reused']=False
    manifest['fixes_0_10_1']=['Per-actor SACS entry and explicit state requests for both Sims, register and temporary accessories, with one final yielding request','Bilateral synchronized explicit Jazz states and directed phase transitions prevent unilateral actor omissions and restart jumps','Register yaw corrected consistently in weighted geometry, rig, inverse binds and drawer clips','TXTR/LIFO dimensions, compression and complete original mip chains decoded; clipboard corrected to 128x128 DXT3','Original clipboard surface and untextured metal subsets retained separately instead of applying the paper atlas to hardware','Register runtime baked drop shadow disabled; donor shadow draw groups remain empty','World-shutdown carry cleanup avoids yielding into stopped SACS while still resetting and disposing its owned driver']
    manifest['fixes_0_10_2']=['Original TS2 hand controllers reparented to model space with bind transforms retained; Rotation2 wrist orientation and ContactIk positional influence read explicitly; 76 trade clips regenerated from the corrected conversion','Native LitterBox/EnhanceFood protocol: props bound with SetActor, state requests issued for Sims; only two-Sim checkout uses synchronized states','Object play nodes marked BaseClipIsObjectOnly; finite phases cannot be interrupted by loop requests; directed phase transitions and original transaction event gates retained','Register uses a bounded four-by-two atlas preserving original texels and UV interpolation, complete mip chain, original diffuse/specular coefficients and private material identity','Checkout failure schedules native carry recovery outside the CLR finally handler to prevent the observed endfinally ExecutionEngineException','All six approved 0.9.6 carry resources retained byte for byte; corrected register movement does not replace the calibrated bag attachment']
    manifest['superseded_in_0_10_2']=['0.10.1 requested SACS states separately for temporary prop actors and treated one-Sim restock as synchronized; replaced after native graph comparison and missing end-event logs']
    manifest['fixes_0_10_3']=['Register, cash, clipboard and pen OBJK now include native Animation and Sacs engine components in native initialization order; previous static donors could not evaluate their object tracks','Every converted object rig bone enables native translation/rotation flags 0x23 and uses a valid self counterpart, matching non-mirrored native animated objects','Readback composes packed accessory curves and CAS hand-slot BOND offsets against original TS2 grips; no accessory transform or body animation was changed speculatively','Payment and restock execute their existing Exit/Stop states before disposing the handle; interrupted item processing follows the same exit path','Both directions of the failed checkout link are released and only the owning native synchronization target is cleared; unpaid reservation and goods stay available for a fresh attempt','Failure traces now record item index, both Sims exit reasons and received money events, including processing aborts that previously returned silently','All 32 improved body clips, six approved carry resources and four textures match the previously delivered resources byte for byte']
    manifest['fixes_0_10_4']=['Checkout waits for original cash callbacks and native completion of both actors before Exit, retaining unpaid baskets on timeout or cancellation', 'Customer routes to original 1.530m pair separation rather than a broad radial cone; physical queue head uses the same placement', 'Register model origin calibrated to original cashier slot relative to native counter slots, preserving drawer tracks and approved textures', 'Failure traces identify customer, cashier, graph, phase and both completion notifications']
    manifest['fixes_0_10_5']=['One global SACS request per checkout phase starts the synchronized customer/cashier/register/cash graph together, matching native SocialInteractionA', 'Accept native combined AnimationDone id 0x42207261 after all four real cash events; replaces the incorrect 0.10.4 separate x/y completion barrier observed for Esther and Jack', 'Drain previous loop events before arming Money; cancellation, missing events and timeout retain unpaid goods and forbid settlement', 'Independent literal log-event regression, native extracted RequestState contract and full transaction/retry checks; final readback requires every non-script resource to match the verified 0.10.4 package']
    manifest['superseded_in_0_10_5']=['0.10.4 incorrectly required separate customer/cashier completion hashes even when native SACS reported combined completion 0x42207261']
    manifest['fixes_0_10_6']=['Successful native blocking RequestState Money return is the completion authority; independent cash callbacks no longer have to precede the SACS AnimationDone callback', 'Full checkout entry, synchronized receiver, transaction and exit audit against native BuyWithRegister; normal and synchronous event channels tested with extracted RequestState and EventQueue code', 'Captured 0.10.5 late-money-callback regression must fail the previous latch and pass the candidate; cancellation, missing callbacks, native idle and retry remain guarded', 'Chronological failure diagnostics distinguish native request return from cash callback delivery; successful settlement is recorded after real Market.Sell only']
    manifest['superseded_in_0_10_6']=['0.10.5 still discarded native completion when the cash callbacks had not yet all arrived; its previous test doubles enforced that incorrect ordering']
    manifest['diagnostic_0_11_1']={'command':'ofbtest start 3 | status | stop','execution':'Opt-in observer of real TS3 purchases; no synthetic game actors or transactions','runtime_pass':False,'confirmed_previous_failures':['Christopher Jolina-Steel: NullReferenceException in CheckoutScene constructor','Victoria Andrews: cashier failed to reach native Routed'],'changes':['Permit only the authenticated checkout partner through native pre-sync socialization protection','Validate native JAZZ existence and nullable SACS acquisition before actor binding','Record every scene initialization checkpoint, native sync, phases, commits and cleanup','Require exact funds deltas, original merchandise transfer, one commit and complete linked/carry cleanup for a runtime PASS','Contain observer exceptions and mark its result inconclusive'],'assets':'All 433 non-assembly resources must equal 0.11.0 byte for byte','limitation':'The exact constructor null reference and successful payment in the TS3 engine remain to be demonstrated.'}
    manifest['fixes_0_11_0']=['Replace Checkout and its payment session from scratch with separate native customer/clerk SocialInteraction halves and an authenticated runtime cycle', 'Use native AnimateJoinSims per-actor x nonyield/y yield requests for every finite shared phase; remove independent item timers, looping checkout states and custom completion polling', 'All models, textures and CLIPs preserved; only four private checkout Jazz resources and the script change', 'Preflight and atomic settlement report explicit funds, ownership, receipt, escrow and inventory failure reasons', 'Native family inventory fallback if personal transfer fails; roll back all merchandise/funds on real transfer failure', 'Cashier/till reservation remains held through settlement, carry removal and linked exit; old cycle cannot clean newer receipt', 'Every cancellation/reset wakes the linked half; native waits are outside CLR finally blocks; cleanup remains nonyielding', 'Failed sale retries are bounded and rejected baskets use the existing abandonment/recovery flow instead of replaying payment indefinitely']
    manifest['superseded_in_0_11_0']=['Real 0.10.6 traces show global requests plus looping item timers did not synchronize actors; prior offline fixtures did not model CPP scheduling', 'Completed cash events do not prove settlement succeeded: Jared produced two explicit Market.Sell refusals whose exact guard was not logged; the new candidate provides named preflight/commit reasons']
    manifest['shared_graph_verification']=shared_graph_report
    manifest['register_catalog']['model_provenance']='Original local TS2 register; converted weighted rig, native TS3 counter placement and routing'
    manifest['not_completed']+=trade_animations['not_ported']+[trade_animations['tangent_interpretation'],'Original WeightIk rotation influence is retained from the previous conversion; its exact relation to ContactIk remains unverified','Runtime certification of checkout/restock contacts, timing, cancellation and load recovery; original badge animation-selection equivalence and object-specific restock overrides']
    (out/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
    (out/'comprobaciones.json').write_text(json.dumps(reports,ensure_ascii=False,indent=2),encoding='utf8')
    for document in (BASE/'docs').glob('*.md'):(out/document.name).write_bytes(document.read_bytes())
    previews=BASE/'build/ui_previews_0.4.1';preview_out=out/'Vistas_previas';preview_out.mkdir(exist_ok=True)
    for preview in previews.glob('*.png'):(preview_out/preview.name).write_bytes(preview.read_bytes())
    sign_preview=BASE/'build/open_closed_preview.png'
    if sign_preview.exists():(preview_out/'Letrero_abierto_cerrado.png').write_bytes(sign_preview.read_bytes())
    trade_preview=BASE/'build/trade_assets_preview.png'
    if trade_preview.exists():(preview_out/'Caja_y_portapapeles.png').write_bytes(trade_preview.read_bytes())
    motion_preview=BASE/'build/trade_motion_preview.png'
    if motion_preview.exists():(preview_out/'Movimiento_caja_y_reposicion.png').write_bytes(motion_preview.read_bytes())
    font_report=BASE/'build/font_outline_report.json'
    if font_report.exists():(out/'verificacion_contornos_fuente.json').write_bytes(font_report.read_bytes())
    for source,target in [('wall_signs_report.json','verificacion_paredes.json'),('customer_assets_report.json','verificacion_bolsas.json'),('converted_shadows_report.json','verificacion_sombras.json'),('compile_manifest.json','compilacion.json'),('verification_stamp.json','verificacion_compilacion_y_pruebas.json')]:
        path=BASE/'build'/source
        if path.exists():(out/target).write_bytes(path.read_bytes())
    preview=BASE/'build/customer_bags_preview.png'
    if preview.exists():(preview_out/'Bolsas_y_compras_abandonadas.png').write_bytes(preview.read_bytes())
    animation_report=BASE/'build/animation_test_report.json'
    if animation_report.exists():(out/'verificacion_animaciones.json').write_bytes(animation_report.read_bytes())
    (out/'verificacion_caja_y_reposicion.json').write_bytes((BASE/'build/trade_port_report.json').read_bytes())
    (out/'verificacion_regresion_comercio.json').write_bytes((BASE/'build/trade_regression_report.json').read_bytes())
    (out/'verificacion_anclajes_accesorios.json').write_bytes((BASE/'build/trade_prop_contacts_report.json').read_bytes())
    (out/'verificacion_posicion_caja.json').write_bytes((BASE/'build/register_placement_report.json').read_bytes())
    (out/'verificacion_grafo_compartido.json').write_bytes((BASE/'build/shared_graph_report.json').read_bytes())
    integration_path=BASE/'build/checkout_rebuild_report.json'
    integration_report=json.loads(integration_path.read_text())
    for source,digest in integration_report['source_sha256'].items():
        if hashlib.sha256((BASE/source).read_bytes()).hexdigest()!=digest:raise ValueError('Checkout source changed after native-source audit: '+source)
    if hashlib.sha256(Path(integration_report['native_source']).read_bytes()).hexdigest()!=integration_report['native_sha256']:raise ValueError('Native source changed after checkout audit')
    if hashlib.sha256(Path(integration_report['native_queue_source']).read_bytes()).hexdigest()!=integration_report['native_queue_sha256']:raise ValueError('Native queue source changed after checkout audit')
    (out/'verificacion_reconstruccion_checkout.json').write_bytes(integration_path.read_bytes())
    (out/'verificacion_metas_manos.json').write_bytes((BASE/'build/hand_goal_space_report.json').read_bytes())
    animation_audit=BASE/'research/animations/business_decode_audit.json'
    if animation_audit.exists():(out/'verificacion_lectura_animaciones.json').write_bytes(animation_audit.read_bytes())
    animation_preview=BASE/'build/animation_previews/Bolsa_TS2_TS3.png'
    if animation_preview.exists():(preview_out/'Bolsa_TS2_TS3.png').write_bytes(animation_preview.read_bytes())
    with zipfile.ZipFile(out/'Codigo_fuente_y_herramientas.zip','w',zipfile.ZIP_DEFLATED)as archive:
        for folder in ('src','tests','tools','docs','assets','automation'):
            for p in sorted((BASE/folder).rglob('*')):
                allowed=(p.suffix.lower()in ('.cs','.py','.md','.xml','.tsv','.json')and '__pycache__'not in p.parts and 'ilspy'not in p.parts)or p==BASE/'assets/EmployeeSphere.png'
                if p.is_file()and allowed:archive.write(p,p.relative_to(BASE))
        for file in ('compile.py','package_mod.py'):archive.write(BASE/file,file)
        for p in (BASE/'research/animations/vendor').rglob('*'):
            if p.is_file() and (p.suffix=='.py' or p.name=='LICENSE'):archive.write(p,p.relative_to(BASE))
        jazz_source=BASE/'research/customer_audit/JazzResource.cs'
        archive.write(jazz_source,jazz_source.relative_to(BASE))
    print(json.dumps({'package':str(package),'sha256':manifest['sha256'],'resources':len(resources),'offline_assertions':assertions},indent=2))

if __name__=='__main__':main()
