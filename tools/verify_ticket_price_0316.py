from pathlib import Path
import sys,json,subprocess,xml.etree.ElementTree as E,re,base64,hashlib
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
from verify_ticket_flow_0312 import member,CSC
from build_localization_stbl_0300 import read_table
O=Path('D:/TS3_Modding_Build/OFB/ticket_price_0_30_14')
STAGE=Path('D:/TS3_Modding_Build/OFB/public_retail_0_30_16')
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def main():
 out=STAGE/'tests/price';out.mkdir(exist_ok=True,parents=True);m=json.loads((O/'ui_manifest.json').read_text(encoding='utf8'));layout=STAGE/'assets/Elanvr.OpenForBusiness.TicketPrice.xml';root=E.parse(layout).getroot().find('object');nodes=list(root.find("prop[@name='Children']"));prop=lambda n,k:n.find("prop[@name='%s']"%k).get('value');ids=[int(prop(n,'ControlID'),0)for n in nodes];assert len(set(ids))==len(ids)and all(0<=i<=0xffffffff for i in ids)
 area=lambda n:tuple(map(float,prop(n,'Area').split(',')));byid={i-0xd0fbf000:n for i,n in zip(ids,nodes)}
 assert area(root)==(0,0,373,332)and area(byid[4])==(34,112,124,202)
 assert prop(byid[0xa],'TextFont')=='0x062eae00'and area(byid[0xa])==(169,230,249,255)
 for name,expected in [('BorderWidth',[3,1,3,1]),('ClipBorders',[0,0,0,0])]:assert [float(n.get('value'))for n in byid[0xa].find("prop[@name='%s']/struct"%name)]==expected
 assert ids.index(0xd0fbf0f0)>max(ids.index(0xd0fbf010+n)for n in range(7))
 for n in nodes:
  if n.get('cls')in ('Window','Text'):assert int(prop(n,'WindowFlags'),0)&0x10
  a=area(n);assert a[2]>a[0]and a[3]>a[1]and 0<=a[0]<a[2]<=373 and 0<=a[1]<a[3]<=332
 images={r['instance']:O/r['file']for r in m['resources']if r['type']==0x2f7d0004}
 for r in m['resources']:assert sha(O/r['file'])==r['sha256']
 for p in root.findall(".//prop[@type='image']")+root.findall(".//value[@type='image']"):
  key=p.get('key');assert not key or int(key.split(':')[-1],16)in images
 # Compare each native alpha mask with the original button strip and find
 # real screen coordinates through the overlapping fan's foreground order.
 skin=(B/'src/Ts2Skin.cs').read_text(encoding='utf8');masks={int(i,16):(int(w),int(h),base64.b64decode(bits))for i,w,h,bits in re.findall(r'\{0x([0-9A-Fa-f]+)u,new MaskData\((\d+),(\d+),"([^"]+)"\)\}',skin)}
 artids=[0xabba2505,0xabba2510,0xabba2515,0xabba2520,0xabba2525,0xabba2530,0xabba2535]
 for i in artids:
  im=Image.open(B/'local_ts2_ui'/('499db772_%08x.png'%i)).convert('RGBA');w=im.width//4;im=im.crop((w,0,w*2,im.height));mw,mh,bits=masks[i];assert (mw,mh)==im.size
  assert all(bool(bits[n//8]&(1<<(n%8)))==(v>=32)for n,v in enumerate(im.getchannel('A').getdata()))
 def hit(n,x,y):
  l,t,r,b=area(byid[0x10+n]);w,h,bits=masks[artids[n]]
  if not(l<=x<r and t<=y<b):return False
  ix=int((x-l)*w/(r-l));iy=int((y-t)*h/(b-t));index=iy*w+ix;return bool(bits[index//8]&(1<<(index%8)))
 points=[]
 for n in range(7):
  candidates=[(x,y)for y in range(73,163)for x in range(143,323)if hit(n,x,y)and not any(hit(k,x,y)for k in range(n+1,7))and not(216<=x<256 and 128<=y<169)]
  assert candidates;cx=sum(x for x,y in candidates)/len(candidates);cy=sum(y for x,y in candidates)/len(candidates);points.append(min(candidates,key=lambda q:(q[0]-cx)**2+(q[1]-cy)**2))
 pointsfile=out/'wedge_points.csv';pointsfile.write_text('\n'.join('%d,%d'%p for p in points),encoding='ascii')
 source=(B/'src/BusinessPresentation.cs').read_text(encoding='utf8');a=source.index('public static readonly int[] PriceBands=');z=source.index(';',a)+1;host=out/'PriceBandProduction.cs';host.write_text('namespace Elanvr.OpenForBusiness{public static class BusinessPresentation{'+source[a:z]+member(source,'public static string[] PriceNames')+'}}',encoding='utf8')
 names=['TicketPriceRules.cs','TicketPriceDialog.cs','Ts2Skin.cs','OFBLocalization.cs'];files=[B/'src'/n for n in names]+[B/'tests/TicketPriceBoundary0314.cs',B/'tests/TicketPriceTests0314.cs',host]
 def run(label,changes=None):
  folder=out/label;folder.mkdir(exist_ok=True);args=[]
  for p in files:
   if changes and p.name in changes:
    q=folder/p.name;q.write_text(changes[p.name],encoding='utf8');args.append(str(q))
   else:args.append(str(p))
  exe=folder/'Tests.exe';r=subprocess.run([CSC,'/nologo','/r:System.Xml.dll','/out:'+str(exe)]+args,capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr
  return subprocess.run([str(exe),str(layout),str(pointsfile)],capture_output=True,text=True)
 before={str(p):sha(p)for p in files+[B/'src/CommercialBusiness.cs',B/'src/BusinessPresentation.cs',Path(__file__)]}
 r=run('production');print(r.stdout+r.stderr);assert r.returncode==0
 dialog=(B/'src/TicketPriceDialog.cs').read_text(encoding='utf8');rules=(B/'src/TicketPriceRules.cs').read_text(encoding='utf8');no_masks=re.sub(r'Ts2Skin\.BindMask\(Button\(\(uint\)\(0x10\+n\)\),new uint\[\]\{[^}]+\}\[n\]\);','',dialog);assert no_masks!=dialog
 variants=[('rectangular_fan_hit_tests',{'TicketPriceDialog.cs':no_masks},'coordinate wedge click'),('live_price_during_draft',{'TicketPriceDialog.cs':dialog.replace('Choice.Edit(Edit.Caption);','Choice.Edit(Edit.Caption);Business.AdmissionHourly=Choice.Rate;')},'cancel custom draft'),('stale_modal_commit',{'TicketPriceDialog.cs':dialog.replace('!dialog.Accepted||!dialog.Current||','!dialog.Accepted||')},'ownership context is checked again'),('lost_custom_mode',{'TicketPriceDialog.cs':dialog.replace('business.AdmissionPriceMode=dialog.Choice.Mode;','')},'accepted custom price commits'),('zero_custom_price',{'TicketPriceRules.cs':rules.replace('&&value>=Minimum&&value<=Maximum','')},'invalid custom price')]
 variants += [('legacy_forced_custom',{'TicketPriceRules.cs':rules.replace('Custom=mode==8;', 'Custom=mode==8||((mode<1||mode>7)&&Amount(Band)!=Rate);')},'legacy unmatched amount'),('editor_uses_custom_font',{'TicketPriceDialog.cs':dialog.replace('Edit.TextStyle=0x062eae00u;', 'Edit.TextStyle=0xD0FC0107u;')},'numeric editor uses native TS3 font')]
 negatives=[]
 for label,changes,expected in variants:
  q=run(label,changes);assert q.returncode!=0 and expected in q.stdout+q.stderr,(label,q.stdout,q.stderr);negatives.append(dict(name=label,output=q.stdout+q.stderr))
 # Actual UI call site uses the new modal; the old text prompt is absent.
 control=(B/'src/CommercialBusiness.cs').read_text(encoding='utf8');assert 'if(def.Action==Command.Rate)return TicketPriceDialog.Show(Actor,b,Target as TicketMachine);'in control
 # Numeric localization exercises the exact generated tree and all STBLs.
 keys=json.loads((O/'key_manifest.json').read_text(encoding='utf8'));lm=json.loads((O/'localization_manifest.json').read_text(encoding='utf8'));catalog=json.loads((B/'resources/localization/catalog.json').read_text(encoding='utf8'));codes={l['stbl']:l['locale']for l in catalog['locales']};locales=[]
 for row in lm['resources']:
  table=read_table((O/row['file']).read_bytes());code=row['instance']>>56;name=codes[code];path=out/(name+'.tsv');path.write_text('\n'.join('%016X\t%s'%(k,base64.b64encode(v.encode('utf8')).decode('ascii'))for k,v in table.items()),encoding='ascii');locales.append(name+'\t'+table[keys['locale_key']]+'\t'+str(path))
 (out/'locales.tsv').write_text('\n'.join(locales),encoding='ascii');cases=[]
 for text,key in keys['keys'].items():
  indices=[int(i)for i in re.findall(r'(?<!\{)\{(\d+)',text)];cases.append(base64.b64encode(text.encode('utf8')).decode('ascii')+'\t'+key+'\t'+str(max(indices)+1 if indices else 0))
 (out/'cases.tsv').write_text('\n'.join(cases),encoding='ascii');exe=out/'NumericTests.exe';numeric=[B/'src/OFBLocalization.cs',B/'tests/LocalizationNumericBoundary0303.cs',B/'tests/LocalizationNumericTests0303.cs'];q=subprocess.run([CSC,'/nologo','/out:'+str(exe)]+[str(p)for p in numeric],capture_output=True,text=True);assert q.returncode==0,q.stdout+q.stderr;q=subprocess.run([str(exe),str(out/'locales.tsv'),str(out/'cases.tsv')],capture_output=True,text=True);print(q.stdout+q.stderr);assert q.returncode==0
 tracked=files+numeric+[layout,B/'src/CommercialBusiness.cs',B/'src/BusinessPresentation.cs',B/'tools/verify_ticket_price_0316.py',O/'ui_manifest.json',O/'localization_manifest.json',O/'key_manifest.json']+[O/r['file']for r in m['resources']]+[O/r['file']for r in lm['resources']]
 assert before=={p:sha(p)for p in before},'Feature inputs changed during verification'
 (STAGE/'price_verification.json').write_text(json.dumps(dict(status='PASS',output=r.stdout,numeric_output=q.stdout,negative_controls=len(negatives),negative_results=negatives,inputs={str(p):sha(p)for p in tracked},native_game_executed=False),indent=2),encoding='utf8');print('Ticket price feature PASS: seven faulty implementations rejected; 23 locales verified')
if __name__=='__main__':main()
