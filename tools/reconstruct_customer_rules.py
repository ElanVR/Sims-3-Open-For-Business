"""Extract original numeric tuning and annotate customer BHAV operands.

Runs only the side-effect-free Lua table declarations, not gameplay scripts.
"""
from pathlib import Path
import json,struct,re,sys
from ts2_reader import Package,BHAV,BCON,disassemble,constants,PRIMITIVES,name
BASE=Path(__file__).resolve().parents[1]
OUT=BASE/'research/customer_audit'

def declarations(f):
    regs={};env={};k=f['constants']
    def rk(v):return k[v-250] if v>=250 else regs[v]
    for n in f['instructions']:
        a,b,c,op=n['A'],n['B'],n['C'],n['op']
        if op=='NEWTABLE':regs[a]={}
        elif op=='LOADK':regs[a]=n['constant']
        elif op=='SETGLOBAL':env[n['constant']]=regs[a]
        elif op=='GETGLOBAL':regs[a]=env[n['constant']]
        elif op=='GETTABLE':regs[a]=regs[b][rk(c)]
        elif op=='SETTABLE':regs[a][rk(b)]=rk(c)
        elif op=='SETLIST':
            # Lua 5.0 stores the final zero-based array index in Bx.
            last=n['Bx'];count=(last%32)+1;start=last-count+2
            for ix in range(count):regs[a][start+ix]=regs[a+1+ix]
        elif op=='RETURN':break
        else:raise ValueError('Unexpected instruction in data-only declaration: '+op)
    def normalize(x):
        if not isinstance(x,dict):return x
        if set(x)==set(range(1,len(x)+1)):return [normalize(x[n])for n in range(1,len(x)+1)]
        return {str(k):normalize(v)for k,v in x.items()}
    return normalize(env)

def strings(raw):
    if len(raw)<68:return []
    fmt,count=struct.unpack_from('<HH',raw,64)
    if fmt!=0xFFFD:return []
    pos=68;result=[]
    for _ in range(count):
        lang=raw[pos];pos+=1
        end=raw.index(0,pos);s=raw[pos:end].decode('utf8',errors='replace');pos=end+1
        end=raw.index(0,pos);desc=raw[pos:end].decode('utf8',errors='replace');pos=end+1
        if lang==1:result.append(s)
    return result

def main():
    lua=json.loads((BASE/'research/ts2/EP9_Lua_disassembly.json').read_text(encoding='utf8'))
    tables={}
    for label in ['CustomerInterestTuning','Shop2Tuning']:
        tables.update(declarations(next(x['function']for x in lua if x['name']==label)))
    (OUT/'original_customer_tuning.json').write_text(json.dumps(tables,indent=2),encoding='utf8')
    cs=['// Numeric tuning extracted from local EP9 Lua; regenerate with reconstruct_customer_rules.py.',
        'namespace Elanvr.OpenForBusiness { public static class OriginalCustomerTuning {']
    for label,value in tables.items():
        if label.startswith('gShops') and isinstance(value,list) and all(isinstance(v,(float,int))for v in value):
            cs.append('public static readonly double[] '+label[6:]+'={'+','.join(format(v,'.17g')+'d'for v in value)+'};')
        elif label.startswith('gShops')and isinstance(value,(float,int)):
            cs.append('public const double '+label[6:]+'='+format(value,'.17g')+'d;')
    shop=tables['Shop2Tuning']
    for label in ['ProfitPercentages','ShoppingMotiveTuningOnPurchase','ShoppingMotiveTuningOnDecision']:
        cs.append('public static readonly double[] '+('MotiveProfitPercentages'if label=='ProfitPercentages'else label)+'={'+','.join(format(v,'.17g')+'d'for v in shop[label])+'};')
    for label,values in shop['averageMotiveScoreTuning'].items():
        cs.append('public static readonly double[] '+label+'={'+','.join(format(v,'.17g')+'d'for v in values)+'};')
    cs.append('}}')
    (BASE/'src/OriginalCustomerTuning.cs').write_text('\n'.join(cs)+'\n',encoding='utf8')
    path=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection/EP9/TSData/Res/Objects/objects.package')
    p=Package(path);strs={};bcons={};names={};semiglobals={}
    for e in p.entries:
        if e[0]==BCON:bcons[e[1],e[2]]=constants(p.read(e))
        if e[0]==BHAV:names[e[1],e[2]]=name(p.read(e))
        if e[0]==0x53545223 and (e[1]in[0x7F4A60B2,0x7F028F29,0x7FDE81DC,0x7FD90EDB,0x7F8FA832,0x7FE59FD0,0x7FD46CD0]):strs[e[1],e[2]]=strings(p.read(e))
    (OUT/'customer_string_tables.json').write_text(json.dumps({f'{g:08X}:{i:X}':s for(g,i),s in strs.items()},indent=2),encoding='utf8')
    records=json.loads((OUT/'EP9_customers.json').read_text(encoding='utf8'));lines=[]
    ops={0:'>',1:'<',2:'==',3:'+=',4:'-=',5:':=',6:'*=',7:'/=',8:'flag?',9:'setFlag',10:'clearFlag',11:'++ <',12:'%=',13:'&=',14:'>=',15:'<=',16:'!=',17:'-- >',18:'|=',19:'^=',20:'abs'}
    scopes={0:'Attribute',1:'SO.Attribute',2:'SemiAttribute',3:'My',4:'SO',6:'Global',7:'Literal',8:'Temp',9:'Param',10:'StackID',14:'Motive',15:'SO.Motive',18:'Person',19:'SO.Person',21:'Definition',25:'Local',26:'Const',32:'Neighbor.Person',41:'ArrayIndex',43:'ArrayData',46:'Array[Temp]'}
    def operand(scope,value,group):
        if scope==7:return str(struct.unpack('<h',struct.pack('<H',value))[0])
        if scope==26:
            # Standard + extended OFB globals; others stay explicitly unresolved.
            if value<0x2000:cg,ci=group,0x1000+(value>>7)
            elif value<0x4000:cg,ci=group,0x2000+((value-0x2000)>>7)
            elif value<0x6000:cg,ci=0x7FD46CD0,0x100+((value-0x4000)>>7)
            elif value>=0xC000:cg,ci=0x7FD46CD0,0x140+((value-0xC000)>>7)
            else:return f'ConstEncoded[{value:04X}]'
            ix=value&127;con=bcons.get((cg,ci));v=con['values'][ix]if con and ix<len(con['values'])else '?'
            return f'Const({ci:04X}:{ix:02X}={v})'
        si={3:0x8D,4:0x8D,6:0x81,14:0x86,15:0x86,18:0xC8,19:0xC8,32:0xC8,21:0xCC}.get(scope)
        label=strs.get((0x7FE59FD0,si),[])if si else []
        suffix=':'+label[value]if value<len(label)else ''
        return f'{scopes.get(scope,hex(scope))}[{value:04X}{suffix}]'
    wanted={('7F4A60B2','1006'),('7F4A60B2','101C'),('7F028F29','1050'),('7F028F29','105C'),('7F028F29','105D'),('7F028F29','105E'),('7F028F29','1066'),('7FDE81DC','2007'),('7FD90EDB','2095'),('7FD90EDB','209B'),('7F8FA832','1001'),('7F8FA832','1004')}
    for r in records:
        if 'nodes'not in r or (r['group'],r['instance'])not in wanted:continue
        group=int(r['group'],16);lines+=['\n## '+r['group']+':'+r['instance']+' '+r['name']]
        for n in r['nodes']:
            op=n['opcode'];data=bytes.fromhex(n['operands']);extra=''
            if op==2:
                lhs,rhs=struct.unpack_from('<HH',data);extra=operand(data[6],lhs,group)+' '+ops.get(data[5],hex(data[5]))+' '+operand(data[7],rhs,group)
            elif op==0x7E:
                sid,index=struct.unpack_from('<HH',data);sg=0x7FD46CD0 if data[4]==0xF9 else group;s=strs.get((sg,sid),[]);extra=s[index-1]if 0<index<=len(s)else f'Lua STR {sg:X}:{sid:X}:{index}'
            else:extra=PRIMITIVES.get(op,names.get((group if op>=0x1000 else 0x7FD46CD0,op),'unresolved'))
            lines.append(f"{n['index']:03d} {op:04X} {extra} T:{n['true']} F:{n['false']}")
    (OUT/'decoded_customer_flows.txt').write_text('\n'.join(lines),encoding='utf8')
    print('Extracted',len(tables),'Lua tuning declarations; decoded',len(wanted),'customer flows')
    for k,v in tables.items():
        if k.startswith('gShops'):print(k,v)

if __name__=='__main__':main()
