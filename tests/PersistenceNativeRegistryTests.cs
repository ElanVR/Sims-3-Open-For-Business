// The shipped assembly and installed SimIFace execute in a fresh CLR process.
// Static-root admission is the native scanner contract; IsFieldSerializable is
// invoked from the actual installed native assembly. Graph XML is an explicit
// managed reference-writer boundary, not TS3's .nhd format or renderer.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Xml;

class PersistenceNativeRegistryTests
{
    static string refs;
    static Assembly mod,native;
    static int checks;
    static BindingFlags StaticFields=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;
    static BindingFlags InstanceFields=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static Type T(string name){return mod.GetType("Elanvr.OpenForBusiness."+name,true);}
    static object New(string name){return Activator.CreateInstance(T(name));}
    static FieldInfo F(object target,string name){return target.GetType().GetField(name,InstanceFields);}
    static object Get(object target,string name){return F(target,name).GetValue(target);}
    static void Set(object target,string name,object value){F(target,name).SetValue(target,value);}
    static IList List(object target,string name){return (IList)Get(target,name);}
    static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL: "+label);checks++;}
    static Assembly Resolve(object sender,ResolveEventArgs args)
    {string path=Path.Combine(refs,new AssemblyName(args.Name).Name+".dll");return File.Exists(path)?Assembly.LoadFrom(path):null;}
    static FieldInfo RegistryField{get{return T("Registry").GetField("sData",StaticFields);}}
    static object Data{get{return T("Registry").GetProperty("Data").GetValue(null,null);}}
    static void Clear(){T("Registry").GetMethod("Clear").Invoke(null,null);}
    static List<FieldInfo> Roots()
    {
        List<FieldInfo> result=new List<FieldInfo>();
        Type marker=native.GetType("Sims3.SimIFace.PersistableStaticAttribute",true);
        // Exact outer gate in native PersistStatic.GameplayInitialize: fields
        // cannot compensate for the absent marker on their owning assembly.
        if(mod.GetCustomAttributes(marker,true).Length==0)return result;
        Type scanner=native.GetType("Sims3.SimIFace.PersistStatic",true);
        scanner.GetField("MainMenuLoading",StaticFields).SetValue(null,true);
        MethodInfo admit=scanner.GetMethod("IsFieldSerializable",BindingFlags.NonPublic|BindingFlags.Static);
        foreach(Type type in mod.GetTypes())foreach(FieldInfo field in type.GetFields(StaticFields))
            if((bool)admit.Invoke(null,new object[]{field}))result.Add(field);
        return result;
    }
    static object Key(ulong instance,uint type,uint group)
    {return Activator.CreateInstance(native.GetType("Sims3.SimIFace.ResourceKey",true),new object[]{instance,type,group});}
    static object Fixture(int variant)
    {
        object data=New("SaveData");
        Set(data,"BusinessCollectionId",(ulong)(987000+variant));Set(data,"BusinessCollectionPresetSchema",3);
        Set(data,"ClothingSystemChoice",1);Set(data,"ClothingOutfitSerial",(ulong)(3100+variant));
        for(int n=0;n<5;n++){
            object b=New("BusinessData");
            Set(b,"World",n==4?4:2);Set(b,"LotId",(ulong)(100+n+variant*1000));
            Set(b,"OwnerHouseholdId",(ulong)(n==0||n==4?10+variant:99));Set(b,"OwnerSimId",(ulong)(n==0||n==4?11+variant:0));
            Set(b,"Name","Negocio "+n+" / partida "+variant);Set(b,"Open",n!=4);Set(b,"StaffOnDuty",n!=4);
            Set(b,"MixedServicesVersion",1);Set(b,"PublicClothing",n==1);Set(b,"PublicRestaurant",n==2);Set(b,"PublicSalon",n==3);
            Set(b,"Kind",Enum.ToObject(T("BusinessKind"),n==2?1:n==3?2:0));
            Set(b,"Revenue",(long)(4500+n));Set(b,"StockExpenses",1200L);Set(b,"WageExpenses",260L);Set(b,"PricePercent",140+n);
            Set(b,"AutoRestock",true);Set(b,"AutomaticHours",n==4);Set(b,"OpenHour",8);Set(b,"CloseHour",21);
            Set(b,"TicketAdmissionEnabled",n==0);Set(b,"AdmissionBaseRate",19);List(b,"AdmissionFreeList").Add(42UL);
            Set(b,"CashHistoryVersion",1);Set(b,"CashStarted",2300.0);Set(b,"CashTotal",600L);
            object cash=New("CashFlowSession");Set(cash,"Started",1000.0);Set(cash,"Total",800L);List(b,"CashSessions").Add(cash);
            object ledger=New("LedgerEntry");Set(ledger,"Minutes",2301.0);Set(ledger,"Description","Venta completada");Set(ledger,"Amount",600);List(b,"Ledger").Add(ledger);
            for(int e=0;e<(n==2?3:1);e++){
                object staff=New("StaffData");Set(staff,"SimId",(ulong)(10000+variant*100+n*10+e));
                Set(staff,"Job",Enum.ToObject(T("StaffJob"),n==2?(e==0?9:e==1?8:5):n==3?6:1));
                Set(staff,"HourlyWage",n==0?31:0);Set(staff,"UnpaidWages",13.75);Set(staff,"WorkedMinutes",105.0);
                Set(staff,"ShiftWorkedMinutes",34.0);Set(staff,"Satisfaction",93);Set(staff,"PreferredRegisterId",500UL+(ulong)n);
                Set(staff,"HasUniform",true);Set(staff,"UniformApplied",true);Set(staff,"UniformCategory",1);Set(staff,"UniformIndex",3);
                Set(staff,"UniformOutfitInstance",0x123456780000UL+(ulong)n);Set(staff,"UniformOutfitType",0x025ed6f4U);Set(staff,"UniformOutfitGroup",2U);
                Set(staff,"BusinessUniformId",3UL);Set(staff,"OnBreak",n==4);Set(staff,"BreakUntil",n==4?2450.0:0.0);
                List(b,"Employees").Add(staff);
            }
            object uniform=New("BusinessUniformData");Set(uniform,"Id",3UL);Set(uniform,"Name","Uniforme exacto");Set(uniform,"AgeGenderSpecies",0x20000020U);
            object garment=New("ClothingGarment");Set(garment,"Id",77UL);Set(garment,"Part",Key(0x10000001UL,0x034aeecbU,2U));
            Set(garment,"Preset","<preset color='rojo'/>");Set(garment,"NativePreset","<native color='rojo'/>");Set(garment,"Body",12);Set(garment,"Category",0);
            Set(garment,"AgeGenderSpecies",0x20000020U);List(uniform,"Parts").Add(garment);List(b,"Uniforms").Add(uniform);Set(b,"UniformSerial",3UL);
            object customer=New("CustomerData");Set(customer,"SimId",7000UL+(ulong)n);Set(customer,"Loyalty",450+n);Set(customer,"Purchases",4);Set(customer,"Visits",8);
            Set(customer,"LoyaltyLockUntil",2460.0);List(customer,"ConsideredProducts").Add(0x1234UL);List(b,"Customers").Add(customer);
            object debt=New("RestaurantDebt");Set(debt,"PartyId",45L);Set(debt,"DebtorHouseholdId",80UL);Set(debt,"OwnerHouseholdId",(ulong)(10+variant));
            Set(debt,"Amount",135);Set(debt,"Paid",true);Set(debt,"OwnerCredited",true);Set(Get(debt,"Receipt"),"Completed",true);Set(Get(debt,"Receipt"),"InFlight",true);
            List(b,"RestaurantDebts").Add(debt);Set(b,"RestaurantSettingsVersion",1);Set(b,"RestaurantPricePercent",125);List(b,"Menu").Add("Receta");List(b,"RestaurantMenuGuids").Add(0x00457U);
            List(data,"Businesses").Add(b);
        }
        object stock=New("StockData");Set(stock,"World",2);Set(stock,"LotId",(ulong)(100+variant*1000));Set(stock,"CatalogKey",0x87654321UL);
        Set(stock,"CustomPrice",310);Set(stock,"PricePercent",140);Set(stock,"Name","Stock conservado");Set(stock,"Value",190);Set(stock,"BoughtWholesale",true);Set(stock,"WholesalePurchaseCost",150);List(data,"Stock").Add(stock);
        object basket=New("BasketItem");Set(basket,"Stock",stock);Set(basket,"Price",310);Set(basket,"Paid",false);Set(basket,"OwnerHouseholdId",(ulong)(10+variant));Set(basket,"Refund",12);List(data,"PendingReturns").Add(basket);
        object talent=New("TalentData");Set(talent,"SimId",(ulong)(10000+variant*100));Set(talent,"BadgeSchema",1);Set(talent,"RecruitmentBadgesInitialized",true);
        Set(talent,"Experience",new float[]{333,666,999,500,100,200,300});Set(talent,"BadgeTicks",new double[]{1,2,3,4,5,6,7});Set(talent,"Perks",new int[]{1,2,3,4,5});Set(talent,"PerkPoints",2);List(data,"Talents").Add(talent);
        object pool=New("HiringPoolData");Set(pool,"World",2);Set(pool,"HouseholdId",(ulong)(10+variant));Set(pool,"Day",31L);List(pool,"Candidates").Add(10000UL);List(data,"HiringPools").Add(pool);
        object collection=New("HouseholdClothing");Set(collection,"HouseholdId",(ulong)(10+variant));Set(collection,"NextId",78UL);List(collection,"SeededSims").Add("11:32");
        // Shared garment references must remain shared across collections and uniforms.
        object shared=List(List(data,"Businesses")[0],"Uniforms")[0];shared=List(shared,"Parts")[0];List(collection,"Garments").Add(shared);
        for(int n=0;n<2;n++){object def=New("ClothingDefault");Set(def,"SimId",(ulong)(11+variant));Set(def,"Category",n==0?2:6);Set(def,"Outfit",Key(0x11110000UL+(ulong)n,0x025ed6f4U,0U));List(collection,"Defaults").Add(def);}
        List(data,"ClothingCollections").Add(collection);
        object memory=New("ClothingBoothMemory");Set(memory,"Lead",11UL);Set(memory,"Partner",12UL);Set(memory,"Time",123.0);Set(memory,"Accepted",true);List(data,"ClothingMemories").Add(memory);
        object hold=New("DisplayFoodHold");Set(hold,"World",2);Set(hold,"RemainingHours",4.5F);List(data,"DisplayFood").Add(hold);
        return data;
    }
    static void Validate(object data,int variant)
    {
        Check((ulong)Get(data,"BusinessCollectionId")==987000UL+(ulong)variant,"collection identity survives reload");
        Check((int)Get(data,"ClothingSystemChoice")==1&&(ulong)Get(data,"ClothingOutfitSerial")==3100UL+(ulong)variant,"clothing option and outfit serial survive reload");
        Check(List(data,"Businesses").Count==5,"private, clothing, restaurant, salon and other-world businesses survive reload");
        for(int n=0;n<5;n++){
            object b=List(data,"Businesses")[n];
            Check((ulong)Get(b,"LotId")==100UL+(ulong)n+(ulong)variant*1000,"lot identity survives "+n);
            Check((int)Get(b,"World")== (n==4?4:2),"world identity survives "+n);
            Check((ulong)Get(b,"OwnerHouseholdId")== (ulong)(n==0||n==4?10+variant:99),"ownership survives "+n);
            Check((bool)Get(b,"Open")== (n!=4)&&(bool)Get(b,"StaffOnDuty")== (n!=4),"open and duty state survive "+n);
            Check((bool)Get(b,"PublicClothing")== (n==1)&&(bool)Get(b,"PublicRestaurant")== (n==2)&&(bool)Get(b,"PublicSalon")== (n==3),"community service type survives "+n);
            Check((long)Get(b,"Revenue")==4500+n&&(long)Get(b,"StockExpenses")==1200&&(long)Get(b,"WageExpenses")==260,"financial balances are neither reset nor replayed "+n);
            Check((int)Get(b,"PricePercent")==140+n&&(bool)Get(b,"AutoRestock"),"business policies survive "+n);
            Check((int)Get(b,"AdmissionBaseRate")==19&&List(b,"AdmissionFreeList").Count==1,"admission rate and free list survive "+n);
            Check((long)Get(b,"CashTotal")==600&&List(b,"CashSessions").Count==1&&List(b,"Ledger").Count==1,"cash history survives "+n);
            Check(List(b,"Employees").Count==(n==2?3:1),"employee count survives without duplicates "+n);
            for(int e=0;e<List(b,"Employees").Count;e++){
                object staff=List(b,"Employees")[e];
                Check((ulong)Get(staff,"SimId")==10000UL+(ulong)variant*100+(ulong)n*10+(ulong)e,"same NPC identity retained "+n+"/"+e);
                Check(Convert.ToInt32(Get(staff,"Job"))==(n==2?(e==0?9:e==1?8:5):n==3?6:1),"same worker job retained "+n+"/"+e);
                Check((double)Get(staff,"UnpaidWages")==13.75&&(double)Get(staff,"WorkedMinutes")==105,"unpaid wage accrual retained exactly "+n+"/"+e);
                Check((ulong)Get(staff,"UniformOutfitInstance")==0x123456780000UL+(ulong)n&&(bool)Get(staff,"HasUniform"),"exact uniform reference retained "+n+"/"+e);
                Check((bool)Get(staff,"OnBreak")== (n==4)&&(double)Get(staff,"BreakUntil")== (n==4?2450:0),"employee rest state retained "+n+"/"+e);
            }
            object c=List(b,"Customers")[0];Check((int)Get(c,"Loyalty")==450+n&&(int)Get(c,"Purchases")==4&&(double)Get(c,"LoyaltyLockUntil")==2460,"loyalty and purchase history retained "+n);
            object debt=List(b,"RestaurantDebts")[0];Check((int)Get(debt,"Amount")==135&&(bool)Get(debt,"Paid")&&(bool)Get(Get(debt,"Receipt"),"Completed"),"completed restaurant receipt retained "+n);
            Check(!(bool)Get(Get(debt,"Receipt"),"InFlight"),"transient payment lock is excluded "+n);
            Check(List(b,"RestaurantMenuGuids").Count==1&&(int)Get(b,"RestaurantPricePercent")==125,"restaurant menu and price survive "+n);
            object u=List(b,"Uniforms")[0];Check((string)Get(List(u,"Parts")[0],"NativePreset")=="<native color='rojo'/>","native uniform design retained "+n);
        }
        object s=List(data,"Stock")[0];Check((int)Get(s,"CustomPrice")==310&&(int)Get(s,"WholesalePurchaseCost")==150,"stock pricing and wholesale expense survive");
        object pending=List(data,"PendingReturns")[0];Check(Object.ReferenceEquals(Get(pending,"Stock"),s),"escrow retains the exact same stock object reference");
        Check(!(bool)Get(pending,"Paid")&&(int)Get(pending,"Refund")==12,"pending return is not silently charged or refunded on load");
        object t=List(data,"Talents")[0];Check(((float[])Get(t,"Experience"))[2]==999&&((double[])Get(t,"BadgeTicks"))[6]==7,"badge levels and fractional progress survive");
        Check(((int[])Get(t,"Perks"))[4]==5&&(int)Get(t,"PerkPoints")==2,"perks survive");
        object pool=List(data,"HiringPools")[0];Check((long)Get(pool,"Day")==31&&List(pool,"Candidates").Count==1,"hiring pool survives");
        object clothing=List(data,"ClothingCollections")[0];Check((ulong)Get(clothing,"NextId")==78&&List(clothing,"SeededSims").Count==1,"clothing identity and import stamps survive");
        object uniform=List(List(data,"Businesses")[0],"Uniforms")[0];Check(Object.ReferenceEquals(List(clothing,"Garments")[0],List(uniform,"Parts")[0]),"shared garment reference identity survives");
        Check(List(clothing,"Defaults").Count==2&&(int)Get(List(clothing,"Defaults")[0],"Category")==2&&(int)Get(List(clothing,"Defaults")[1],"Category")==6,"sleepwear and underwear planned defaults remain separate");
        Check(!Get(List(clothing,"Defaults")[0],"Outfit").Equals(Get(List(clothing,"Defaults")[1],"Outfit")),"distinct native outfit keys survive");
        Check((bool)Get(List(data,"ClothingMemories")[0],"Accepted"),"fitting booth relationship memory survives");
        Check((float)Get(List(data,"DisplayFood")[0],"RemainingHours")==4.5F,"refrigerated food spoil timer survives");
    }
    static void Save(string path,bool empty,int variant)
    {
        Check(RegistryField.GetValue(null)==null,"writer process starts with no previous world registry");
        if(!empty)RegistryField.SetValue(null,Fixture(variant));
        List<FieldInfo> roots=Roots();
        XmlDocument doc=new XmlDocument();XmlElement root=doc.CreateElement("NativeStaticRoots");doc.AppendChild(root);
        Graph graph=new Graph(doc);
        foreach(FieldInfo field in roots){XmlElement item=doc.CreateElement("Root");item.SetAttribute("type",field.DeclaringType.FullName);item.SetAttribute("field",field.Name);item.AppendChild(graph.Write(field.GetValue(null)));root.AppendChild(item);}
        doc.Save(path);Clear();Check(RegistryField.GetValue(null)==null,"Quit's Registry.Clear detaches runtime root after snapshot");
        Console.WriteLine("SAVE roots="+roots.Count+" checks="+checks+" pid="+System.Diagnostics.Process.GetCurrentProcess().Id);
    }
    static void Restore(string path)
    {
        XmlDocument doc=new XmlDocument();doc.Load(path);Graph graph=new Graph(doc);
        foreach(XmlElement element in doc.DocumentElement.ChildNodes){
            Type type=mod.GetType(element.GetAttribute("type"),true);
            FieldInfo field=type.GetField(element.GetAttribute("field"),StaticFields);
            Check(Roots().Contains(field),"reader accepts only a registered native static root");
            // Exact persisted-variable read contract: Type + field name + graph
            // reference, then SetValue(null, value). This replaces the old root.
            field.SetValue(null,graph.Read((XmlElement)element.FirstChild));
        }
    }
    static void Load(string a,string b,string empty)
    {
        Check(RegistryField.GetValue(null)==null,"reader is a fresh process with no preceding writer statics");
        Check(Roots().Count==1&&Roots()[0]==RegistryField,"native scanner admits exactly Registry.sData");
        Restore(a);Check(RegistryField.GetValue(null)!=null,"saved businesses must be restored before lazy registry allocation");Validate(Data,1);
        object old=Data;Restore(b);Check(!Object.ReferenceEquals(Data,old),"loading another save replaces rather than merges the root");Validate(Data,2);
        Restore(a);Check(!Object.ReferenceEquals(Data,old),"reload produces a fresh object graph");Validate(Data,1);
        Clear();Check(RegistryField.GetValue(null)==null,"world Quit clears the active static reference");Restore(a);Validate(Data,1);
        Restore(empty);Check(RegistryField.GetValue(null)==null,"empty save clears data from the preceding save");
        Check(List(Data,"Businesses").Count==0&&List(Data,"Talents").Count==0&&List(Data,"Stock").Count==0,"new save does not inherit businesses, NPCs, badges or stock");
        Console.WriteLine("LOAD "+checks+" checks passed; pid="+System.Diagnostics.Process.GetCurrentProcess().Id);
    }
    static void Main(string[] args)
    {
        refs=args[2];AppDomain.CurrentDomain.AssemblyResolve+=Resolve;mod=Assembly.LoadFrom(args[1]);native=Assembly.LoadFrom(Path.Combine(refs,"SimIFace.dll"));
        if(args[0]=="save")Save(args[3],false,int.Parse(args[4]));
        else if(args[0]=="save-empty")Save(args[3],true,0);
        else if(args[0]=="load")Load(args[3],args[4],args[5]);
        else throw new ArgumentException("Unknown mode");
    }
    sealed class ReferenceComparer:IEqualityComparer<object>
    {public new bool Equals(object a,object b){return Object.ReferenceEquals(a,b);}public int GetHashCode(object o){return RuntimeHelpers.GetHashCode(o);}}
    sealed class Graph
    {
        readonly XmlDocument doc;readonly Dictionary<object,int> written=new Dictionary<object,int>(new ReferenceComparer());readonly Dictionary<int,object> read=new Dictionary<int,object>();
        public Graph(XmlDocument document){doc=document;}
        static bool Atomic(Type t){return t.IsPrimitive||t.IsEnum||t==typeof(string)||t==typeof(decimal);}
        static bool PersistField(FieldInfo field)
        {
            if(field.IsStatic||field.IsNotSerialized)return false;
            foreach(object attr in field.GetCustomAttributes(native.GetType("Sims3.SimIFace.PersistableAttribute",true),true))
                if(!(bool)attr.GetType().GetField("Persistable").GetValue(attr))return false;
            return true;
        }
        static bool Marked(Type t)
        {foreach(object attr in t.GetCustomAttributes(native.GetType("Sims3.SimIFace.PersistableAttribute",true),true))if((bool)attr.GetType().GetField("Persistable").GetValue(attr))return true;return t.IsValueType;}
        Type ResolveType(string name)
        {Type t=mod.GetType(name,false)??native.GetType(name,false)??Type.GetType(name,false);if(t==null)throw new Exception("Unresolved graph type "+name);return t;}
        public XmlElement Write(object value)
        {
            XmlElement node=doc.CreateElement("Value");if(value==null){node.SetAttribute("null","1");return node;}
            Type t=value.GetType();node.SetAttribute("type",t.FullName);
            if(Atomic(t)){node.SetAttribute("kind",t.IsEnum?"enum":"atomic");node.InnerText=t.IsEnum?Convert.ToInt64(value).ToString(CultureInfo.InvariantCulture):Convert.ToString(value,CultureInfo.InvariantCulture);return node;}
            if(!t.IsValueType){int id;if(written.TryGetValue(value,out id)){node.SetAttribute("ref",id.ToString());return node;}id=written.Count+1;written.Add(value,id);node.SetAttribute("id",id.ToString());}
            if(t.IsArray||value is IList){node.SetAttribute("kind",t.IsArray?"array":"list");if(t.IsArray)node.SetAttribute("element",t.GetElementType().FullName);else node.SetAttribute("element",t.GetGenericArguments()[0].FullName);foreach(object item in (IEnumerable)value)node.AppendChild(Write(item));return node;}
            Check(Marked(t),"graph object is explicitly persistable: "+t.FullName);node.SetAttribute("kind","object");
            foreach(FieldInfo field in t.GetFields(InstanceFields))if(PersistField(field)){XmlElement item=doc.CreateElement("Field");item.SetAttribute("name",field.Name);item.AppendChild(Write(field.GetValue(value)));node.AppendChild(item);}
            return node;
        }
        public object Read(XmlElement node)
        {
            if(node.HasAttribute("null"))return null;if(node.HasAttribute("ref"))return read[int.Parse(node.GetAttribute("ref"))];
            string kind=node.GetAttribute("kind");Type t=kind=="list"?typeof(List<>).MakeGenericType(ResolveType(node.GetAttribute("element"))):kind=="array"?ResolveType(node.GetAttribute("element")).MakeArrayType():ResolveType(node.GetAttribute("type"));
            if(kind=="enum")return Enum.ToObject(t,long.Parse(node.InnerText,CultureInfo.InvariantCulture));
            if(kind=="atomic")return Convert.ChangeType(node.InnerText,t,CultureInfo.InvariantCulture);
            object value=kind=="array"?(object)Array.CreateInstance(t.GetElementType(),node.ChildNodes.Count):kind=="list"?Activator.CreateInstance(t):t.IsValueType?Activator.CreateInstance(t):FormatterServices.GetUninitializedObject(t);
            if(node.HasAttribute("id"))read.Add(int.Parse(node.GetAttribute("id")),value);
            if(kind=="array"){int index=0;foreach(XmlElement item in node.ChildNodes)((Array)value).SetValue(Read(item),index++);}
            else if(kind=="list")foreach(XmlElement item in node.ChildNodes)((IList)value).Add(Read(item));
            else foreach(XmlElement item in node.ChildNodes){FieldInfo field=t.GetField(item.GetAttribute("name"),InstanceFields);if(field!=null&&PersistField(field))field.SetValue(value,Read((XmlElement)item.FirstChild));}
            return value;
        }
    }
}
