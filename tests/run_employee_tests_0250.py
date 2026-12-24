"""Production uniform compositor/dialog and native employee needs boundaries."""
from pathlib import Path
import json,subprocess,sys,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/employees_0_25_0');D=O/'tests';D.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 # Reuse existing native CAS doubles; production model fields match GAME builds.
 native=(B/'tests/ClothingCollectionTests.cs').read_text(encoding='utf8')
 native=native[native.index('namespace Sims3.SimIFace'):]
 native='using System;using System.Collections;using System.Collections.Generic;using Elanvr.OpenForBusiness;using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;'+native
 native=native.replace('Athletic,Outerwear,Special}', 'Athletic,Outerwear,Special,Career}')
 native=native.replace('public Sim CreatedSim;', 'public Sim CreatedSim;public object AssignedRole;public Sims3.Gameplay.Core.Lot LotHome=new Sims3.Gameplay.Core.Lot();public int Instantiations;public Sim Instantiate(Sims3.Gameplay.Core.Lot lot){Instantiations++;return new Sim(this){IsSelectable=false,LotCurrent=lot};}')
 native=native.replace('public bool IsDead,IsEP11Bot;','public bool IsDead,IsEP11Bot,IsUsingMaternityOutfits;public bool TeenOrAbove=true;')
 native=native.replace('public int GetOutfitCount(OutfitCategories','public ArrayList GetOutfits(OutfitCategories c,bool maternity){return GetOutfits(c);}public void RemoveOutfit(OutfitCategories c,int n,bool remove,bool maternity){RemoveOutfit(c,n,remove);}public int GetOutfitCount(OutfitCategories')
 native=native.replace('public bool IsSelectable=true,HasBeenDestroyed;','public bool IsSelectable=true,HasBeenDestroyed,IsSleeping,Owner;public string FullName="Empleado";public Sims3.Gameplay.Core.Lot LotCurrent;public Motives Motives=new Motives();public Mood MoodManager=new Mood();public Occupation Occupation;')
 native=native.replace('if(outfit==null)return false;SwitchToOutfitWithoutSpin','if(outfit==null||RejectExactSwap)return false;SwitchToOutfitWithoutSpin')
 native=native.replace('public static bool Ready;', 'public static bool Ready;public static void Bind(Sim sim){}')
 native=native.replace('public int ClothingSystemChoice;','public List<BusinessData> Businesses=new List<BusinessData>();public int ClothingSystemChoice;')
 native=native.replace('public static SaveData Data=new SaveData();','public static SaveData Data=new SaveData();public static Sim OwnerSim;public static TalentData Talent=new TalentData();public static bool Owns(Sim sim,BusinessData b){return sim.Owner;}public static Sim Owner(BusinessData b){return OwnerSim;}public static TalentData Talents(ulong id){return Talent;}')
 (D/'CASBoundary.cs').write_text(native,encoding='utf8')
 ui=(B/'tests/ClothingUiNativeDoubles.cs').read_text(encoding='utf8').replace('enum ThumbnailCamera{Body}','enum ThumbnailCamera{Body,BustCam,Side}').replace('0xd0fb9000','0xd0fba000').replace('"assets/"+layout','@"D:\\TS3_Modding_Build\\OFB\\employees_0_25_0\\ui\\"+layout')
 ui=ui.replace('mModalDialogWindow.Children[c.ID]=c;}}', 'mModalDialogWindow.Children[c.ID]=c;}foreach(WindowBase c in mModalDialogWindow.Children.Values)c.Z=-c.Z;}')
 (D/'UIBoundary.cs').write_text(ui,encoding='utf8')
 model=(B/'src/BusinessModel.cs').read_text(encoding='utf8').replace('#if GAME\n        public List<ClothingGarment> Parts=new List<ClothingGarment>();\n#endif','public List<ClothingGarment> Parts=new List<ClothingGarment>();')
 (D/'BusinessModel.cs').write_text(model,encoding='utf8')
 session=(B/'src/BusinessSession.cs').read_text(encoding='utf8');start=session.index('        private void TickWorkers(');end=session.index('                // Breaks remain paid',start);prefix=session[start:end]+'PrefixReached++;}}'
 (D/'WorkerRecoveryPrefix.cs').write_text('using Sims3.Gameplay.Actors;using Sims3.Gameplay.CAS;using Sims3.Gameplay.Core;namespace Elanvr.OpenForBusiness{public partial class BusinessSession{public BusinessData Business;public Lot Lot;public int PrefixReached,ReleaseCalls;private void ReleaseWorker(ulong id){ReleaseCalls++;}public void TestRecovery(){TickWorkers(100,1);}'+prefix+'}}',encoding='utf8')
 dialog=(B/'src/ClothingCollectionDialog.cs').read_text(encoding='utf8');start=dialog.index(' public sealed class GarmentThumbnails{');thumbs=dialog[start:dialog.index(' public sealed class ClothingCollectionDialog:',start)]
 (D/'GarmentThumbnails.cs').write_text(dialog[:dialog.index('namespace')]+'namespace Elanvr.OpenForBusiness{'+thumbs+'}',encoding='utf8')
 files=[D/'GarmentThumbnails.cs',D/'WorkerRecoveryPrefix.cs',D/'CASBoundary.cs' ,D/'UIBoundary.cs',D/'BusinessModel.cs',B/'build/ClothingCollectionProductionMembers.cs']+[B/p for p in ['tests/EmployeeNativeTests0250.cs','src/ClothingCollection.cs','src/ClothingRules.cs','src/ClothingDelivery.cs','src/Transaction.cs','src/EmployeeUniforms.cs','src/BusinessUniformDialog.cs','src/EmployeeNeeds.cs','src/EmployeeNeedsRules.cs','src/SignRules.cs']]
 exe=D/'EmployeeNativeTests.exe';r=subprocess.run([r'C:\Windows\Microsoft.NET\Framework\v3.5\csc.exe','/nologo',f'/out:{exe}']+[str(p)for p in files],capture_output=True,text=True);print(r.stdout,r.stderr)
 if r.returncode:raise SystemExit(r.returncode)
 r=subprocess.run([str(exe),str(O/'oracle.tsv')],cwd=B,capture_output=True,text=True);print(r.stdout,r.stderr)
 report=dict(status='PASS'if r.returncode==0 else'FAIL',exit_code=r.returncode,stdout=r.stdout,stderr=r.stderr,native_game_executed=False,sources={p.relative_to(B).as_posix():sha(p)for p in files if p.is_relative_to(B)},worker_source_sha256=sha(B/'src/BusinessSession.cs'),asset_manifest_sha256=sha(O/'manifest.json'),oracle_sha256=sha(O/'oracle.tsv'))
 (O/'tests.json').write_text(json.dumps(report,indent=2),encoding='utf8');raise SystemExit(r.returncode)
if __name__=='__main__':main()
