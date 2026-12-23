from pathlib import Path
import subprocess,json,hashlib
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/service_staff_0_31_0/tests');C='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def main():
 # Native definitions must be in a distinct assembly: production classification
 # deliberately exempts the mod's shopping/service definitions by assembly.
 code=(B/'tests/SaleUseNativeBoundary.cs').read_text(encoding='utf8')
 code=code.replace('public class InteractionPriority{}','public enum InteractionPriorityLevel{Autonomous,UserDirected}public class InteractionPriority{public InteractionPriorityLevel Level;}')
 code=code.replace('public InteractionDefinition InteractionDefinition;public InteractionInstanceParameters Clone','public IActor Actor;public IGameObject Target;public bool Autonomous,UserDirected;public InteractionDefinition InteractionDefinition;public InteractionInstanceParameters Clone')
 code=code.replace('public IGameObject Target;public InteractionDefinition InteractionDefinition;}','public IGameObject Target;public bool Autonomous;public InteractionInstanceParameters Parameters;public InteractionPriority Priority=new InteractionPriority();public InteractionInstanceParameters GetInteractionParameters(){return Parameters;}public InteractionPriority GetPriority(){return Priority;}public InteractionDefinition InteractionDefinition;}')
 code=code.replace('public class Lot{public List','public class Lot{public bool IsCommunityLot;public List')
 code=code.replace('public bool HasBeenDestroyed,InWorld=true;','public ulong ObjectId;public bool HasBeenDestroyed,InWorld=true;')
 code=code.replace('public Queue InteractionQueue=new Queue();','public Sims3.Gameplay.CAS.Household Household;public Sims3.Gameplay.CAS.SimDescription SimDescription;public Sims3.Gameplay.Interactions.InteractionInstance CurrentInteraction;public Sims3.Gameplay.ActorSystems.InteractionQueue InteractionQueue=new Sims3.Gameplay.ActorSystems.InteractionQueue();')
 code+='''namespace Sims3.Gameplay.CAS{public class Household{public static Household ActiveHousehold;public List<SimDescription> SimDescriptions=new List<SimDescription>();}public class SimDescription{public ulong SimDescriptionId;public bool TeenOrAbove=true;public Sims3.Gameplay.Actors.Sim CreatedSim;}}
 namespace Sims3.Gameplay.Objects.Electronics{public class Computer:Sims3.Gameplay.Abstracts.GameObject{}}
 namespace Sims3.Gameplay.Objects.Miscellaneous{public class Guitar:Sims3.Gameplay.Abstracts.GameObject{}public class Book:Sims3.Gameplay.Abstracts.GameObject{}public class Bookcase:Sims3.Gameplay.Abstracts.GameObject{}public class Homework:Sims3.Gameplay.Abstracts.GameObject{}}
 namespace Sims3.Gameplay.Interactions{public class ReadBook:NativeDefinition{}public class DoHomework:NativeDefinition{}}
 namespace Sims3.Gameplay.Core{public class GoHome:Sims3.Gameplay.Interactions.InteractionInstance{}}
 namespace Sims3.Gameplay.ActorSystems{public class InteractionQueue{public delegate void QueueChangedCallback();public event QueueChangedCallback QueueChanged;public List<Sims3.Gameplay.Interactions.InteractionInstance> InteractionList=new List<Sims3.Gameplay.Interactions.InteractionInstance>();public void Add(Sims3.Gameplay.Interactions.InteractionInstance a){InteractionList.Add(a);if(QueueChanged!=null)QueueChanged();}public void CancelInteraction(Sims3.Gameplay.Interactions.InteractionInstance a,bool unused){InteractionList.Remove(a);if(QueueChanged!=null)QueueChanged();}}}
 '''
 native=O/'BusinessUseNativeBoundary.cs';native.write_text(code,encoding='utf8');dll=O/'BusinessUseNativeBoundary.dll';exe=O/'BusinessUseRulesTests.exe'
 for args in[[C,'/nologo','/target:library','/out:'+str(dll),str(native)],[C,'/nologo','/reference:'+str(dll),'/out:'+str(exe),str(B/'modules/core/business/BusinessUseRules.cs'),str(B/'tests/BusinessUseRulesTests.cs')],[str(exe)]]:
  p=subprocess.run(args,capture_output=True,text=True);print(p.stdout,p.stderr);assert p.returncode==0
 (O/'business_use.json').write_text(json.dumps(dict(result='PASS',output=p.stdout,native_game_tested=False,sources={str(f.relative_to(B)):hashlib.sha256(f.read_bytes()).hexdigest()for f in[B/'modules/core/business/BusinessUseRules.cs',B/'tests/BusinessUseRulesTests.cs',B/'tools/verify_business_use_0310.py']}),indent=2),encoding='utf8')
if __name__=='__main__':main()
