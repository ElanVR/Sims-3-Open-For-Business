"""Use actual packaged LAYO IDs/literals to exercise the production initializer."""
from pathlib import Path
import hashlib,json,re,subprocess,sys,xml.etree.ElementTree as ET
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B),str(B/'tools')]
from package_mod import fnv
from dbpf import read_index,read_resource
O=Path('D:/TS3_Modding_Build/OFB/localization_0_30_0')
CSC=Path('C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe')
PRODUCTION=['modules/shared/localization/OFBLocalization.cs','ui/shared/scripts/OFBLayoutLocalization.cs','ui/shared/scripts/Ts2Skin.cs']
TESTS=['tests/LayoutLocalizationBoundary0300.cs','tests/LayoutLocalizationTests0300.cs']
NAMES=['EmployeeMarker','Hire','Panel','Price','Tracker','RestaurantMenu','TalentTabs','TalentScroll','TalentRow','TalentEmpty','TalentHeadline','ClothingCollection','ClothingTry','ClothingBuy','ClothingStyle','Awning.Button','Awning.Catalog','Awning.Marker','LoyaltyHeadline','Uniform','SalonAppearance']
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def q(s):return json.dumps(s,ensure_ascii=False)
def read_layouts():
 package=O/'baseline/Elanvr_OpenForBusiness_TS3.package';layouts=[];rows=[];names={fnv('Elanvr.OpenForBusiness.'+n):'Elanvr.OpenForBusiness.'+n for n in NAMES}
 for entry in read_index(package):
  if entry[0]!=0x025c95b6:continue
  raw=read_resource(package,entry);xml=ET.fromstring(raw);name=names[entry[2]];ids=[];controls=[]
  for obj in xml.iter('object'):
   props={p.attrib.get('name'):p.attrib.get('value',p.text or'')for p in obj.findall('prop')}
   if 'ControlID'not in props:continue
   cid=int(props['ControlID'],0);assert 0<=cid<=0xffffffff;ids.append(cid);controls.append(dict(id=cid,props=props))
   for prop in ('Caption','TooltipText'):
    source=props.get(prop,'')
    if any(c.isalpha()for c in source):rows.append(dict(layout=name,control_id=cid,property=prop,source=source))
  assert len([i for i in ids if i])==len(set(ids)-{0}),('Duplicate named LAYO ID',name)
  layouts.append(dict(name=name,tgi=list(entry[:3]),sha256=hashlib.sha256(raw).hexdigest(),root=controls[0]['id'],controls=controls))
 return package,layouts,rows

def fixture(layouts,rows):
 lines=['using System;using Sims3.UI;using Sims3.SimIFace;','public sealed class LayoutLabel0300{public readonly string Layout,Source;public readonly uint Id;public readonly bool Tooltip;public LayoutLabel0300(string l,uint i,bool t,string s){Layout=l;Id=i;Tooltip=t;Source=s;}}','public static class LayoutLocalizationFixtures0300{','public static readonly string[] LayoutNames={'+','.join(q(x['name'])for x in layouts)+'};','public static readonly LayoutLabel0300[] Labels={']
 for r in rows:lines.append('new LayoutLabel0300('+q(r['layout'])+',0x%08Xu,'%r['control_id']+str(r['property']=='TooltipText').lower()+','+q(r['source'])+'),')
 lines+=['};','public static void Register(){']
 for source in sorted({r['source']for r in rows}):
  key='Elanvr/OpenForBusiness/Localization:'+format(fnv(source),'016X')
  for locale in ('en-US','ja-JP'):lines.append('StringTable.Put('+q(locale)+','+q(key)+','+q(locale+':'+source)+');')
 lines+=['}','public static WindowBase Build(string name){WindowBase root=null;switch(name){']
 for layout in layouts:
  lines.append('case '+q(layout['name'])+':{')
  for i,control in enumerate(layout['controls']):
   p=control['props'];var='root'if i==0 else'c'+str(i)
   lines.append(('root='if i==0 else'WindowBase '+var+'=')+'new WindowBase();'+var+'.ID=0x%08Xu;'%control['id']+var+'.Caption='+q(p.get('Caption',''))+';'+var+'.TooltipText='+q(p.get('TooltipText',''))+';'+var+'.AreaLiteral='+q(p.get('Area',''))+';')
   # GetChildByID(recursive:true) searches the complete authored control set;
   # flattening retains all real IDs but does not model native drawing order.
   if i:lines.append('root.Children.Add('+var+');')
  lines.append('return root;}')
 lines+=['default:throw new Exception("Unknown fixture layout "+name);}}}']
 return '\n'.join(lines)

def run(name,generated,override=None):
 directory=O/'layout_tests'/name;directory.mkdir(parents=True,exist_ok=True);fixturefile=directory/'PackagedLayoutFixtures.cs';fixturefile.write_text(generated,encoding='utf8')
 paths=[B/p for p in PRODUCTION]
 if override is not None:
  file=directory/'OFBLayoutLocalization.cs';file.write_text(override,encoding='utf8');paths[1]=file
 exe=directory/'layout.exe';r=subprocess.run([str(CSC),'/nologo','/out:'+str(exe)]+[str(p)for p in paths]+[str(B/p)for p in TESTS]+[str(fixturefile)],capture_output=True,text=True,encoding='utf8');assert r.returncode==0,(r.stdout+r.stderr)[:3000]
 return subprocess.run([str(exe)],capture_output=True,text=True,encoding='utf8')

def main():
 package,layouts,rows=read_layouts();assert len(layouts)==21 and len(rows)==57
 mapping=json.loads((O/'research/layout_control_map.json').read_text(encoding='utf8'))
 assert {(r['layout'],int(r['control_id'],0),r['property'],r['source'])for r in mapping['rows']}=={(r['layout'],r['control_id'],r['property'],r['source'])for r in rows}
 source=(B/PRODUCTION[1]).read_text(encoding='utf8');parsed=[]
 for name,body in re.findall(r'\{"(Elanvr\.OpenForBusiness\.[^"]+)",new Entry\[\]\{(.*?)\}\}',source,re.S):
  for cid,tip,text in re.findall(r'new Entry\((0x[0-9a-fA-F]+)u,(true|false),("(?:[^"\\]|\\.)*")\)',body):parsed.append((name,int(cid,0),'TooltipText'if tip=='true'else'Caption',json.loads(text)))
 assert set(parsed)=={(r['layout'],r['control_id'],r['property'],r['source'])for r in rows},'Production map differs from actual packaged initial labels'
 generated=fixture(layouts,rows);r=run('production',generated);assert r.returncode==0,(r.stdout+r.stderr)[:3000]
 negatives=[]
 variants=[('relocalize_after_data',source.replace('if(object.ReferenceEquals(root,old)&&Prepared[n].Layout==layout)return;','')),
           ('overwrite_dynamic_values',source.replace('if(!string.Equals(value,label.Source,StringComparison.Ordinal))continue;','')),
           ('retain_closed_window',source.replace('private sealed class PreparedRoot','private sealed class StrongRoot{public readonly object Target;public StrongRoot(object root){Target=root;}}\n  private sealed class PreparedRoot').replace('public readonly WeakReference Root','public readonly StrongRoot Root').replace('Root=new WeakReference(root)','Root=new StrongRoot(root)'))]
 for name,code in variants:
  bad=run(name,generated,code);assert bad.returncode!=0,'negative control passed '+name;negatives.append(dict(name=name,rejected=True,output=bad.stdout+bad.stderr))
 skin=(B/PRODUCTION[2]).read_text(encoding='utf8');oldskin=(O/'baseline/sources/src/Ts2Skin.cs').read_text(encoding='utf8')
 assert skin.replace('OFBLayoutLocalization.Prepare(root,name);','')==oldskin,'Skin contains changes beyond the initializer call'
 edits=json.loads((O/'research/layout_entrypoint_edits.json').read_text(encoding='utf8'));entrypoints=[]
 for edit in edits:
  p=B/edit['path'];current=p.read_text(encoding='utf8');assert current.count(edit['after'])==1,edit['path'];entrypoints.append(dict(path=edit['path'],sha256=sha(p),inserted=True))
 # The original migration proof is immutable and describes its own frozen after
 # snapshot. This verifier covers subsequent five initialization call insertions.
 inputs={str(B/p):sha(B/p)for p in PRODUCTION+TESTS};inputs[str(Path(__file__))]=sha(__file__)
 report=dict(status='PASS',version='0.30.0',inputs=inputs,packaged_baseline=dict(path=str(package),sha256=sha(package)),layouts=[{k:v for k,v in x.items()if k!='controls'}for x in layouts],initial_labels=len(rows),unique_literals=len({r['source']for r in rows}),entrypoints=entrypoints,skin_mask_and_layer_data_unchanged=True,negative_controls=negatives,output=r.stdout,native_game_executed=False,limits='Uses real packaged IDs/initial text and production initializer/skin code with managed window boundaries; does not execute native layout loading, glyph rendering or translated text fit.')
 (O/'layout_localization_verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8');print(r.stdout.strip());print('21 packaged layouts;57 initial labels;53 unique literals;3 negative controls rejected; original skin masks/layers unchanged.')
if __name__=='__main__':main()
