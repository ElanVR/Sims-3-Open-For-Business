using System;using Elanvr.OpenForBusiness;
class WorkbenchRules0350Tests
{
 static int Count;static void Check(bool value,string message){Count++;if(!value)throw new Exception(message);}
 static void Main()
 {
  int[] ids=new int[19];foreach(WorkbenchRecipeData recipe in WorkbenchCatalog.Recipes){Check(recipe.Id>0&&recipe.Id<=18&&ids[recipe.Id]++==0,"Unique recipe");Check(recipe.Cost>0&&recipe.Value>=recipe.Cost,"Material cost/value");Check(recipe.DelayTicks.Length==4&&recipe.BadgeRates.Length==4&&recipe.Failure.Length==4,"Original tables have four badge levels");
   for(int badge=0;badge<4;badge++){Check(recipe.CanMake(badge)==(badge>=recipe.RequiredBadge),"Badge unlock");if(!recipe.CanMake(badge))continue;double ticks=0;double minutes=recipe.DelayTicks[badge]*50.0/30.0;double progress=WorkbenchRules.Advance(0,ref ticks,minutes,recipe.DelayTicks[badge]);Check(progress==100&&ticks==0,"Exactly fifty two-percent steps");
    ticks=0;progress=0;for(int n=0;n<100;n++)progress=WorkbenchRules.Advance(progress,ref ticks,minutes/100,recipe.DelayTicks[badge]);Check(progress==100&&ticks==0,"Split clock equals continuous work, including floating point boundaries");
    for(int mood=-100;mood<=100;mood+=10){int chance=recipe.FailureChance(badge,mood);Check(chance>=0&&chance<=100,"Bounded failure risk");if(recipe.Failure[badge]==0)Check(chance==0,"No invented defect for safe recipe");}
   }
   Check(recipe.ChannelCounts.Length<=2&&recipe.PresetChannels.Length>0,"Original one/two-row customizer");foreach(int[] choices in recipe.PresetChannels){int preset=recipe.Preset(choices);Check(preset>=0&&preset<recipe.PresetChannels.Length,"Original preset selectable");}
  }
  Check(WorkbenchCatalog.Recipes.Length==18,"All eighteen original products");Check(WorkbenchCatalog.Find(0)==null&&WorkbenchCatalog.Find(19)==null,"Invalid saved recipe IDs");Check(!WorkbenchCatalog.Find(1).CanMake(-1)&&!WorkbenchCatalog.Find(1).CanMake(4),"Invalid badge levels");
  int[][] expected={new[]{75,25,0},new[]{50,50,0},new[]{25,50,25},new[]{0,30,70}};
  for(int badge=0;badge<4;badge++){int[] counts=new int[3];for(int roll=0;roll<100;roll++)counts[WorkbenchRules.Quality(badge,roll)]++;for(int quality=0;quality<3;quality++)Check(counts[quality]==expected[badge][quality],"Original choreography weights");}
  WorkbenchRecipe servo=WorkbenchCatalog.Find(18);Check(servo.Cost==3000&&servo.DelayTicks[3]==450,"Original Servo cost and speed");Check(WorkbenchCatalog.Find(17).Failure[3]==50,"Preserve the original MunchieBot gold tuning");
  double pending=4;Check(WorkbenchRules.Advance(32,ref pending,double.NaN,5)==32&&pending==4,"Reject invalid elapsed time");Check(WorkbenchRules.Advance(32,ref pending,-1,5)==32&&pending==4,"No backward/offline clock reward");Check(WorkbenchRules.Advance(32,ref pending,0,5)==32&&pending==4,"No time no progress");Check(WorkbenchRules.Advance(32,ref pending,1,0)==32&&pending==4,"No locked recipe tick divide by zero");
  pending=1;double before=WorkbenchRules.Advance(0,ref pending,.1,5);double saved=pending;Check(before==0&&saved==4,"Partial step retained");Check(WorkbenchRules.Advance(before,ref saved,1.0/30,5)==2&&saved==0,"Resume uses saved fractional work");
  Console.WriteLine("PASS: "+Count+" crafting rule assertions; original tables, clocks, unlocks, probabilities, preset mapping");
 }
}
