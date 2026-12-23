using System;using Elanvr.OpenForBusiness;using System.Collections.Generic;
public static class PerkSelectionTests
{
 static int checks;static void Check(bool b,string name){if(!b)throw new Exception(name);checks++;}
 public static void Main(){int[] owned={1,0,0,0,0};PerkSelection p=new PerkSelection(owned,4);
  Check(!p.Toggle(PerkTrack.Cash,0),"already acquired cannot be selected");Check(!p.Toggle(PerkTrack.Connections,1),"cannot skip first tier");Check(p.Toggle(PerkTrack.Connections,0),"select first tier");Check(p.Toggle(PerkTrack.Connections,1),"select successive tier");Check(p.Toggle(PerkTrack.Cash,1),"select parallel track");Check(p.Toggle(PerkTrack.Connections,2),"select third tier");Check(p.Available==0,"pending consumes displayed points");Check(!p.Toggle(PerkTrack.Cash,2),"budget exhausted");Check(owned[1]==0&&owned[0]==1,"source unchanged until acceptance");Check(PerkSelection.CanCommit(owned,4,p.Pending),"ordered multi-track selection can commit");
  Check(p.Toggle(PerkTrack.Connections,1),"undo middle tier");Check(p.Pending.Count==2&&p.Available==2,"undo cascades through dependent tier");Check(!p.Chosen(PerkTrack.Connections,2)&&p.Chosen(PerkTrack.Connections,0),"lower selection remains");Check(p.Chosen(PerkTrack.Cash,1),"other branch remains");
  Check(!PerkSelection.CanCommit(owned,1,p.Pending),"revalidate budget");Check(!PerkSelection.CanCommit(new int[]{1,1,0,0,0},4,p.Pending),"revalidate stale levels");Check(!PerkSelection.CanCommit(owned,4,new List<PerkChoice>()),"empty acceptance rejected");Check(!PerkSelection.CanCommit(owned,4,new List<PerkChoice>{new PerkChoice((PerkTrack)99,0)}),"invalid branch rejected");Check(!PerkSelection.CanCommit(owned,4,new List<PerkChoice>{new PerkChoice(PerkTrack.Cash,5)}),"beyond final tier rejected");
  Check(!p.Toggle((PerkTrack)(-1),0),"negative branch rejected");Check(!p.Toggle(PerkTrack.Cash,-1),"negative tier rejected");Check(!p.Toggle(PerkTrack.Cash,5),"sixth tier rejected");Check(PerkSelection.CanCommit(owned,2,p.Pending),"remaining valid choices accepted");Console.WriteLine(checks+" perk selection assertions passed");
 }
}
