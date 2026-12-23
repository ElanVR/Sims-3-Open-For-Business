using System;
using System.IO;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
class CustomerProductTests
{
 static List<ulong> Keys(string text){List<ulong> keys=new List<ulong>();if(text.Length>0)foreach(string key in text.Split(','))keys.Add(ulong.Parse(key));return keys;}
 static void Main(string[] args){int checks=0;foreach(string line in File.ReadAllLines(args[0])){
  string[] row=line.Split(';');List<IList<ulong>> categories=new List<IList<ulong>>();foreach(string category in row[1].Split('|'))categories.Add(Keys(category));
  List<ulong> result=CustomerProductRules.UpgradeCandidates(Keys(row[0]),categories);result.Sort();string actual=string.Join(",",result.ConvertAll<string>(delegate(ulong x){return x.ToString();}).ToArray());
  if(actual!=row[2])throw new Exception("Product history "+row[0]+": original="+row[2]+" port="+actual);checks++;
 }Console.WriteLine(checks+" product selection assertions passed (original Lua execution across all history subsets)");}
}
