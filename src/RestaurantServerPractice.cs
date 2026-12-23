using System;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Skills;
namespace Elanvr.OpenForBusiness
{
 public static class RestaurantServerPractice
 {
  // Original 7FE2EAAA:1000/101D: body points per completed table, in
  // hundredths of its current level. TS3 Athletic is the native equivalent.
  private static readonly int[] Points={36,28,19,13,10,6,0,0,0,0};
  public static void Award(RestaurantParty p)
  {
   if(!RestaurantService.Handles(p)||p.WaiterPracticeAwarded)return;
   SimDescription desc=SimDescription.Find(p.WaiterId);if(desc==null||desc.CreatedSim==null)return;
   p.WaiterPracticeAwarded=true;
   try{Skill skill=desc.CreatedSim.SkillManager.AddElement(SkillNames.Athletic);int level=skill.SkillLevel;if(level<0||level>=Points.Length||level>=skill.PointsForNextLevel.Length)return;int amount=Points[level];if(amount>0)skill.AddPoints(skill.PointsForNextLevel[level]*amount/100f,false,true);}
   catch(Exception ex){Bootstrap.Error("Restaurant.ServerPractice",ex);}
  }
 }
}
