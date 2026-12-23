from pathlib import Path
import subprocess,concurrent.futures,json
BASE=Path(__file__).resolve().parents[1]; SHARED=BASE.parent/'ambitions'
OUT=BASE/'research/ts3';OUT.mkdir(parents=True,exist_ok=True)
classes={
'Sims3GameplaySystems.dll':[
'Sims3.Gameplay.RealEstate.RealEstateManager','Sims3.Gameplay.RealEstate.PropertyData','Sims3.Gameplay.RealEstate.RealEstateData',
'Sims3.Gameplay.Core.Lot','Sims3.Gameplay.Abstracts.GameObject','Sims3.Gameplay.Abstracts.ShoppingModel','Sims3.Gameplay.Abstracts.ShoppingUIItem',
'Sims3.Gameplay.Autonomy.Situation','Sims3.Gameplay.Autonomy.RootSituation','Sims3.Gameplay.Autonomy.Check','Sims3.Gameplay.CAS.SimDescription',
'Sims3.Gameplay.Core.Inventory','Sims3.Gameplay.Utilities.GlobalFunctions','Sims3.Gameplay.Core.Household',
'Sims3.Gameplay.ActorSystems.Motives','Sims3.Gameplay.Utilities.SimClock','Sims3.Gameplay.EventSystem.EventTypeId'],
'Sims3GameplayObjects.dll':[
'Sims3.Gameplay.Objects.Register.ShoppingRegister','Sims3.Gameplay.Objects.Register.ConsignmentRegister',
'Sims3.Gameplay.Objects.Miscellaneous.Shopping.ShoppingPedestal','Sims3.Gameplay.Objects.Miscellaneous.Shopping.ClothingPedestal',
'Sims3.Gameplay.Objects.HobbiesSkills.StylingStation','Sims3.Gameplay.Objects.Appliances.BaristaBar',
'Sims3.Gameplay.Objects.HobbiesSkills.InventingWorkbench','Sims3.Gameplay.Objects.HobbiesSkills.ToyMakingBench',
'Sims3.Gameplay.Objects.HobbiesSkills.SculptingStation','Sims3.Gameplay.Objects.HobbiesSkills.BotMakingStation'],
'Sims3StoreObjects.dll':[
'Sims3.Store.Objects.ShoppingRegister','Sims3.Store.Objects.IndustrialOven'],
'UI.dll':['Sims3.UI.ObjectPickerDialog','Sims3.UI.ObjectPicker','Sims3.UI.ShoppingDialog','Sims3.UI.TwoButtonDialog','Sims3.UI.StringInputDialog','Sims3.UI.SimpleMessageDialog','Sims3.UI.ModalDialog']}
def run(task):
 dll,t=task
 p=subprocess.run([str(SHARED/'tools/ilspycmd.exe'),'--disable-updatecheck','-lv','CSharp3','-r',str(SHARED/'local'),'-t',t,str(SHARED/'local'/dll)],capture_output=True,encoding='utf-8',timeout=150)
 if p.returncode:return dict(type=t,error=p.stderr[-600:])
 (OUT/(t+'.cs')).write_text(p.stdout,encoding='utf-8')
 return dict(type=t,assembly=dll,lines=len(p.stdout.splitlines()))
with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
 results=list(pool.map(run,[(dll,t)for dll,ts in classes.items()for t in ts]))
(OUT/'inventory.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
for r in results:print(r,flush=True)
