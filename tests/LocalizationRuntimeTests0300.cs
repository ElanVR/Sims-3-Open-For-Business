using System;
using System.Globalization;
using System.Text;
using Sims3.SimIFace;
using Sims3.UI;
using Elanvr.OpenForBusiness;
public static class LocalizationRuntimeTests0300
{
 private static int Assertions;
 private static void Check(bool value,string message){Assertions++;if(!value)throw new Exception(message);}
 private static void Equal(object expected,object actual,string message){Check(object.Equals(expected,actual),message+" expected="+expected+" actual="+actual);}
 private static string Key(string source){StringTable.LastKey=null;OFBLocalization.Text(source);return StringTable.LastKey;}
 private static string Register(string source,string locale,string text)
 {StringTable.CurrentLocale=locale;string key=Key(source);StringTable.Put(locale,key,text);return key;}
 private static void Hashes()
 {
  StringTable.CurrentLocale="es-ES";
  string[] sources={"", "A", "Employees", "Empleados", "¡Añadir insignia {0}!", "Cocina", "Planificar atuendo...", "Camión y pingüino", "ÑÁÉÍÓÚÜ", "{0} / {1:N2}", "Prenda 🌟", "Texto\ncon línea", "日本語", "Ελληνικά", "Русский"};
  foreach(string source in sources)
  {
   if(source.Length==0){Equal("",OFBLocalization.Text(source),"empty source");continue;}
   string key=Key(source);Check(key!=null&&key.StartsWith("Elanvr/OpenForBusiness/Localization:"),"private lookup key");
   Console.WriteLine("HASH\t"+Convert.ToBase64String(Encoding.UTF8.GetBytes(source))+"\t"+key);
  }
  Equal(Key("ÑÁÉÍÓÚÜ"),Key("ñáéíóúü"),"invariant lower Spanish hash");
  Equal("",OFBLocalization.Text(null),"null source");
 }
 private static void LookupAndFormat()
 {
  string source="Empleado {0}: {1:N2}";string key=Register(source,"en-US","Employee {0}: {1:N2}");
  string name="Ana {x} / Empleados";
  Equal("Employee "+name+": 12.50",OFBLocalization.Text(source,name,12.5),"names and braces preserved");
  int before=StringTable.Lookups;Equal("Employee Bob: 7.00",OFBLocalization.Text(source,"Bob",7),"cached raw template different arguments");Equal(before,StringTable.Lookups,"successful lookup cached");
  StringTable.CurrentLocale="fr-FR";StringTable.Put("fr-FR",key,"Employé {0} : {1:N2}");
  Equal("Employé "+name+" : 12,50",OFBLocalization.Text(source,name,12.5),"locale refresh and culture decimal");
  StringTable.CurrentLocale="en-US";Equal("Employee Bob: 7.00",OFBLocalization.Text(source,"Bob",7),"locale revisit reloads");
  Equal("Employee {0}: {1:N2}",OFBLocalization.Text(source,(object[])null),"null argument array stays template");
  source="No existe {0}";StringTable.CurrentLocale="zz-INVALID";
  Equal("No existe 12.5",OFBLocalization.Text(source,12.5),"unknown culture and missing key fallback");
  key=StringTable.LastKey;StringTable.Put("zz-INVALID",key,"Now exists {0}");Equal("Now exists 3",OFBLocalization.Text(source,3),"missing lookups never poison late table load");
  StringTable.EmptyLookup=true;Equal("Vacío 3",OFBLocalization.Text("Vacío {0}",3),"native success with empty text fallback");StringTable.EmptyLookup=false;
  StringTable.FailLookup=true;Equal("Error 3",OFBLocalization.Text("Error {0}",3),"native lookup failure fallback");StringTable.FailLookup=false;
  StringTable.FailLocale=true;Equal("Error 12.5",OFBLocalization.Text("Error {0}",12.5),"missing native locale invariant formatting");StringTable.FailLocale=false;
  StringTable.CurrentLocale="en-US";source="Correcto {0}";Register(source,"en-US","Broken {8}");Equal("Correcto Ana",OFBLocalization.Text(source,"Ana"),"bad translation index fallback");
  source="Completo {0}";Register(source,"en-US","Broken {");Equal("Completo Ana",OFBLocalization.Text(source,"Ana"),"bad translation braces fallback");
  Equal("Llave {",OFBLocalization.Text("Llave {","Ana"),"bad source harmless fallback");
  source="Notificación {0}";Register(source,"ja-JP","通知 {0}");Equal("通知 " + name,OFBLocalization.Text(source,name),"nonLatin translation exact");
  source="Número {0:F1}";Register(source,"no-NO","Tall {0:F1}");Equal("Tall 12,5",OFBLocalization.Text(source,12.5),"Norwegian culture alias");
 }
 private static void Fonts()
 {
  string[] native={"el-GR","GRE_GR","zh-hk","zh-TW","CHT_CN","zh-CHS","zh-cn","CHS_CN","ja-JP","JPN_JP","ko-KR","KOR_KR","th-TH","THA_TH"};
  foreach(string locale in native)
  {
   StringTable.CurrentLocale=locale;Check(OFBLocalization.NativeFontRequired,"native font "+locale);
   WindowBase root=new WindowBase();Text text=new Text();text.TextStyle=0xD0FC0101;root.Children.Add(text);UiFontGuard.Prepare(root);
   Equal(0x062eae02u,text.TextStyle,"native font style "+locale);Equal(0,text.Measures,"Latin measurement skipped "+locale);
  }
  string[] custom={"en-US","es-ES","es-MX","pt-PT","pt-BR","cs-CZ","pl-PL","hu-HU","ru-RU","RUS_RU","no-NO",""};
  foreach(string locale in custom)
  {
   StringTable.CurrentLocale=locale;Check(!OFBLocalization.NativeFontRequired,"custom font "+locale);
   Text text=new Text();text.TextStyle=0xD0FC0101;UiFontGuard.Prepare(text);Equal(0xD0FC0101u,text.TextStyle,"Latin/Cyrillic original font "+locale);
   Equal("Original",text.Caption,"caption restored");Equal(100f,text.Area.Width,"area restored");Equal(Text.TextWrapModes.Wrapped,text.WordWrap,"wrap restored");
  }
  StringTable.CurrentLocale="fi-FI";Text missing=new Text();missing.FontLoaded=false;missing.TextStyle=0xD0FC0108;UiFontGuard.Prepare(missing);Equal(0x062eae07u,missing.TextStyle,"missing custom font fallback");
  Text foreign=new Text();foreign.TextStyle=77;UiFontGuard.Prepare(foreign);Equal(77u,foreign.TextStyle,"foreign native font unchanged");
  UiFontGuard.Prepare(null);WindowBase disposed=new WindowBase();disposed.Disposed=true;UiFontGuard.Prepare(disposed);Check(true,"null/disposed safe");
 }
 public static void Main(){System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("tr-TR");Hashes();LookupAndFormat();Fonts();Console.WriteLine(Assertions+" localization runtime assertions passed");}
}
