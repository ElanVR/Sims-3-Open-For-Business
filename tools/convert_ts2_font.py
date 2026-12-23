"""Convert the locally installed TS2 font outlines; append isolated TS2 styles to TS3 CSS."""
from pathlib import Path
import sys,struct,json,hashlib,io
BASE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(BASE/'build/python_lib'))
from fontTools.t1Lib import T1Font
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.t2CharStringPen import T2CharStringPen
from fontTools.pens.boundsPen import BoundsPen
from fontTools import agl
from fontTools.ttLib import TTFont
from dbpf import read_index,read_resource
sys.path.insert(0,str(BASE));from package_mod import fnv
NAME='ITCBenguiatGothicTS2Elanvr'
STYLE_SIZES={'LiveModePanelSmallBody':10,'LiveModePanelBody':12,'LiveModePanelSubHeader':13,'GenBodyMedium':13,'GenButton':13,'DesignToolHeader':14,'LiveModePopupHeader':16,'GenSubHeader':16,'GenHeader':18}
STYLE_IDS={name:0xd0fc0100+n for n,name in enumerate(STYLE_SIZES)}
def main():
 local=BASE/'local_ts2_ui';out=local/'font';out.mkdir(exist_ok=True)
 source=Path(r'D:\SteamLibrary\steamapps\common\The Sims 2 Legacy Collection\Base\TSData\Res\UI\Fonts\ITC Benguiat Gothic (bold).mxf')
 raw=source.read_bytes();assert raw[:4]==b'MXFN';blob=bytes(b^raw[8]for b in raw[9:]);pos=0
 while True:
  assert blob[pos]==0x80;kind=blob[pos+1]
  if kind==3:pos+=2;break
  assert kind in(1,2);pos+=6+struct.unpack_from('<I',blob,pos+2)[0]
 pfb=out/'Original.pfb';pfb.write_bytes(blob[:pos]);font=T1Font(pfb);glyphs=font.getGlyphSet();order=['.notdef']+sorted(g for g in glyphs if g!='.notdef');chars={};metrics={};cmap={}
 for name in order:
  glyph=glyphs[name];bounds=BoundsPen(glyphs);glyph.draw(bounds);width=int(glyph.width);pen=T2CharStringPen(width,glyphs);glyph.draw(pen);chars[name]=pen.getCharString();metrics[name]=(width,int(bounds.bounds[0])if bounds.bounds else 0)
  unistr=agl.toUnicode(name)
  if len(unistr)==1:cmap[ord(unistr)]=name
 fb=FontBuilder(1000,isTTF=False);fb.setupGlyphOrder(order);fb.setupCharacterMap(cmap);fb.setupHorizontalMetrics(metrics);bbox=font['FontBBox'];ascent=int(bbox[3]);descent=int(bbox[1]);fb.setupHorizontalHeader(ascent=ascent,descent=descent)
 info=font['FontInfo'];fb.setupNameTable({'familyName':NAME,'styleName':'Bold','uniqueFontIdentifier':NAME+'-LocalOFB','fullName':NAME,'psName':NAME,'version':'Version 1.0','copyright':info.get('Copyright','')});fb.setupOS2(sTypoAscender=ascent,sTypoDescender=descent,usWinAscent=max(0,ascent),usWinDescent=max(0,-descent),usWeightClass=700,fsSelection=32)
 private={k:v for k,v in font['Private'].items()if k in ('BlueValues','OtherBlues','FamilyBlues','FamilyOtherBlues','BlueScale','BlueShift','BlueFuzz','StdHW','StdVW','StemSnapH','StemSnapV','ForceBold')}
 for k in ('StdHW','StdVW'):
  if k in private and isinstance(private[k],list):private[k]=private[k][0]
 fb.setupCFF(NAME,{'FullName':NAME,'FamilyName':NAME,'Weight':'Bold','FontBBox':bbox,'Notice':info.get('Notice',''),'FontMatrix':font['FontMatrix']},chars,private);fb.setupPost();fb.font['head'].macStyle=1;target=out/(NAME+'.otf');fb.save(target)
 converted=TTFont(target);assert converted.getBestCmap()==cmap;assert all(converted['hmtx'][g]==metrics[g]for g in order)
 # Retain every existing TS3 style verbatim. Only new, isolated style IDs are appended.
 addition='\n// Local OFB styles. Existing game styles above are unchanged.\n@font "'+NAME+'";\n'
 for name,size in STYLE_SIZES.items():addition+=f'ElanvrTS2_{name}(0x{STYLE_IDS[name]:08x}){{font-family:"{NAME}";font-size:{size}px;font-weight:bold;font-smooth:always;line-spacing:0;}}\n'
 css=[];game=Path(r'D:\The Sims 3 Ultimate Collection\The Sims 3\Game\Bin\UI\UI.package')
 for e in read_index(game):
  if e[0]!=0x025c90a6:continue
  original=read_resource(game,e);data=original+addition.encode('ascii');file=f'{e[2]:016x}.css';(out/file).write_bytes(data);css.append({'type':e[0],'group':e[1],'instance':e[2],'file':file,'original_bytes':len(original),'original_sha256':hashlib.sha256(original).hexdigest()})
 report={'font':{'file':target.name,'instance':fnv(NAME),'source':str(source),'source_sha256':hashlib.sha256(raw).hexdigest(),'glyphs':len(order),'mapped_characters':len(cmap),'outlines_converted_from_type1_to_cff':True},'styles':STYLE_IDS,'sizes_px':STYLE_SIZES,'css':css,'mxf_format_reference':'https://community.simtropolis.com/forums/topic/228-discovery-file-formats-the-unknown-formats-edirabae-etc/?page=2&tab=comments'}
 (out/'resources.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps({'font_glyphs':len(order),'css_resources':len(css),'font_bytes':target.stat().st_size}))
if __name__=='__main__':main()
