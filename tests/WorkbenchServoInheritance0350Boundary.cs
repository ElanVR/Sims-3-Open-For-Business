using System;using System.Collections.Generic;
namespace Sims3.Gameplay.ActorSystems{
 public sealed class Trait{public int Guid;public bool IsHidden,IsReward;}
 public sealed class TraitManager{
  public readonly List<Trait> List=new List<Trait>();public bool UniversityGraduateTraitEnabled,SocialGroupTraitEnabled;public Trait UniversityGraduateTrait,SocialGroupTrait;public void RemoveElement(int id){List.RemoveAll(t=>t.Guid==id);}public void AddElement(int id){List.Add(new Trait{Guid=id});}public void AddUniversityGraduateTrait(int id){UniversityGraduateTrait=new Trait{Guid=id};List.Add(UniversityGraduateTrait);}public void AddSocialGroupTrait(int id){SocialGroupTrait=new Trait{Guid=id};List.Add(SocialGroupTrait);}
 }
}
namespace Sims3.Gameplay.Skills{
 public enum SkillNames{Cooking,Handiness,Logic,Painting,Gated,ChildOnly,Missing}
 public sealed class Skill{
  public SkillNames Guid;public int SkillLevel,MaxSkillLevel=10;public float SkillPoints,GainModifier=2.5f;public bool Learnable=true,Gated;public bool ForceSkillLevelUp(int n){if(Gated)return false;SkillLevel=n;SkillPoints=n*100;return true;}public bool AddPoints(float n){SkillPoints+=n*GainModifier;SkillLevel=(int)(SkillPoints/100);return true;}
 }
 public sealed class SkillManager{
  public readonly List<Skill> List=new List<Skill>();public readonly List<SkillNames> Added=new List<SkillNames>();public Skill AddElement(SkillNames name){Added.Add(name);if(name==SkillNames.Missing)return null;Skill s=List.Find(x=>x.Guid==name);if(s==null){s=new Skill{Guid=name,Gated=name==SkillNames.Gated};List.Add(s);}return s;}public static bool SimCanLearnSkill(Skill skill,Sims3.Gameplay.CAS.SimDescription sim){return skill.Learnable;}
 }
}
namespace Sims3.Gameplay.CAS{
 public sealed class SimDescription{public readonly Sims3.Gameplay.ActorSystems.TraitManager TraitManager=new Sims3.Gameplay.ActorSystems.TraitManager();public readonly Sims3.Gameplay.Skills.SkillManager SkillManager=new Sims3.Gameplay.Skills.SkillManager();public int LifetimeWish,Zodiac;public bool HasCompletedLifetimeWish;}
}
namespace Elanvr.OpenForBusiness{public static class EmployeeRecruitment{public static int Prepared;public static void PrepareBadges(Sims3.Gameplay.CAS.SimDescription d){Prepared++;}}}
