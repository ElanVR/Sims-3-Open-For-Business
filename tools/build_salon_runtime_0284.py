"""Private TS2 mirror layout and finite, distinct salon work states. No historical writes."""
from pathlib import Path
import copy,hashlib,inspect,io,json,re,struct,sys,xml.etree.ElementTree as E
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from prepare_salon_runtime_0284 import O,sha
from package_mod import fnv
from ts2_reader import Package
from extract_ts2_ui_assets import parse,walk
import build_business_layouts as ui
from dbpf import read_index,read_resource
from build_business_animations import rcol_chunks
from build_animation_transitions_0_17_5 import play_offset
import build_trade_animations as trade
ui.ROOT=0xd0fbc000
resources=[];artwork={}
game=Path('D:/SteamLibrary/steamapps/common/The Sims 2 Legacy Collection')
packages=[Package(game/x/'TSData/Res/UI/ui.package')for x in ['EP3','Base','EP9']]
index={}
for p in reversed(packages):
 for e in p.entries:index[e[:3]]=(p,e)

def art(iid,state=None):
 name=f'{iid:08x}'+(''if state is None else f'_state{state}')+'.png'
 if name not in artwork:
  p,e=index[0x856ddbac,0x499db772,iid];raw=p.read(e);im=Image.open(io.BytesIO(raw)).convert('RGBA')
  im.putdata([(r,g,b,0 if (r,g,b)==(255,0,255)else a)for r,g,b,a in im.getdata()])
  if state is not None:
   assert im.width%4==0;w=im.width//4;im=im.crop((state*w,0,(state+1)*w,im.height))
  path=O/'ui/textures'/name;im.save(path);key=fnv('Elanvr.OFB.Salon0284.'+name);artwork[name]=key
  resources.append(dict(type=0x2f7d0004,group=0,instance=key,file=path.relative_to(O).as_posix(),sha256=sha(path),source_tgi=f'856DDBAC:499DB772:{iid:016X}',source_sha256=hashlib.sha256(raw).hexdigest(),source=str(p.path),state=state))
 return f'{artwork[name]:016x}'

def picture(c,id,rect,iid):
 n=ui.picture(c,id,rect,art(iid));ui.prop(n,'WindowFlags','0xeec1b000','uint32','0x00002013');return n

def button(c,id,rect,iid,select=False):
 n=ui.node(c,'Button',id,rect);d=n.find("prop[@name='ButtonDrawable']/object")
 for v,state in zip(d.find("prop[@name='Image']"),[1,0,3,2,2,0,2,2]):v.set('key',ui.imagekey(art(iid,state)))
 ui.prop(d,'ScaleType','0xef3c000a','uint32',1);ui.prop(n,'ButtonType','0xeec1d003','uint32',2 if select else 1);return n

def layout():
 (O/'ui/textures').mkdir(parents=True,exist_ok=True)
 p,e=index[0,0xa99d8a11,0x8c159280];raw=p.read(e);nodes=parse(raw);list(walk(nodes));(O/'research/appearance.original_layout.json').write_text(json.dumps(nodes,indent=2),encoding='utf8')
 g,c=ui.layout('SalonAppearance',0,658,523,True);root=g.find('object');root.remove(root.find("prop[@name='FillDrawable']"))
 picture(c,0x700,(25,40,633,473),0xa9b30210);picture(c,0x702,(349,55,618,458),0xcf090910);picture(c,0x701,(0,0,658,523),0xcf090905)
 ui.node(c,'Text',8,(37,14,621,41),'Cambiar apariencia')
 native=E.parse(B/'research/sim_preview_3d_20261022/native/GeneticsPreviewControl.layout.xml').getroot();scene=copy.deepcopy(native)
 scene.find("prop[@name='ControlID']").set('value',hex(ui.ROOT+0x50));scene.find("prop[@name='Area']").set('value','34,49,267,432');c.append(scene)
 status=ui.node(c,'Text',0x58,(34,49,267,432),'Cargando vista 3D...');ui.prop(status,'WindowFlags','0xeec1b000','uint32','0x00002013')
 for id,rect,iid in [(1,(266,470,306,510),0xac76e005),(2,(346,470,386,510),0xac76e000),(3,(351,258,371,315),0xac76e130),(4,(596,258,616,315),0xac76e125),(0x70,(42,475,72,497),0xa9200117),(0x71,(84,478,114,494),0xa9200119)]:button(c,id,rect,iid)
 for n,iid in enumerate([0xcf090945,0xcf090925,0xcf090935,0xcf090940,0xcf090932,0xcf090931,0xcf090930]):button(c,0x40+n,(293,110+n*48,353,166+n*48),iid,True)
 for n,iid in enumerate([0xca2a0015,0xca2a0010,0xca2a0000,0xca2a0005,0xca2a0017]):
  button(c,0x80+n,(380+n*40,60,420+n*40,100),0xca200865,True);picture(c,0x90+n,(383+n*40,63,417+n*40,97),iid)
 ui.node(c,'Button',0x30,(374,106,552,132),'Zona');ui.node(c,'Button',0x31,(557,106,603,132),'Quitar')
 for n in range(12):
  x=372+(n%3)*75;y=136+(n//3)*75;button(c,0x100+n,(x,y,x+73,y+73),0xa9b30290,True);ui.picture(c,0x120+n,(x+3,y+3,x+70,y+70))
 ui.node(c,'Text',6,(374,439,603,459),'1 / 1');ui.node(c,'Text',7,(35,436,273,462),'Peinado y color')
 for control in c:
  if control.get('cls')=='Button':ui.prop(control,'ButtonStateFlags','0xeec1d001','uint32',1)
 # Native children are front to back; runtime raises layers in the same order.
 c[:]=list(reversed(list(c)));c.set('count',str(len(c)));E.indent(g);path=O/'ui/Elanvr.OpenForBusiness.SalonAppearance.xml';E.ElementTree(g).write(path,encoding='utf-8',xml_declaration=True)
 resources.append(dict(type=0x025c95b6,group=0,instance=fnv('Elanvr.OpenForBusiness.SalonAppearance'),file=path.relative_to(O).as_posix(),sha256=sha(path),source='EP3 A99D8A11:8C159280',source_sha256=hashlib.sha256(raw).hexdigest()))
 # Render static artwork and controls for geometry review, not native rendering.
 canvas=Image.new('RGBA',(658,523));lookup={r['instance']:O/r['file']for r in resources if r['type']==0x2f7d0004};font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',13)
 for n in reversed(list(c)):
  rect=tuple(round(float(v))for v in n.find("prop[@name='Area']").get('value').split(','));d=n.find("prop[@name='FillDrawable']/object")
  if d is None:d=n.find("prop[@name='ButtonDrawable']/object")
  if d is not None:
   k=d.find("prop[@name='Image']");k=k.find('value')if k is not None and len(k)else k
   if k is not None and k.get('key'):
    key=int(k.get('key').split(':')[-1],16)
    if key in lookup:canvas.alpha_composite(Image.open(lookup[key]).convert('RGBA').resize((rect[2]-rect[0],rect[3]-rect[1])),rect[:2])
  cap=n.find("prop[@name='Caption']")
  if cap is not None:ImageDraw.Draw(canvas).text((rect[0]+3,rect[1]+2),cap.get('value',''),font=font,fill=(12,30,105))
 canvas.save(O/'ui/static_preview.png')

def graphs():
 baseline=O/'baseline/Elanvr_OpenForBusiness_TS3.package';entries=read_index(baseline)
 original=json.loads((B/'local_ts3_salon_animations_0_28_0/manifest.json').read_text()) if (B/'local_ts3_salon_animations_0_28_0').exists() else json.loads(Path('D:/TS3_Modding_Build/OFB/salon_0_28_0/animations/manifest.json').read_text())
 clips={r['name']:r for r in original['clips']};contracts=[]
 for old in original['graphs']:
  states={name:{role:clips[clip]for role,clip in roots.items()}for name,roots in old['states'].items()}
  for n in range(1,5):states['Work'+str(n)]=states['Loop']
  transitions=dict(Enter=['Start1','Exit'],Start1=['Start2','Exit'],Start2=['Loop','Exit'],Loop=['Work1','Good','Bad','Exit'],Good=['Exit'],Bad=['Exit'],Exit=[])
  for n in range(1,5):transitions['Work'+str(n)]=(['Work'+str(n+1)]if n<4 else[])+['Good','Bad','Exit']
  code=inspect.getsource(trade.graph);oldline=next(l for l in code.splitlines()if'next_states=('in l);code=code.replace(oldline,'        next_states=list(transitions.get(state,[]))').replace("if state!='Exit':next_states+=['Exit']","if state!='Exit' and 'Exit' not in next_states:next_states+=['Exit']").replace("(0x87 if state.startswith('Loop') and 'y' not in actors else 0x05)",'0x05').replace("0x101|(8 if state.startswith('Loop') and 'y' not in actors else 0)",'0x101')
  scope=dict(trade.__dict__,transitions=transitions);exec(code,scope);raw=bytearray(scope['graph'](old['name'],old['actors'],states));chunks=rcol_chunks(raw);p,n=chunks[0];d=raw[p:p+n].index(struct.pack('<I',0xdeadbeef));struct.pack_into('<I',raw,p+d+4,9)
  for p,n in chunks:
   if raw[p:p+4]==b'Play':x=play_offset(raw[p:p+n]);struct.pack_into('<ff',raw,p+x+12,0,0)
  path=O/'animations'/(old['name']+'.jazz');path.parent.mkdir(exist_ok=True);path.write_bytes(raw)
  entry=next(e for e in entries if e[:3]==(old['type'],old['group'],old['instance']));before=O/'baseline'/path.name;before.write_bytes(read_resource(baseline,entry))
  resources.append(dict(type=old['type'],group=old['group'],instance=old['instance'],file=path.relative_to(O).as_posix(),sha256=sha(path),previous_sha256=sha(before)))
  contracts.append(dict(name=old['name'],states=list(states),transitions=transitions,work_clips=old['states']['Loop']))
 (O/'animation_contract.json').write_text(json.dumps(contracts,indent=2),encoding='utf8')

if __name__=='__main__':
 layout();graphs();(O/'assets_manifest.json').write_text(json.dumps(dict(version='0.28.4',resources=resources),indent=2),encoding='utf8');print('Salon layout and two finite work graphs:',len(resources),'resources')
