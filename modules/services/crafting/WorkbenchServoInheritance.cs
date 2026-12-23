using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Skills;
namespace Elanvr.OpenForBusiness
{
 public static class WorkbenchServoInheritance
 {
  public static void Apply(SimDescription servo,SimDescription creator)
  {
   TraitManager traits=servo.TraitManager,original=creator.TraitManager;
   foreach(Trait trait in new List<Trait>(traits.List))if(!trait.IsHidden&&!trait.IsReward)traits.RemoveElement(trait.Guid);
   traits.UniversityGraduateTraitEnabled=original.UniversityGraduateTraitEnabled;traits.SocialGroupTraitEnabled=original.SocialGroupTraitEnabled;
   foreach(Trait trait in original.List)if(!trait.IsHidden&&!trait.IsReward){if(original.UniversityGraduateTrait==trait)traits.AddUniversityGraduateTrait(trait.Guid);else if(original.SocialGroupTrait==trait)traits.AddSocialGroupTrait(trait.Guid);else traits.AddElement(trait.Guid);}
   servo.LifetimeWish=creator.LifetimeWish;servo.HasCompletedLifetimeWish=false;servo.Zodiac=creator.Zodiac;
   foreach(Skill originalSkill in creator.SkillManager.List){
    if(!SkillManager.SimCanLearnSkill(originalSkill,servo))continue;Skill skill=servo.SkillManager.AddElement(originalSkill.Guid);if(skill==null)continue;
    if(originalSkill.SkillLevel>0)skill.ForceSkillLevelUp(originalSkill.SkillLevel);
    // SkillPoints is cumulative, as native Skill.SkillPercentage and
    // UpdateProgress show. AddPoints would add it twice AND apply the new
    // owner's learning modifiers. Preserve the inherited total exactly.
    skill.SkillLevel=originalSkill.SkillLevel;skill.SkillPoints=originalSkill.SkillPoints;
   }
   // Original 7FFB8474:1011 maximizes Cooking, Mechanical and Cleaning.
   // TS3 has Cooking and Handiness; it has no independent Cleaning skill.
   foreach(SkillNames kind in new[]{SkillNames.Cooking,SkillNames.Handiness}){Skill skill=servo.SkillManager.AddElement(kind);if(skill!=null)skill.ForceSkillLevelUp(skill.MaxSkillLevel);}
   EmployeeRecruitment.PrepareBadges(servo); // Original 7F544EEA:1004 budget.
  }
 }
}
