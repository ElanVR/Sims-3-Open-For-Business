from pathlib import Path
p=Path(__file__).resolve().parents[1]/'tests/CustomerBasketTests.cs';t=p.read_text(encoding='utf8')
changes={
'public struct Vector3{public float x,y,z;}':'public struct Vector3{public float x,y,z;public static Vector3 Invalid=new Vector3();}',
'public static bool PickUp(Sim sim,GameObject obj){sim.Hand=obj;return true;}':'public static bool PickUp(Sim sim,GameObject obj){sim.Hand=obj;return true;}public static bool PutDownOnSpot(Sim sim,Vector3 p,Vector3 f,object callback,uint id){sim.Hand.UnParent();sim.Hand=null;return true;}',
'public class Queue{public int Added;public bool Add(object o){Added++;return true;}}':'public class Queue{public int Added;public List<Sims3.Gameplay.Interactions.InteractionInstance> InteractionList=new List<Sims3.Gameplay.Interactions.InteractionInstance>();public bool Add(Sims3.Gameplay.Interactions.InteractionInstance o){Added++;InteractionList.Add(o);return true;}}',
'public class InteractionDefinition{public object CreateInstance(object target,object actor,InteractionPriority p,bool a,bool b){return this;}}':'public class InteractionInstance{}public class InteractionDefinition{public virtual InteractionInstance CreateInstance(object target,object actor,InteractionPriority p,bool a,bool b){return new InteractionInstance();}}',
'public abstract class InteractionDefinition<A,T,I>:InteractionDefinition{':'public abstract class InteractionDefinition<A,T,I>:InteractionDefinition where I:InteractionInstance,new(){public override InteractionInstance CreateInstance(object target,object actor,InteractionPriority p,bool a,bool b){return new I();}',
'public abstract class Interaction<A,T>{protected A Actor;protected T Target;':'public abstract class Interaction<A,T>:InteractionInstance{protected A Actor;protected T Target;protected InteractionDefinition InteractionDefinition;',
'public static class Bootstrap{public static bool Ready=true;}':'public static class Bootstrap{public static bool Ready=true;public static int Generation;}',
'public static class BusinessSession{public static bool Busy;public static bool HasPendingInteraction(Sim s){return Busy;}}':'public class BusinessSession{public static bool Busy;public static bool HasPendingInteraction(Sim s){return Busy;}public void Remove(VisitData v,bool home){}}',
'public static class Market{public static int Returned;':'public static class Market{public static BusinessSession Session(BusinessData b,bool create){return new BusinessSession();}public static int Returned;',
'public Sim Sim;public bool Completed;':'public Sim Sim;public CustomerBrain Shopping=new CustomerBrain();public bool Completed;',
'public bool HasBeenDestroyed,InWorld;':'public bool HasBeenDestroyed,InWorld;',
'public class Sim:GameObject{public GameObject Hand;':'public class Sim:GameObject{public bool IsSelectable;public GameObject Hand;',
'public class StockData{}':'public class StockData{}public static class CustomerBehaviour{public static CustomerBrain Brain(VisitData v){return v.Shopping;}}public static class CustomerReview{public static void EndActivity(VisitData v){}}',
}
for old,new in changes.items():assert old in t,old[:60];t=t.replace(old,new)
p.write_text(t,encoding='utf8')
