using System;using System.Collections.Generic;
[Flags]public enum CASAgeGenderFlags{None=0,Child=1,Adult=2,Elder=4,AgeMask=7,Male=8,Female=16,Human=32,Cat=64,Dog=128,LittleDog=256,SpeciesMask=480}
public enum Species{human,cat,dog,littleDog}public enum DriverRequestFlags{kInterrupt}public enum TraitNames{}public enum BuffNames{}public enum MoodFlavor{}
public static class CASLogic{public static CASAgeGenderFlags AgeFromFlags(CASAgeGenderFlags f){return f;}}
public sealed class StateMachineClient
{
 public static bool Missing;public static int Acquisitions;public static StateMachineClient Last;
 public List<string> Calls=new List<string>();
 public static StateMachineClient Acquire(object owner,string name){Acquisitions++;if(Missing)return null;Last=new StateMachineClient();Last.Calls.Add("Acquire:"+name);return Last;}
 public void AddInterest<T>(){Calls.Add("Interest:"+typeof(T).Name);}public void SetActor(string actor,object owner){Calls.Add("Actor:"+actor);}
 public void SetParameter(string p,Species v){Calls.Add(p+":"+v);}public void SetParameter(string p,CASAgeGenderFlags v){Calls.Add(p+":"+v);}public void SetParameter(string p,bool v){Calls.Add(p+":"+v);}
 public void EnterState(string actor,string state){Calls.Add("Enter:"+state);}public void RequestState(bool yield,string actor,string state){Calls.Add("Request:"+state+":"+yield);}public void RequestState(bool yield,string actor,string state,DriverRequestFlags f){Calls.Add("Request:"+state+":"+yield+":"+f);}
}
public sealed class Model
{
 private StateMachineClient mDriver;
 /* START_IDLE */
}
class PetPreviewTests0320
{
 static int checks;static void Check(bool v,string why){checks++;if(!v)throw new Exception(why);}
 static void Main()
 {
  foreach(CASAgeGenderFlags s in new[]{CASAgeGenderFlags.Cat,CASAgeGenderFlags.Dog,CASAgeGenderFlags.LittleDog})foreach(CASAgeGenderFlags a in new[]{CASAgeGenderFlags.Child,CASAgeGenderFlags.Adult,CASAgeGenderFlags.Elder})foreach(CASAgeGenderFlags g in new[]{CASAgeGenderFlags.Male,CASAgeGenderFlags.Female}){
   Model m=new Model();m.StartIdle(s|a|g);List<string> c=StateMachineClient.Last.Calls;string name=s==CASAgeGenderFlags.Cat?"cat":s==CASAgeGenderFlags.Dog?"dog":"littleDog";
   Check(string.Join("|",c.ToArray())=="Acquire:cas|Actor:x|x:Species:"+name+"|x:age:"+a+"|SitPosture:False|Enter:Enter|Request:BodyLoops:False","pet follows native CAS species/age/standing body loop");
   int count=StateMachineClient.Acquisitions;m.StartIdle(s|a|g);Check(StateMachineClient.Acquisitions==count,"repeat call does not allocate another driver");
  }
  Model human=new Model();human.StartIdle(CASAgeGenderFlags.Human|CASAgeGenderFlags.Adult|CASAgeGenderFlags.Female);
  Check(string.Join("|",StateMachineClient.Last.Calls.ToArray())=="Acquire:cas|Interest:TraitNames|Interest:BuffNames|Interest:MoodFlavor|Actor:x|x:Species:human|x:age:Adult|Enter:standing|Request:standing:False:kInterrupt","existing human contract unchanged");
  StateMachineClient.Missing=true;new Model().StartIdle(CASAgeGenderFlags.Cat|CASAgeGenderFlags.Adult);Check(true,"missing driver returns safely");
  Console.WriteLine("Pet preview: "+checks+" checks; actual StartIdle method with doubled driver boundary");
 }
}
