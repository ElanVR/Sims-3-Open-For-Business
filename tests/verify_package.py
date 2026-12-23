"""Independent, read-only decoding of the release; does not import its writer."""
from pathlib import Path
import struct,hashlib,json,sys,zipfile,xml.etree.ElementTree as ET,io
from PIL import Image

checks=0
def check(value,label):
    global checks
    if not value:raise AssertionError(label)
    checks+=1

def read(path):
    data=path.read_bytes();check(len(data)>=96,'full DBPF header');check(data[:4]==b'DBPF','DBPF magic')
    check(struct.unpack_from('<II',data,4)==(2,0),'DBPF version')
    count=struct.unpack_from('<I',data,36)[0];length=struct.unpack_from('<I',data,44)[0];position=struct.unpack_from('<I',data,64)[0]
    check(struct.unpack_from('<I',data,60)[0]==3,'index version');check(position+length==len(data),'index bounds');check(length==4+count*32,'index length');check(struct.unpack_from('<I',data,position)[0]==0,'unshared index')
    resources={};intervals=[]
    for n in range(count):
        typ,group,hi,lo,offset,packed,memory,flags=struct.unpack_from('<8I',data,position+4+32*n);size=packed&0x7fffffff;tgi=(typ,group,(hi<<32)|lo)
        check(tgi not in resources,'unique TGI');check(packed&0x80000000,'size high bit');check(size==memory,'uncompressed memory size');check(flags==0x10000,'native uncompressed flags');check(96<=offset<position and offset+size<=position,'resource bounds')
        intervals.append((offset,offset+size));resources[tgi]=data[offset:offset+size]
    intervals.sort();check(all(a[1]<=b[0]for a,b in zip(intervals,intervals[1:])),'nonoverlapping resources')
    return data,resources

def main():
    out=Path(sys.argv[1]).resolve();manifest=json.loads((out/'manifest.json').read_text(encoding='utf8'));data,resources=read(out/manifest['package'])
    base=Path(__file__).resolve().parents[1];images=base/'local_ts2_ui/converted';image_manifest=json.loads((images/'resources.json').read_text());fonts=base/'local_ts2_ui/font';font_manifest=json.loads((fonts/'resources.json').read_text())
    signs=manifest['restock_signs'];open_sign=manifest['open_closed_sign'];sign_keys={(e['type'],e['group'],e['instance']):e for e in signs['resources']+open_sign['resources']}
    check(hashlib.sha256(data).hexdigest()==manifest['sha256'],'package manifest digest');check(len(resources)==22+len(image_manifest)+len(sign_keys)+3,'expected code/UI/register and converted sign resources')
    types=[t[0]for t in resources];check(sorted(types)==sorted([0x073faa07,0x0333406c,0x220557da,0x220557da,0x220557da,0x0166038c,0x319e4f1d,0x02dc343f,0xf3a38370,0xf3a38370,0xf3a38370]+[0x025c95b6]*5+[0x2f7d0004]*(len(image_manifest)+1)+[0x062e9ee0]+[0x025c90a6]*7+[e['type']for e in signs['resources']+open_sign['resources']]),'only expected resource types')
    for (typ,group,instance),payload in resources.items():
        check(group==0 or (typ,group,instance)in sign_keys,'authored group or private converted model group')
        if (typ,group,instance)in sign_keys:
            entry=sign_keys[(typ,group,instance)];check(hashlib.sha256(payload).hexdigest()==entry['sha256'],'packaged sign matches verified conversion');continue
        if typ==0x073faa07:
            check(payload[0]==1 and struct.unpack_from('<I',payload,1)[0]==0x2bc4f79f,'S3SA header');blocks=struct.unpack_from('<H',payload,69)[0];start=71+blocks*8
            check(len(payload)==start+blocks*512,'S3SA block bounds');dll=payload[start:];check(dll[:2]==b'MZ','managed PE payload')
            local=Path(__file__).resolve().parents[1]/'build/Elanvr_OpenForBusiness.dll'
            if local.exists():expected=local.read_bytes();check(dll[:len(expected)]==expected and not any(dll[len(expected):]),'only compiled authored DLL and zero padding');check(hashlib.sha256(expected).hexdigest()==manifest['assembly_sha256'],'assembly digest')
        elif typ==0x0333406c:
            root=ET.fromstring(payload);check(root.find('./Current_Tuning/kInstantiator').get('value')=='True','startup tuning XML')
        elif typ==0x220557da:
            check(payload[:4]==b'STBL' and payload[4]==2,'STBL version');count=struct.unpack_from('<I',payload,7)[0];check(count==8,'two headings and six catalog strings');cursor=17;seen=set();values=[]
            for _ in range(count):
                key,length=struct.unpack_from('<QI',payload,cursor);cursor+=12;check(key not in seen,'unique string key');seen.add(key);end=cursor+length*2;check(end<=len(payload),'string bounds');values.append(payload[cursor:end].decode('utf-16-le'));cursor=end
            check(cursor==len(payload),'complete STBL');check({'Nombre','Estado y detalles','Caja registradora — Abren Negocios'}.issubset(set(values)),'Spanish headers and unique catalog name');check(any('encimera' in s for s in values),'catalog placement instructions')
            reg=manifest['exclusive_register'];check(reg['keys']['Name'] in seen and reg['keys']['Description'] in seen,'catalog GUIDs resolve strings in every locale')
        elif typ in (0x319e4f1d,0x02dc343f):
            kind='OBJD' if typ==0x319e4f1d else 'OBJK';reg=manifest['exclusive_register'];check(instance==reg['keys'][kind],'isolated clone key');check(payload==(base/'local_ts3_register'/('BusinessRegister.'+kind.lower())).read_bytes(),'packaged object matches verified clone');check((typ,group,instance)!=tuple(reg['source_objd']),'native OBJD not overridden')
        elif typ==0xf3a38370:
            version,count=struct.unpack_from('<II',payload);check(version==1 and len(payload)==8+count*16,'private NGMP bounds');allowed={manifest['exclusive_register']['keys']['OBJD'],open_sign['keys']['OBJD']}|{o['keys']['OBJD']for o in signs['objects']};check(count in (1,5),'register or sign factories');
            for n in range(count):
                name_hash,product=struct.unpack_from('<QQ',payload,8+n*16);check((0x319e4f1d,0,product)in resources and product in allowed,'product map resolves private object')
        elif typ==0x025c95b6:
            root=ET.fromstring(payload);ids=[int(p.get('value'),0)for p in root.findall(".//prop[@name='ControlID']")];check(len(ids)==len(set(ids)),'unique UI control IDs');check(all(0xD0FB1000<=i<0xD0FB2000 for i in ids),'isolated authored UI IDs');check(root.find('./object').get('cls')in('Window','Dialog'),'native window or modal dialog')
            for children in root.findall(".//prop[@name='Children']"):check(int(children.get('count'))==len(children),'correct nested child count')
            # LAYO native draw order is front-to-back: backgrounds must be last.
            def cid(obj):return int(obj.find("prop[@name='ControlID']").get('value'),0)-0xD0FB1000
            groups=root.findall('.//object')
            for parent in groups:
                children=parent.find("prop[@name='Children']")
                if children is None:continue
                child_ids=[cid(ch)for ch in children]
                if cid(parent)==0:
                    check(child_ids.index(10)<child_ids.index(7)<child_ids.index(0x900),'tracker icons in front of puck and panes')
                    check(child_ids.index(4)<child_ids.index(7),'tracker label in front of puck')
                if 0x900<=cid(parent)<=0x904:
                    check(child_ids[-1]==0xA00+cid(parent)-0x900,'pane background behind all content')
                if cid(parent)==0x100:check(child_ids[-1]==0x101,'perk background behind controls')
                if cid(parent)==0x500:
                    check(child_ids.index(0x501)<child_ids.index(0x5F0),'modal accept button in front of background')
                    check(child_ids.index(0x508)<child_ids.index(0x5F0),'modal title in front of background')
            for element in root.iter():
                key=element.get('key','')
                if not key:continue
                t,g,i=(int(k,16)for k in key.split(':'));check((t,g,i)in resources,'every image including employee marker exists in package')
            outer=list(map(float,root.find("./object/prop[@name='Area']").get('value').split(',')))
            for obj in root.findall('.//object'):
                if obj.find("prop[@name='ControlID']")is None:continue
                rect=list(map(float,obj.find("prop[@name='Area']").get('value').split(',')));check(0<=rect[0]<rect[2]<=outer[2]and 0<=rect[1]<rect[3]<=outer[3],'UI control inside layout bounds')
        elif typ==0x2f7d0004:
            if instance==0xd04d5c83bfa3cd2a:
                check(payload==(base/'assets/EmployeeSphere.png').read_bytes(),'employee sphere bundled');im=Image.open(io.BytesIO(payload));check(im.size==(64,64)and im.mode=='RGBA'and im.getextrema()[-1]==(0,255),'sphere alpha and dimensions');continue
            entry=image_manifest[f'{instance:016x}'];check(payload==(images/entry['file']).read_bytes(),'packaged PNG matches local extracted resource');im=Image.open(io.BytesIO(payload));check(im.format=='PNG' and im.mode=='RGBA' and list(im.size)==entry['size'],'native RGBA PNG dimensions');im.verify()
            im=Image.open(io.BytesIO(payload));check(not any(r==255 and g==0 and b==255 and a>0 for r,g,b,a in im.get_flattened_data()),'TS2 magenta chroma key is transparent')
        elif typ==0x062e9ee0:
            check(instance==font_manifest['font']['instance'],'isolated font instance');check(payload[:4]==b'OTTO','native OpenType CFF font');check(payload==(fonts/font_manifest['font']['file']).read_bytes(),'font conversion bytes preserved')
        elif typ==0x025c90a6:
            entry=next(c for c in font_manifest['css']if c['instance']==instance);check(payload==(fonts/entry['file']).read_bytes(),'font stylesheet bytes preserved');check(hashlib.sha256(payload[:entry['original_bytes']]).hexdigest()==entry['original_sha256'],'all existing TS3 font styles preserved verbatim');check(b'ElanvrTS2_GenHeader'in payload[entry['original_bytes']:],'isolated TS2 font styles appended')
        elif typ==0x0166038c:
            version,count=struct.unpack_from('<II',payload);check(version==1 and count==len({i for t,g,i in resources if t!=0x0166038c}),'NMAP header; model resource types share an instance');cursor=8
            for _ in range(count):
                key,length=struct.unpack_from('<QI',payload,cursor);cursor+=12;name=payload[cursor:cursor+length].decode('utf8');cursor+=length;check(name.startswith('Elanvr.OpenForBusiness.'),'authored resource name')
            check(cursor==len(payload),'complete NMAP')
    check({i>>56 for t,g,i in resources if t==0x220557da}=={0,0x13,0x14},'fallback and both Spanish locales')
    with zipfile.ZipFile(out/'Codigo_fuente_y_herramientas.zip')as archive:
        entries=archive.namelist();check(all(p=='assets/EmployeeSphere.png' or not p.lower().endswith(('.dll','.exe','.package','.jpg','.png','.dds'))for p in entries),'source archive has no EA binaries or art');check(all(not p.startswith('research/')and '__pycache__'not in p for p in entries),'no EA disassembly distributed');check('src/Transaction.cs'in entries and 'tools/dbpf.py'in entries,'source and reader dependencies included')
    check(not manifest['installed']and not manifest['in_game_tested'],'honest release state')
    report={'package_assertions':checks,'result':'passed','game_execution':False,'package_sha256':hashlib.sha256((out/manifest['package']).read_bytes()).hexdigest()}
    (out/'verificacion_paquete.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report))

if __name__=='__main__':main()
