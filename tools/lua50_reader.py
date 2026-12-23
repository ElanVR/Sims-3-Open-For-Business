"""Read-only Lua 5.0 chunk disassembler, independently authored.

Binary layout checked against the Lua project's lundump.c / lopcodes.h.
The bytecode is inspected; no game script is executed by this tool.
"""
import struct
OP_NAMES='MOVE LOADK LOADBOOL LOADNIL GETUPVAL GETGLOBAL GETTABLE SETGLOBAL SETUPVAL SETTABLE NEWTABLE SELF ADD SUB MUL DIV POW UNM NOT CONCAT JMP EQ LT LE TEST CALL TAILCALL RETURN FORLOOP TFORLOOP TFORPREP SETLIST SETLISTO CLOSE CLOSURE'.split()
class Reader:
    def __init__(self,data):
        self.data=data;self.pos=0
        if self.take(5)!=b'\x1bLua\x50':raise ValueError('Not Lua 5.0')
        sizes=self.take(9)
        if sizes!=bytes([1,4,4,4,6,8,9,9,8]):raise ValueError(f'Unsupported Lua layout {sizes.hex()}')
        self.number() # numeric representation test from the native header
    def take(self,n):
        if n<0 or self.pos+n>len(self.data):raise ValueError('Truncated Lua chunk')
        out=self.data[self.pos:self.pos+n];self.pos+=n;return out
    def count(self):
        n=struct.unpack('<I',self.take(4))[0]
        if n>len(self.data):raise ValueError('Invalid Lua count')
        return n
    def number(self):return struct.unpack('<d',self.take(8))[0]
    def string(self):
        n=self.count()
        if not n:return None
        b=self.take(n)
        if b[-1]!=0:raise ValueError('Lua string has no terminator')
        return b[:-1].decode('utf8',errors='replace')
    def function(self,parent=None,depth=0):
        if depth>100:raise ValueError('Excessive nesting')
        source=self.string()or parent;line=self.count();ups,args,vararg,stack=self.take(4)
        lines=[self.count()for _ in range(self.count())]
        locals_=[dict(name=self.string(),start=self.count(),end=self.count())for _ in range(self.count())]
        upnames=[self.string()for _ in range(self.count())]
        constants=[]
        for _ in range(self.count()):
            typ=self.take(1)[0]
            if typ==0:value=None
            elif typ==3:value=self.number()
            elif typ==4:value=self.string()
            else:raise ValueError(f'Unknown constant {typ}')
            constants.append(value)
        protos=[self.function(source,depth+1)for _ in range(self.count())]
        instructions=[]
        for pc in range(self.count()):
            word=struct.unpack('<I',self.take(4))[0];op=word&63;a=word>>24;b=(word>>15)&511;c=(word>>6)&511;bx=(word>>6)&262143
            if op>=len(OP_NAMES):raise ValueError(f'Unknown opcode {op}')
            row=dict(pc=pc,op=OP_NAMES[op],A=a,B=b,C=c,Bx=bx,sBx=bx-131071)
            if row['op'] in ('LOADK','GETGLOBAL','SETGLOBAL'):
                if bx>=len(constants):raise ValueError('Constant out of range')
                row['constant']=constants[bx]
            if row['op']in('JMP','FORLOOP','TFORPREP'):row['jump']=pc+1+row['sBx']
            instructions.append(row)
        return dict(source=source,line=line,upvalues=ups,args=args,vararg=vararg,stack=stack,lines=lines,locals=locals_,upnames=upnames,constants=constants,prototypes=protos,instructions=instructions)
    def read(self):
        result=self.function()
        if self.pos!=len(self.data):raise ValueError(f'Trailing bytes: {len(self.data)-self.pos}')
        return result
def listing(f,indent=''):
    lines=[indent+f"Function args={f['args']} stack={f['stack']} constants={len(f['constants'])}"]
    lines += [indent+f'K{i} = {value!r}'for i,value in enumerate(f['constants'])]
    for row in f['instructions']:
        op=row['op'];comment=repr(row['constant'])if'constant'in row else 'jump '+str(row['jump'])if'jump'in row else ''
        lines.append(indent+f"{row['pc']:04d} {op:12s} A={row['A']} B={row['B']} C={row['C']} Bx={row['Bx']} {comment}")
    for i,p in enumerate(f['prototypes']):lines.extend([indent+f'Prototype {i}']+listing(p,indent+'  '))
    return lines
