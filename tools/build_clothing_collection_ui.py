"""Port the owned TS2 clothes dialog artwork to a private TS3 modal layout."""
from pathlib import Path
import sys,json,hashlib,io,xml.etree.ElementTree as E
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from ts2_reader import Package
from PIL import Image
from package_mod import fnv
import build_business_layouts as ui
O=B/'local_ts3_clothing_collection';O.mkdir(exist_ok=True)
ui.ROOT=0xd0fb8000
game=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection');index={}
for version in ['Base','EP3']:
 p=Package(game/version/'TSData/Res/UI/ui.package')
 for e in p.entries:index[e[:3]]=(p,e)
resources=[];keys={}
for iid in [0xa9b30210,0xa9b30215,0xa9b30110]:
 p,e=index[0x856ddbac,0x499db772,iid];raw=p.read(e);im=Image.open(io.BytesIO(raw)).convert('RGBA');im.putdata([(r,g,b,0 if(r,g,b)==(255,0,255)else a)for r,g,b,a in im.getdata()]);file=f'{iid:08X}.png';im.save(O/file);key=fnv('Elanvr.OFB.ClothingUI.'+file);keys[iid]=f'{key:016x}';resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=file,source=str(p.path),source_tgi=list(e[:3]),source_sha256=hashlib.sha256(raw).hexdigest(),sha256=hashlib.sha256((O/file).read_bytes()).hexdigest()))
g,c=ui.layout('ClothingCollection',0,603,494,True)
r=g.find('object') # Retain a native nine-slice outer frame around the original dialog panels.
ui.picture(c,0x700,(19,43,574,443),keys[0xa9b30210]);ui.picture(c,0x701,(219,97,564,432),keys[0xa9b30215])
ui.node(c,'Text',8,(26,12,574,40),'Armario adquirido')
ui.picture(c,0x50,(26,49,202,359));ui.node(c,'Text',0x51,(27,362,202,424))
for n,label in enumerate(['Conjunto','Parte superior','Parte inferior','Calzado']):ui.node(c,'Button',0x20+n,(218+n*86,58,301+n*86,92),label)
for n in range(6):
 x=227+n%3*110;y=106+n//3*143
 ui.node(c,'Button',0x100+n,(x,y,x+101,y+134));ui.picture(c,0x120+n,(x+3,y+3,x+98,y+108));ui.node(c,'Text',0x140+n,(x+4,y+110,x+98,y+130))
ui.node(c,'Button',3,(225,399,255,428),'‹');ui.node(c,'Text',5,(265,402,515,429));ui.node(c,'Button',4,(526,399,556,428),'›')
ui.node(c,'Text',6,(26,444,570,465));ui.node(c,'Button',1,(431,465,495,491),'✓');ui.node(c,'Button',2,(503,465,568,491),'×')
ui.save('Elanvr.OpenForBusiness.ClothingCollection',g,c)
(O/'manifest.json').write_text(json.dumps(dict(resources=resources,layout='assets/Elanvr.OpenForBusiness.ClothingCollection.xml',original_dialog='EP3 00000000:A99D8A11:8C159251',native_game_executed=False),indent=2),encoding='utf8')
print('Clothing collection layout and',len(resources),'original images generated')
