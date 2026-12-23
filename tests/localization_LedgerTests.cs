using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Reflection;using System.Xml.Serialization;
using Elanvr.OpenForBusiness;
namespace Elanvr.OpenForBusiness
{
 public static class OFBLocalization
 {
  public static string Language="es";
  public static string Text(string source,params object[] args)
  {
   if(source==null)return "";string template=source;
   if(Language=="en")template=source=="Apertura"?"Opening":source=="Reposición: {0}"?"Restock: {0}":source=="Compra: {0}"?"Purchase: {0}":source=="Ventas"?"Sales":source;
   if(Language=="pt")template=source=="Apertura"?"Abertura":source=="Reposición: {0}"?"Reposição: {0}":source=="Compra: {0}"?"Compra: {0}":source;
   return args==null||args.Length==0?template:string.Format(CultureInfo.InvariantCulture,template,args);
  }
 }
}
public static class LocalizationLedgerTests
{
 static int Checks;
 static void Check(bool value,string name){Checks++;if(!value)throw new Exception(name);}
 static LedgerEntry RoundTrip(LedgerEntry value)
 {
  XmlSerializer serializer=new XmlSerializer(typeof(LedgerEntry));using(MemoryStream bytes=new MemoryStream()){serializer.Serialize(bytes,value);bytes.Position=0;return (LedgerEntry)serializer.Deserialize(bytes);}
 }
 public static void Main()
 {
  BusinessData business=new BusinessData();business.EnsureCashHistory(10,false);
  OFBLocalization.Language="en";business.Record(10,new LedgerText("Apertura"),0);
  Check(business.Ledger[0].Description=="Apertura","raw opening sentinel invariant");
  Check(business.Ledger[0].DisplayDescription=="Opening","opening display localized");
  string custom="Ventas";object[] args={custom};LedgerText captured=new LedgerText("Reposición: {0}",args);args[0]="changed";
  business.Record(20,captured,45);LedgerEntry sale=business.Ledger[1];
  Check(sale.Description=="Reposición: Ventas","raw description uses invariant source and original name");
  Check(sale.DisplayDescription=="Restock: Ventas","user name not translated recursively");
  Check(sale.Amount==45&&sale.Minutes==20,"record amount and timestamp unchanged");
  OFBLocalization.Language="pt";Check(sale.DisplayDescription=="Reposição: Ventas","display follows locale switch after record");
  Check(sale.Description=="Reposición: Ventas","display does not mutate stored description");
  LedgerEntry restored=RoundTrip(sale);Check(restored.Template==sale.Template&&restored.Arguments[0]==custom,"template/arguments serialize roundtrip");
  Check(restored.DisplayDescription=="Reposição: Ventas"&&restored.Description==sale.Description,"localized readback after serialization");
  OFBLocalization.Language="en";Check(restored.DisplayDescription=="Restock: Ventas","restored entry follows another locale switch");
  string[] copy=captured.Arguments;copy[0]="mutated";Check(captured.RawDescription=="Reposición: Ventas","capture arguments exposed only as copy");
  Check(captured.Arguments[0]=="Ventas","constructor does not hold caller array");
  LedgerEntry old=RoundTrip(new LedgerEntry(5,"Compra antigua: Café de Ana",-40));Check(old.Template==null&&old.Arguments==null,"old-save optional fields stay null");
  Check(old.DisplayDescription==old.Description&&old.Amount==-40,"unknown old description and custom name remain exact");
  LedgerEntry oldOpening=RoundTrip(new LedgerEntry(2,"Apertura",0));Check(oldOpening.DisplayDescription=="Opening"&&oldOpening.Description=="Apertura","known old static description localizes only display");
  business.Record(40,new LedgerText("Apertura"),0);long[] bars=business.CashBars();
  Check(bars[4]==45&&bars[5]==0&&business.CashSessions.Count==1,"community cash session still uses Spanish opening sentinel");
  Check(business.CashTotal==0&&business.CashSessions[0].Total==45,"no cash amount mutation from localization");
  CultureInfo original=CultureInfo.CurrentCulture;try{System.Threading.Thread.CurrentThread.CurrentCulture=new CultureInfo("fr-FR");LedgerText number=new LedgerText("Compra: {0}",12.5);Check(number.RawDescription=="Compra: 12.5"&&number.Arguments[0]=="12.5","captured numeric data remains invariant");}finally{System.Threading.Thread.CurrentThread.CurrentCulture=original;}
  foreach(FieldInfo field in typeof(LedgerEntry).GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance))Check(field.FieldType==typeof(string)||field.FieldType==typeof(string[])||field.FieldType==typeof(int)||field.FieldType==typeof(double),"entry cannot persist object refs: "+field.Name);
  foreach(FieldInfo field in typeof(LedgerText).GetFields(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance))Check(field.FieldType==typeof(string)||field.FieldType==typeof(string[]),"capture does not retain runtime objects: "+field.Name);
  for(int n=0;n<125;n++)business.Record(50+n,new LedgerText("Compra: {0}","Objeto "+n),n);
  Check(business.Ledger.Count==120&&business.Ledger[119].Arguments[0]=="Objeto 124","bounded ledger metadata belongs to surviving entry");
  Check(business.Ledger[119].Amount==124,"bounded capture preserves final amount");
  Console.WriteLine("PASS "+Checks+" ledger localization checks");
 }
}
