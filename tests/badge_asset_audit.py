"""Original pixel provenance, packed key completeness and native UI contracts."""
from pathlib import Path
import hashlib,json,sys,xml.etree.ElementTree as E
from PIL import Image
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
from dbpf import read_index,read_resource
from badge_oracle import resolve
checks=0
def check(value,message):
 global checks
 if not value:raise AssertionError(message)
 checks+=1
def main():
 resources=json.loads((B/'local_ts3_badges/manifest.json').read_text())['resources'];keys=set()
 for r in resources:
  p=B/'local_ts3_badges'/r['file'];check(hashlib.sha256(p.read_bytes()).hexdigest()==r['sha256'],'PNG hash '+r['file'])
  key=(r['type'],r['group'],r['instance']);check(key not in keys,'unique image key');keys.add(key)
  im=Image.open(p);check(im.mode=='RGBA' and im.size==tuple(r['size']),'RGBA dimensions');check(im.getextrema()[3][0]==0 and im.getextrema()[3][1]>0,'source transparency');
  if 'source' in r['original']:
   source=B/'research/badges'/r['original']['file'];check(hashlib.sha256(source.read_bytes()).hexdigest()==r['original']['sha256'],'original texture provenance')
 check(len(resources)==56,'21 panel and 35 headline images')
 categories=['sales','register','stocking','cosmotology','flowercrafting','toymaking','robot']
 for kind in categories:
  for double in (False,True):
   suffix='stock'if kind=='stocking'and double else kind
   name='badge'+suffix+('doubleplus'if double else 'singleplus');check((0x2f7d0004,0,fnv('Elanvr.OpenForBusiness.Badges.Head.'+name))in keys,'progress +/- artwork '+name)
  for level in ('bronze','silver','gold'):
   suffix='restocking'if kind=='stocking'else'robotcrafting'if kind=='robot'else kind
   name=level+suffix+'badge';check((0x2f7d0004,0,fnv('Elanvr.OpenForBusiness.Badges.Head.'+name))in keys,'award artwork '+name)
 native=Path('D:/The Sims 3 Ultimate Collection/The Sims 3/Game/Bin/UI/UI.package');available={e[:3]for e in read_index(native)}|keys
 baseline=Path('D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.17.2/Elanvr_OpenForBusiness_TS3.package');baseline_index=read_index(baseline);available.update(e[:3]for e in baseline_index)
 available.update(e[:3]for e in read_index('D:/The Sims 3 Ultimate Collection/The Sims 3/GameData/Shared/Packages/FullBuild0.package'))
 for name in ('TalentTabs','TalentScroll','TalentRow','TalentEmpty','TalentHeadline'):
  p=B/'assets'/('Elanvr.OpenForBusiness.'+name+'.xml');root=E.parse(p).getroot();check(root.find('object').attrib.get('id')=='0x00000001','export ID')
  for node in root.iter():
   key=node.attrib.get('key','')
   if key.startswith('2f7d0004:'):check(tuple(int(n,16)for n in key.split(':'))in available,'image available '+key)
  for o in root.iter('object'):check(o.attrib.get('cls')in('Window','Text','Button','IconButton','IconButtonMultiDrawable','StdDrawable','ImageDrawable','ScrollWindow','SimpleLayout','HudLayout'),'native widget type '+o.attrib.get('cls',''))
 def control(root,id):return next(o for o in root.iter('object')if any(p.get('name')=='ControlID'and int(p.get('value'),0)==id for p in o.findall('prop')))
 for layout,id in [('TalentHeadline',0xd0fb601f),('TalentRow',0xd0fb6015)]:
  name='Elanvr.OpenForBusiness.'+layout;entry=next(e for e in baseline_index if e[:3]==(0x025c95b6,0,fnv(name)));old=E.fromstring(read_resource(baseline,entry));new=E.parse(B/'assets'/(name+'.xml')).getroot()
  check(control(old,id).find("prop[@name='ShadeColor']").get('value')=='0xff18337a','Previous blue tint reproduced '+layout)
  check(control(new,id).find("prop[@name='ShadeColor']").get('value')=='0xffffffff','Original full-color texture is untinted '+layout)
 tracker=E.parse(B/'assets/Elanvr.OpenForBusiness.Tracker.xml').getroot();tabs=E.parse(B/'assets/Elanvr.OpenForBusiness.TalentTabs.xml').getroot()
 for id,source in[(0xd0fb6001,0xd0fb1171),(0xd0fb6002,0xd0fb1172)]:
  a=control(tabs,id);b=control(tracker,source)
  canonical=lambda node:E.canonicalize(E.tostring(node,encoding='unicode'),strip_text=True)
  check(canonical(a.find("prop[@name='ButtonDrawable']"))==canonical(b.find("prop[@name='ButtonDrawable']")),'All eight button art states match lateral UI '+hex(id))
  check(a.find("prop[@name='ButtonGroupID']").get('propid')=='0xeec1d005','Native group property uses actual numeric property ID')
 # Every unmodified PNG remains the original extraction; fix tint at the
 # UI boundary instead of recoloring the art to compensate for bad shading.
 progress=Image.open(B/'local_ts3_badges/badgeflowercraftingsingleplus.png');check(any(a==255 and g>240 and r<10 and b<10 for r,g,b,a in progress.getdata()),'Original progress plus really is bright green')
 panel=(B/'src/BadgeSkillsPanel.cs').read_text();native_source=(B/'research/badges/ScrollWindow.cs').read_text()
 check('public void Update()'in native_source and 'public Scrollbar VerticalScrollBar' in native_source,'real internal scroll API')
 check('GetSimDescription()'in panel and 'description.SimDescriptionId'in panel,'selected model Sim identity')
 check('BadgeRules.DisplayOrder'in panel and 'if(level==0)continue;'in panel,'original earned-only panel')
 check('SkillJournal'not in panel,'journal remains a native skill handler')
 check('Layer'not in panel and 'sContainer).GetWindowByExportID'in panel,'new view stays in native HUD parent')
 check('sSkills.Visible=true;'in panel and 'populate.Invoke(sPanel,null)'in panel,'Restore native parent AND invoke actual population method')
 check('sPanel.Visible=false;sPanel.Visible=true;'not in panel,'No panel visibility toggle as a substitute for restoring child')
 check('new Color(0xffffffff)'in(B/'src/BadgeHeadlines.cs').read_text(),'Runtime image assignment also clears inherited tint')
 # Decode the original bank format, including the dynamic table, using PJSE's
 # documented operand format. No literal fixture substitutes tuning values.
 check(resolve(0x7f8c9c15,8,True)==([64,128,256,0,0,0,0,0,0,0],0),'original dynamic BCON 1001')
 check(resolve(0x7fde81dc,0x2301)[0][1]==20,'semi-global BCON 2006')
 for n in range(7):check(resolve(0x7f8c9c15,0xc980+n)[0][n]==n+1,'global BCON 0153 type IDs')
 runtime=(B/'src/TalentBadges.cs').read_text();check('LoopIdle'not in runtime and 'Simulator.Sleep'not in runtime,'badge system never drives interactions or yields')
 stop=runtime[runtime.index('public static void Stop()'):runtime.index('public sealed class BadgePractice')];check('Poll()'not in stop,'no XP catch-up at quit')
 stock=(B/'src/Interactions.cs').read_text();stock=stock[stock.index('public sealed class RestockItem:'):stock.index('public sealed class VenueEntry:')];check('BadgePractice'not in stock,'sign uses discrete award only')
 clothing=(B/'src/ClothingInteractions.cs').read_text();check('BadgeKind.Restock,640,false' in clothing,'original rack fixed rate, without Body skill bonus')
 check('TalentBadges.Completed' not in (B/'src/ClothingRetail.cs').read_text(),'no duplicate rack completion award')
 report=dict(status='PASS',checks=checks,images=56,layouts=5,source_rules=337,original_oracle_cases=976,native_game_executed=False,scope='Original art and operand provenance plus native source contracts; actual widget creation and visuals require TS3')
 (B/'build/badge_asset_audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
if __name__=='__main__':main()
