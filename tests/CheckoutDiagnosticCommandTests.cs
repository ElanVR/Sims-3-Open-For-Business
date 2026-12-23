using System;
using Elanvr.OpenForBusiness;
class CheckoutDiagnosticCommandTests
{
 static int checks;
 static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
 static void Main()
 {
  foreach(object[] args in new object[][]{new object[]{"start",3},new object[]{"ofbtest","start",3},new object[]{"ofbtest start 3"},new object[]{"start 3"},new object[]{"ofbtest","start 3"},new object[]{"  OFBTEST\tSTART 3  "}}){CheckoutDiagnosticCommand c=CheckoutDiagnosticCommand.Parse(args);Check(c.Valid&&c.Name=="start"&&c.Count==3,"supported native command argument shapes");}
  foreach(string name in new string[]{"help","status","dump","stop"}){CheckoutDiagnosticCommand c=CheckoutDiagnosticCommand.Parse(new object[]{"ofbtest",name});Check(c.Valid&&c.Name==name,"valid diagnostic command");}
  Check(CheckoutDiagnosticCommand.Parse(null).Name=="status","null command defaults to status");
  Check(CheckoutDiagnosticCommand.Parse(new object[]{"start"}).Count==3,"default requires three observed payments");
  foreach(string tail in new string[]{"start 0","start 11","start nope","start 3 extra","dump extra","repair","status extra"})Check(!CheckoutDiagnosticCommand.Parse(new object[]{tail}).Valid,"invalid command rejected without starting a misleading test");
  Check(CheckoutDiagnosticCommand.Parse(new object[]{"start",1}).Valid&&CheckoutDiagnosticCommand.Parse(new object[]{"start",10}).Valid,"explicit supported observation bounds");
  foreach(object[] args in new object[][]{new object[]{"ofbdine","start",3},new object[]{"ofbdine start 3"},new object[]{"  OFBDINE START 3  "},new object[]{"start",3}}){CheckoutDiagnosticCommand c=CheckoutDiagnosticCommand.Parse(args,"ofbdine");Check(c.Valid&&c.Name=="start"&&c.Count==3,"restaurant native prefix and tail shapes");}
  Console.WriteLine(checks+" diagnostic console parser assertions passed");
 }
}
