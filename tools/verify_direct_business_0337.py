"""Production hiring/stock controllers, native marker anchor and original assets."""
from pathlib import Path
import sys,json,subprocess,hashlib,math,struct
B=Path(__file__).resolve().parents[1];sys.path[:0]=[str(B/'tools'),str(B)]
O=Path('D:/TS3_Modding_Build/OFB/direct_business_0_33_7');T=O/'tests';CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def load(p):return json.loads(Path(p).read_text(encoding='utf-8-sig'))
def dump(p,v):p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(v,indent=2,ensure_ascii=False),encoding='utf8')
def method(s,n):
 a=s.index(n);z=s.index('{',a)+1;depth=1
 while depth:depth+=(s[z]=='{')-(s[z]=='}');z+=1
 return s[a:z]
def run(args):
 r=subprocess.run(list(map(str,args)),cwd=B,capture_output=True,text=True,encoding='utf8',errors='replace');assert r.returncode==0,r.stdout+r.stderr;return r.stdout
def controllers():
 s=(B/'src/Interactions.cs').read_text(encoding='utf8');stock=s[s.index('    public sealed class StockControl:'):s.index('    public sealed class Browse:')];market=(B/'src/Market.cs').read_text(encoding='utf8');recruit=(B/'src/EmployeeRecruitment.cs').read_text(encoding='utf8');price=(B/'src/PetPriceDialog.cs').read_text(encoding='utf8');host=T/'DirectProduction.cs';host.write_text('using System;using System.Collections.Generic;using Sims3.Gameplay.Actors;using Sims3.Gameplay.Abstracts;using Sims3.Gameplay.Core;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Interactions;using Sims3.Gameplay.Objects.ElanvrBusiness;using Sims3.SimIFace;using Sims3.UI;namespace Elanvr.OpenForBusiness{'+stock+'public static partial class Market{'+method(market,'public static bool Hire(')+'}public static partial class EmployeeRecruitment{'+method(recruit,'public static bool Eligible(')+'}public partial class PetPriceDialog{'+''.join(method(price,n)for n in ['private bool Current','public static bool ShowStock(','private static bool ShowCore(','public static TicketPriceChoice ForStock('])+'}public static partial class BusinessPresentation{'+method((B/'src/BusinessPresentation.cs').read_text(encoding='utf8'),'public static int BandPercent(')+'}public static partial class BusinessRules{'+method((B/'src/BusinessModel.cs').read_text(encoding='utf8'),'public static int Price(')+'}}',encoding='utf8')
 files=[host,B/'tests/DirectBusinessTests0337.cs',B/'src/EmployeeHire.cs',B/'src/TicketPriceRules.cs'];exe=T/'DirectBusiness.exe';run([CSC,'/nologo','/out:'+str(exe)]+files);output=run([exe]);negative=[]
 for name,file,old,new in [('threshold',B/'src/EmployeeHire.cs','Liking>=10','Liking>10'),('duplicate_relationship',B/'src/EmployeeHire.cs','UpdateLiking(accepted?10:-4)','UpdateLiking(accepted?18:-9)'),('ignore_profile_cancel',B/'src/EmployeeHire.cs','if(!confirm||generation!=Bootstrap.Generation','if(false||generation!=Bootstrap.Generation'),('stale_price',host,'Generation==Bootstrap.Generation','true'),('remove_unpaid',host,'if(InBasket(stock))return false;','if(false)return false;')]:
  original=file.read_text(encoding='utf8');assert old in original,name;p=T/(name+'.cs');p.write_text(original.replace(old,new),encoding='utf8');sources=[p if f==file else f for f in files];binary=T/(name+'.exe');run([CSC,'/nologo','/out:'+str(binary)]+sources);assert subprocess.run([str(binary)],capture_output=True).returncode!=0,name;negative.append(name)
 dump(T/'controllers.json',dict(status='PASS',output=output,negative_controls=negative,native_game_executed=False,sources={str(p):sha(p)for p in files}));print(output)
def marker():
 files=[B/'src/EmployeeMarkers.cs',B/'tests/EmployeeSphereTests.cs'];exe=T/'EmployeeSphere.exe';run([CSC,'/nologo','/out:'+str(exe)]+files);output=run([exe]);native=(O/'research/NativePlumbBob.cs').read_text(encoding='utf-8-sig');source=files[0].read_text(encoding='utf8');assert 'Sim.ContainmentSlots.RightCarry' in native and 'new Vector3(0.097f, 1.58f, -0.113f)'in native;assert 'AttachToBone'not in source and '"b__Head__"'not in source and 'RightCarry,false,false,ref offset'in source;old=(O/'baseline/src/EmployeeMarkers.cs').read_text(encoding='utf8');assert method(old,'public void SetMood(')==method(source,'public void SetMood(');dump(T/'marker.json',dict(status='PASS',output=output,native_game_executed=False,source=sha(files[0]),original_models_and_morale_unchanged=True));print(output)
def offer_ui():
 # Reuse the real modal/layout/native-career boundary in a separate output
 # directory. Historical evidence and original regression expectations remain.
 directory=T/'offer_ui';directory.mkdir(exist_ok=True);program=(B/'tests/HiringCareerTests.cs').read_text(encoding='utf8');extra='''
  SimDescription.All.Clear();BusinessData direct=new BusinessData{World=1,OwnerHouseholdId=1};Registry.Data.Businesses.Add(direct);SimDescription specific=New(65000);TalentData initialized=Registry.Talents(specific.SimDescriptionId);initialized.RecruitmentBadgesInitialized=true;initialized.EnsureBadges();int beforeDraws=RandomUtil.Calls;
  ModalDialog.OnStart=delegate(WindowBase root){Check(((Text)C(root,0x50)).Caption==specific.FullName&&C(root,0x10).Visible&&!C(root,0x11).Visible,"direct offer contains only the selected Sim");Check(((Button)C(root,1)).Enabled,"specific offer starts selected for confirmation");Check(!BusinessDialog.OfferJob(new Sim(),direct,specific),"nested offer blocked while modal active");((Button)C(root,1)).Press();};
  Check(BusinessDialog.OfferJob(new Sim(),direct,specific),"real profile confirms exact target");Check(RandomUtil.Calls==beforeDraws&&Market.EmployeeCount(direct)==0,"direct modal neither resamples neighborhood nor commits contract before animation");
  ModalDialog.OnStart=delegate(WindowBase root){((Button)C(root,2)).Press();};Check(!BusinessDialog.OfferJob(new Sim(),direct,specific),"real profile cancellation returns false");specific.YoungAdultOrAbove=false;specific.IsTeen=true;Check(EmployeeRecruitment.Eligible(direct,specific),"real recruitment includes housed teens like TS2");specific.IsTeen=false;Check(!EmployeeRecruitment.Eligible(direct,specific),"real recruitment excludes children");
''';assert '  Console.WriteLine(checks+'in program;test=directory/'HiringOfferUI.cs';test.write_text(program[:program.index(' static void Main(')]+ ' static void Main(string[] args){ModalDialog.HireLayout=args[1];'+extra+'Console.WriteLine(checks+\" specific-Sim profile UI assertions; real modal/controller and native boundary doubles.\");}}',encoding='utf8')
 code=(B/'tests/run_hiring_career_tests.py').read_text(encoding='utf8');old='D:/TS3_Modding_Build/OFB/hiring_0_23_3';code=code.replace("O=Path('"+old+"')","O=Path('"+directory.as_posix()+"')").replace("native=O/'api'","native=Path('"+old+"/api')").replace("B/'tests/HiringCareerTests.cs'","Path('"+test.as_posix()+"')").replace("host.write_text(boundary,encoding='utf8')","host.write_text(boundary+'namespace Elanvr.OpenForBusiness{public class ClothingGarment{}}',encoding='utf8')");code=code.replace('sources=[',"sources=[B/'tests/HiringOfferUiBoundary0337.cs',").replace('using Sims3.Gameplay.CAS;using Sims3.Gameplay.Skills;','using Sims3.SimIFace;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Skills;');script=directory/'run_offer_ui.py';script.write_text(code,encoding='utf8');namespace={'__file__':str(B/'tests/run_hiring_career_tests.py'),'__name__':'direct_offer_ui_verification'};exec(compile(code,str(script),'exec'),namespace);namespace['main']();report=load(directory/'tests.json');assert report['exit_code']==0;dump(T/'offer_ui.json',dict(status='PASS',output=report['output'],native_game_executed=False,layout_and_controls_executed=True,report=str(directory/'tests.json')))
def assets():
 import build_trade_animations
 from clip_verify import read_clip
 from s3py.animation import ClipResource
 import io
 m=load(O/'scene/manifest.json');assert len(m['resources'])==6 and len(m['clips'])==4 and m['paired_distance_m']==1
 for r in m['resources']:assert sha(O/'scene'/r['file'])==r['sha256']
 durations={r['name'].removesuffix('_anim'):r for r in m['source_assets']};frames=0
 for c in m['clips']:
  assert not c['deferred_ik'];r=durations[c['source']];p=read_clip((O/'scene'/c['file']).read_bytes());assert math.isclose(p['dt'],1/30,abs_tol=1e-8)and p['frames']==math.ceil(r['duration_ms']*.03)+1;assert c['max_foot_error_m']<1e-4;frames+=p['frames'];clip=ClipResource();clip.read(io.BytesIO((O/'scene'/c['file']).read_bytes()));assert clip.actor_name==('x'if c['source'].endswith('employer')else'y')
 for r in m['resources']:
  if r['type']!=0x02d5df13:continue
  raw=(O/'scene'/r['file']).read_bytes()
  for pos,length in build_trade_animations.rcol_chunks(raw):
   if raw[pos:pos+4]==b'Play':assert struct.unpack_from('<I',raw,pos+92)[0]==5 and struct.unpack_from('<f',raw,pos+108)[0]==0
 maxerror=max(r['max_error_m']for r in m['ik_metrics']);dump(T/'assets.json',dict(status='PASS',clips=4,graphs=2,frames=frames,all_self_partner_spaces_resolved=True,max_source_ik_error_m=maxerror,native_game_executed=False,limits=['Native contact, blending, audio and height/morph variants not visually verified.']));print('PASS:4 original OfferJob clips,2 finite paired graphs;',frames,'frames; IK error recorded:',maxerror)
def localization():
 from build_localization_stbl_0300 import read_table
 from dbpf import read_index,read_resource
 m=load(O/'localization_manifest.json');assert len(m['resources'])==23 and len(m['messages'])==6;oldpkg=O/'baseline/Elanvr_OpenForBusiness_TS3.package';old={e[:3]:e for e in read_index(oldpkg)};allowed={int(r['key'],16)for r in m['messages']}
 for r in m['resources']:
  before=read_table(read_resource(oldpkg,old[r['type'],r['group'],r['instance']]));after=read_table((O/r['file']).read_bytes());assert all(after[k]==v for k,v in before.items()if k not in allowed)
  for k in allowed:assert k in after and after[k].strip()
 assert (B/'src/OFBLocalization.cs').read_text(encoding='utf8').split('  private static ulong Key(')[0]==(O/'baseline/src/OFBLocalization.cs').read_text(encoding='utf8').split('  private static ulong Key(')[0];dump(T/'localization.json',dict(status='PASS',locales=23,messages=6,numeric_runtime_unchanged=True));print('PASS:23locales, original hiring dialogue and unchanged numeric localization runtime.')
def main():
 T.mkdir(exist_ok=True);controllers();marker();offer_ui();assets();localization();reports=[T/(n+'.json')for n in ['controllers','marker','offer_ui','assets','localization']];dump(T/'focused_verification.json',dict(status='PASS',reports={str(p):sha(p)for p in reports},native_game_executed=False))
if __name__=='__main__':main()
