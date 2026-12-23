"""Original catalog/menu plan plus typed numeric runtime recipe data."""
from pathlib import Path
import sys,json,re,hashlib
B=Path(__file__).resolve().parents[1];sys.path.insert(0,str(B))
from package_mod import fnv
from research_workbenches_0350 import B,O,dump
from research_workbenches_0350 import GAME
from ts2_reader import Package
from workbench_text_0350 import decode_table
def load(p):return json.loads(Path(p).read_text(encoding='utf8'))
def literal(v):return json.dumps(v,ensure_ascii=True)
def array(v):return 'null'if v is None else'new int[]{'+','.join(map(str,v))+'}'
def normalize(s):return re.sub(r'[$§]{1,2}local\s*:\s*0',r'{0}',s,flags=re.I).replace('$','§')
def main():
 rules=load(O/'research/recipes.json')['recipes'];text=load(O/'research/original_text.json');assets=load(O/'assets/manifest.json')['objects'];locales=load(B/'resources/localization/catalog.json')['locales'];records=[];recipes=[];missing=[]
 def add(key,table,index,transform=lambda s:s):
  values={}
  for loc in locales:
   code=loc['locale'];lang=str(loc['ts2_language']);vs=table['strings'].get(lang,[])
   if index<len(vs)and vs[index].strip():values[code]=transform(vs[index])
   else:missing.append(dict(key=f'{key:016X}',locale=code,original_table=table['tgi'],index=index))
  records.append(dict(key=key,values=values,original_tgi=table['tgi'],index=index,original_sha256=table['sha256']));return key
 shared={};p=Package(GAME/'EP3/TSData/Res/Text/Live.package');native={}
 for e in p.entries:
  if e[0]==0x53545223 and e[1]==0xffffffff and e[2]in[0xd8,0xe2]:native[e[2]]=dict(tgi=f'{e[0]:08X}:{e[1]:08X}:{e[2]:016X}',**decode_table(p.read(e)))
 for name,table,index in [('CustomizeTitle',native[0xd8],8),('NoChoices',native[0xe2],20),('NamePrompt',native[0xd8],0),('DescriptionPrompt',native[0xd8],1)]:shared[name]=add(fnv('Elanvr.OFB0350.UI.'+name),table,index)
 table=next(t for t in text if t['group']=='7F067AA0'and t['instance']=='012E'and t['tgi'].startswith('53545223'))
 shared['AssignPath']=add(fnv('Elanvr.OFB0350.UI.AssignPath'),table,0,lambda s:s.split('/')[0]);shared['SellLabel']=add(fnv('Elanvr.OFB0350.UI.SellLabel'),table,2,normalize)
 for obj in assets:
  table=next(t for t in text if t['group']==obj['group']and t['tgi'].startswith('43545353')and t['instance']=='07D0')
  for i,field in enumerate(['Name','Description']):add(obj['keys'][field],table,i)
 for r in rules:
  obj=next(o for o in assets if o['label']=='Craft'+r['label']);group=r['group'];extra={'JackBox':'7FE1FE8A','Kite':'7FEF86EB','Sprinkler':'7F05E901'}.get(r['label']);tables=[t for t in text if t['group']in[group,extra]and t['instance']=='012E'and t['tgi'].startswith('53545223')];menus={}
  for field,pattern in [('One',r'^Make One\.\.\./'),('Many',r'^Make Many\.\.\./'),('Resume',r'^(Resume Making|Continue Crafting)'),('Scrap',r'^Scrap '),('Assign',r'^Assign Job\.\.\./')]:
   found=next(((t,i)for t in tables for i,s in enumerate(t['strings'].get('1',[]))if re.search(pattern,s)),None);assert found,(r['label'],field)
   table,i=found
   if field in['One','Many']:
    assert '/'in table['strings']['1'][i];parent=fnv('Elanvr.OFB0350.Menu.'+r['label']+'.'+field+'.Path');child=fnv('Elanvr.OFB0350.Menu.'+r['label']+'.'+field+'.Label');add(parent,table,i,lambda s:s.split('/')[0]);add(child,table,i,lambda s:normalize(s.split('/')[-1]));menus[field+'Path']=parent;menus[field]=child
   else:
    key=fnv('Elanvr.OFB0350.Menu.'+r['label']+'.'+field);add(key,table,i,(lambda s:normalize(s.split('/')[-1]))if field=='Assign'else(lambda s:s));menus[field]=key
  variants=obj['swatches']['variants'];parts=sorted({p for v in variants for p in v['materials']});choices={p:sorted({v['materials'][p]for v in variants})for p in parts};choices={p:vs for p,vs in choices.items()if len(vs)>1};channels=[[choices[p].index(v['materials'][p])for p in choices]for v in variants];recipes.append(dict(**r,keys=obj['keys'],value=obj['price'],preset_channels=channels,channel_counts=[len(v)for v in choices.values()],menus=menus))
 dump(O/'localization_plan.json',dict(version='0.35.0',resources=records,missing=missing,recipes=recipes,shared=shared,original_tables=22,greek_requires_authored_text=True));print(len(records),'original catalog/menu keys;',len(missing),'unresolved locale cells')
 lines=['// Generated from primary EP3 BHAV/BCON, CTSS and STR# evidence.','using System;using Sims3.SimIFace;','namespace Elanvr.OpenForBusiness{',
 'public sealed class WorkbenchRecipeData:WorkbenchRecipe{public readonly int Value;public readonly ulong ProductKey,TitleKey,DescriptionKey,OnePath,One,ManyPath,Many,Resume,Scrap,Assign;public readonly int[] ChannelCounts;public readonly int[][] PresetChannels;',
 'public WorkbenchRecipeData(int id,string product,WorkbenchKind kind,int required,int cost,int[] rates,int[] failure,int[] ticks,int[] bonus,int value,ulong productkey,ulong title,ulong description,ulong[] menus,int[] counts,int[][] channels):base(id,product,kind,required,cost,rates,failure,ticks,bonus){Value=value;ProductKey=productkey;TitleKey=title;DescriptionKey=description;OnePath=menus[0];One=menus[1];ManyPath=menus[2];Many=menus[3];Resume=menus[4];Scrap=menus[5];Assign=menus[6];ChannelCounts=counts;PresetChannels=channels;}',
 'public int Preset(int[] choices){for(int i=0;i<PresetChannels.Length;i++){bool match=choices.Length==PresetChannels[i].Length;for(int n=0;match&&n<choices.Length;n++)match=choices[n]==PresetChannels[i][n];if(match)return i;}return 0;}}',
 'public static class WorkbenchCatalog{',*(f'public const ulong {name}=0x{key:016X}UL;'for name,key in shared.items()),'public static readonly WorkbenchRecipeData[] Recipes=new WorkbenchRecipeData[]{']
 for r in recipes:
  m=r['menus'];keys=r['keys'];menus=','.join('0x%016XUL'%m[k]for k in ['OnePath','One','ManyPath','Many','Resume','Scrap','Assign']);params=[str(r['id']),literal('Craft'+r['label']),'WorkbenchKind.'+r['badge'],str(r['required_badge']),str(r['cost']),array(r['badge_rates']),array(r['failure_percent']),array(r['delay_ticks']),array(r['aspiration_bonus']),str(r['value']),f'0x{keys["OBJD"]:016X}UL',f'0x{keys["Name"]:016X}UL',f'0x{keys["Description"]:016X}UL','new ulong[]{'+menus+'}',array(r['channel_counts']),'new int[][]{'+','.join(array(v)for v in r['preset_channels'])+'}'];lines.append('new WorkbenchRecipeData('+','.join(params)+'),')
 lines+=['};public static WorkbenchRecipeData Find(int id){return id>0&&id<=Recipes.Length?Recipes[id-1]:null;}',
 'public static string Text(ulong key,params object[] args){string value=StringTable.GetLocalizedString(key)??string.Empty;return args==null||args.Length==0?value:string.Format(System.Globalization.CultureInfo.InvariantCulture,value,args);}',
 'public static BadgeKind Badge(WorkbenchKind kind){return kind==WorkbenchKind.Toys?BadgeKind.Toys:kind==WorkbenchKind.Flowers?BadgeKind.Flowers:BadgeKind.Robotics;}',
 '}}'];source='\n'.join(lines)+'\n';p=O/'sources/generated/WorkbenchCatalog.cs';p.parent.mkdir(parents=True,exist_ok=True);p.write_text(source,encoding='utf8')
 if '--apply'in sys.argv:(B/'modules/services/crafting/WorkbenchCatalog.cs').write_text(source,encoding='utf8')
if __name__=='__main__':main()
