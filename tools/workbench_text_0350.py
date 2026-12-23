"""Strict original STR/TTAs/CTSS decoding, with legacy per-language codecs.

Unlike the broad historical search inventory, this selective decoder never
persists U+FFFD as a proposed translation. Original bytes and codec survive.
"""
import struct,hashlib
CODECS={13:'cp1251',15:'cp932',16:'cp1250',17:'gbk',18:'big5',19:'cp874',20:'cp949',26:'cp1250',28:'cp1250'}
def decode_table(raw):
 fmt,count=struct.unpack_from('<HH',raw,64);assert fmt==0xfffd;pos=68;rows={};proof=[]
 for ordinal in range(count):
  language=raw[pos];pos+=1;values=[]
  for field in['text','description']:
   end=raw.index(0,pos);data=raw[pos:end];pos=end+1
   try:text=data.decode('utf8');codec='utf8'
   except UnicodeDecodeError:codec=CODECS.get(language,'cp1252');text=data.decode(codec)
   assert '\ufffd'not in text;values.append(text);proof.append(dict(ordinal=ordinal,language=language,field=field,codec=codec,bytes=data.hex()))
  rows.setdefault(str(language),[]).append(values[0])
 assert pos==len(raw),(pos,len(raw))
 return dict(strings=rows,records=proof,sha256=hashlib.sha256(raw).hexdigest())
