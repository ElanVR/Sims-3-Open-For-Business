"""Read-only animation coverage evidence; does not compile/install/edit gameplay."""
from pathlib import Path
import hashlib,json,re,struct,sys
B=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(B/'tools'),str(B)]
from ts2_reader import Package,BHAV,name,disassemble
from reconstruct_customer_rules import strings
O=Path('D:/TS3_Modding_Build/OFB/animation_coverage_audit_0_33_8')

def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')

def main():
    release=load(B/'.project/current_release.json');compiled=load(B/'build/compile_manifest.json')
    assert release['version']=='0.33.8' and compiled['version']=='0.33.8.0'
    source_hashes={p:sha(B/p) for p in compiled['sources']}
    assert source_hashes==compiled['sources']
    package=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP3/TSData/Res/Objects/objects.package')
    p=Package(package);entries={e[:3]:e for e in p.entries};groups={};guids={}
    for e in p.entries:
        groups.setdefault(e[1],[]).append(e)
        if e[0]==0x4f424a44:
            raw=p.read(e)
            if len(raw)>=96:guids[struct.unpack_from('<I',raw,92)[0]]=dict(group=e[1],name=name(raw))
    def group_evidence(group):
        animations=[];tables={};resources=[]
        for e in groups[group]:
            raw=p.read(e)
            if e[0]==BHAV:
                r=disassemble(raw)
                hits=[dict(node=n['index'],opcode=n['opcode'],operands=n['operands']) for n in r['nodes'] if n['opcode'] in (0x6a,0x6b)]
                if hits:animations.append(dict(instance=f'{e[2]:04X}',name=r['name'],nodes=hits))
            if e[0]==0x53545223 and e[2]in(0x81,0x82,0x83):
                tables[f'{e[2]:04X}']=[dict(index=i,text=s) for i,s in enumerate(strings(raw)) if s and s!='0']
            if e[0]in(BHAV,0x53545223,0x4f424a44):
                resources.append(dict(type=f'{e[0]:08X}',group=f'{group:08X}',instance=f'{e[2]:016X}',sha256=hashlib.sha256(raw).hexdigest(),name=name(raw)))
        return dict(group=f'{group:08X}',animate_calls=animations,animation_tables=tables,resources=resources,
                    table_note='Declared strings can contain unused template entries; AnimateSim/Overlay nodes are recorded separately.')
    commands=[(0x236b,'Asignar tareas','Assign'),(0x23eb,'Cancelar asignación','Unassign'),
        (0x2368,'Cambiar salario','Wage'),(0x23d8,'Tomarse un descanso','Break'),
        (0x2356,'Volver al trabajo','Resume'),(0x23a8,'Enviar a casa','Home'),
        (0x23d2,'Ascender a dirección','Promote'),(0x23d5,'Degradar dirección','Demote'),
        (0x2365,'¡A la calle!','Fire'),(0x23a1,'Elegir uniforme','Uniform'),
        (0x23a3,'Llevar ropa informal','RemoveUniform'),(0x23df,'Atención, tienda','MindStore')]
    employee=[]
    for ident,label,command in commands:
        raw=p.read(entries[BHAV,0x7f01ec29,ident]);r=disassemble(raw)
        creation=next(n for n in r['nodes'] if n['opcode']==0x2a)
        guid=int.from_bytes(bytes.fromhex(creation['operands'])[:4],'little');obj=guids[guid]
        scene=group_evidence(obj['group']);assert scene['animate_calls']
        employee.append(dict(label=label,mod_command=command,mod_status='immediate_no_paired_scene',
            person_bhav=f'7F01EC29:{ident:04X}',person_bhav_name=r['name'],
            launch_guid=f'{guid:08X}',object_name=obj['name'],original=scene))
    social_groups={0x7f862133:'Venta básica',0x7fafbcc0:'Venta agresiva',0x7f582072:'Ofrecer descuento',
        0x7fc25194:'Deslumbrar',0x7f9d77cb:'Manipular',0x7ff1df47:'¿Puedo ayudarle?',0x7f53eac7:'Mostrar producto',
        0x7f182a34:'Animar',0x7fcecbbd:'Discurso motivacional',0x7f182a83:'Red / Red de poder',
        0x7f629eaa:'Transmitir conocimientos',0x7fd1a4b4:'Peticiones de influencia'}
    socials=[]
    for group,label in social_groups.items():
        scene=group_evidence(group);assert scene['animate_calls']
        socials.append(dict(label=label,mod_status='native_TS3_Chat_not_unanimated',original=scene))
    extras={f'{g:08X}':group_evidence(g) for g in (0x7f441294,0x7fb06133,0x7fa27af4,0x7f4a60b2,0x7fbbd0fd)}
    # Record actual source lines instead of treating every ImmediateInteraction
    # as missing animation: some immediate menus queue animated native actions.
    selected=['modules/shared/employees/EmployeeManagement.cs','modules/shared/employees/BusinessManagers.cs',
        'modules/shared/socials/BusinessSocial.cs','modules/shared/perks/BusinessPerkLesson.cs',
        'modules/shared/perks/BusinessInfluence.cs','modules/shared/perks/BusinessPerkInteractions.cs',
        'modules/core/interactions/Interactions.cs','modules/core/interactions/OpenOwnedBusiness.cs',
        'modules/core/business/BusinessSession.cs',
        'modules/retail/logic/displays/FixtureMotion.cs','modules/core/business/Market.cs',
        'modules/clothing/logic/ClothingSuggest.cs','modules/services/logic/SalonOffers.cs',
        'modules/shared/customers/CustomerBehaviour.cs','modules/shared/customers/CustomerWindowShopping.cs',
        'modules/pets/logic/PetShopInteraction.cs','modules/shared/objects/shopping_bag/scripts/CustomerBasket.cs',
        'ui/business_hud/scripts/BusinessUI.cs']
    references=[]
    for path in selected:
        text=(B/path).read_text(encoding='utf8')
        matches=[dict(line=i,text=s.strip()) for i,s in enumerate(text.splitlines(),1)
            if re.search(r'base\("Chat"|ImmediateInteraction<|protected override bool Run|PhoneAction\(|PushCallChat|Phone.Call|GetDialBehavior|Command\.|kind==null|ViewObjects|DoTimedLoop|LoopIdle|TakeForBasket|SwitchToOutfitWithoutSpin',s)]
        references.append(dict(file=path,sha256=sha(B/path),lines=matches))
    catalog=load(B/'research/animations/ts2_catalog.json')
    relevant_clips=[r for r in catalog if re.search('soc-(getFired|changeWage|quitJob|sell-|motivateSpeech|cheerUp)|a-buyObject-|a-browse-|a-needHelp-|a-closingTime-',r['name'],re.I)]
    dump(O/'audit.json',dict(version='0.33.8',kind='source_and_original_resource_audit',
        native_game_executed=False,installed_package_sha256=release['sha256'],sources=source_hashes,
        original_package=str(package),original_package_sha256=sha(package),employee_commands=employee,
        animated_substitutions=socials,extra_original_groups=extras,source_references=references,
        original_animation_catalog_matches=relevant_clips,
        limits=['Static wiring audit, not an observation of missing or broken render at runtime.',
                'Native TS3 chat/calls/crafting/cleanup are animated; substitutions are not total absence.',
                'Unused template animation strings alone are not proof of a played animation.']))
    assert {q:sha(B/q) for q in compiled['sources']}==source_hashes
    assert load(B/'.project/current_release.json')['sha256']==release['sha256']
    print('Audit:12 immediate employee commands;12 animated Chat substitutions; original EP3 scene evidence;210 source hashes unchanged.')

if __name__=='__main__':main()
