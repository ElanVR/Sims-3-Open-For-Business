using System;using System.IO;using System.Text;using System.Globalization;using Elanvr.OpenForBusiness;using Sims3.SimIFace;
class LocalizationNumericTests0303 {
 static int Checks;
 static void Equal(object expected,object actual,string name){Checks++;if(!object.Equals(expected,actual))throw new Exception(name+" expected="+expected+" actual="+actual);}
 static string Decode(string x){return Encoding.UTF8.GetString(Convert.FromBase64String(x));}
 static void Main(string[] args){
  string[] locales=File.ReadAllLines(args[0]);string[] cases=File.ReadAllLines(args[1]);
  foreach(string row in locales){string[] c=row.Split('\t');StringTable.Values.Clear();StringTable.Values[OFBLocalization.LocaleKey]=c[1];
   foreach(string line in File.ReadAllLines(c[2])){string[] p=line.Split('\t');StringTable.Values[UInt64.Parse(p[0],NumberStyles.HexNumber)]=Decode(p[1]);}
   Equal(c[1],OFBLocalization.Locale,"marker "+c[0]);bool native=c[1].StartsWith("el-")||c[1].StartsWith("zh-")||c[1].StartsWith("ja-")||c[1].StartsWith("ko-")||c[1].StartsWith("th-");Equal(native,OFBLocalization.NativeFontRequired,"font "+c[0]);
   foreach(string line in cases){string[] p=line.Split('\t');string source=Decode(p[0]);ulong key=UInt64.Parse(p[1],NumberStyles.HexNumber);string expected=StringTable.Values[key];
    Equal(expected,OFBLocalization.Text(source),"template "+c[0]);Equal(key,StringTable.LastKey,"numeric key "+c[0]);
    if(p[2]!="0"){object[] values=new object[Int32.Parse(p[2])];for(int n=0;n<values.Length;n++)values[n]=7;Equal(string.Format(CultureInfo.InvariantCulture,expected,values),OFBLocalization.Text(source,values),"format "+c[0]);}
   }
  }
  Equal("",OFBLocalization.Text(null),"null source");Equal("Unknown 7",OFBLocalization.Text("Unknown {0}",7),"unregistered dynamic text");
  Equal("Alice {x}",OFBLocalization.Text("{0}","Alice {x}"),"player data braces");
  string known="Planificar atuendo";StringTable.Values.Clear();Equal(known,OFBLocalization.Text(known),"missing table fallback");
  StringTable.Fail=true;Equal(known,OFBLocalization.Text(known),"native failure fallback");Equal("",OFBLocalization.Locale,"marker failure");StringTable.Fail=false;
  Console.WriteLine(Checks+" numeric localization checks passed across "+locales.Length+" locale tables.");
 }
}
