using System;
using System.Collections.Generic;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
namespace Elanvr.OpenForBusiness
{
 public static class EmployeeUniforms
 {
  public static List<BusinessUniformData> Library(BusinessData b){if(b.Uniforms==null)b.Uniforms=new List<BusinessUniformData>();return b.Uniforms;}
  public static bool AllowedBody(BodyTypes body){return body==BodyTypes.Hair||body==BodyTypes.UpperBody||body==BodyTypes.LowerBody||body==BodyTypes.FullBody||body==BodyTypes.Shoes;}
  public static SimOutfit Basis(SimDescription d,StaffData e)
  {SimOutfit outfit=e.UniformApplied?d.GetOutfit((OutfitCategories)e.OriginalOutfitCategory,e.OriginalOutfitIndex):d.GetOutfit(OutfitCategories.Everyday,0);return outfit??d.GetOutfit(OutfitCategories.Everyday,0);}
  public static List<ClothingGarment> Extract(SimDescription recipient,SimOutfit outfit)
  {List<ClothingGarment> result=new List<ClothingGarment>();if(outfit==null)return result;using(SimBuilder builder=new SimBuilder()){OutfitUtils.SetOutfit(builder,outfit,recipient,ulong.MaxValue,false);foreach(CASPart part in builder.Parts)if(AllowedBody(part.BodyType))result.Add(new ClothingGarment{Part=part.Key,Body=(int)part.BodyType,AgeGenderSpecies=(uint)part.AgeGenderSpecies,Category=(int)ClothingCategory.Everyday,Preset=ClothingCollection.CanonicalPreset(builder.GetDesignPresetString(part)),NativePreset=builder.GetDesignPresetString(part)});}return result;}
  public static bool Same(IList<ClothingGarment> first,IList<ClothingGarment> second)
  {if(first==null||second==null||first.Count!=second.Count)return false;foreach(ClothingGarment a in first){bool found=false;foreach(ClothingGarment b in second)if(a.Body==b.Body&&a.Part==b.Part&&string.Equals(a.Preset,b.Preset,StringComparison.Ordinal)){found=true;break;}if(!found)return false;}return true;}
  // 0.39.6 (user 19/12/2026, CAS review): parts as the native CAS lists them. Hair-coloured bodies: one tile per style,
  // its default design recoloured with the Sim's hair (CASHair.PopulateTypesGrid). Their extra presets are
  // Create-a-Style pattern designs: one tile per preset repeated every hairstyle and drew striped / blue hair. Hats:
  // one tile per design, after the hairstyles (uniforms) or on their own (salon). Other bodies: every design of a part,
  // consecutively (one row per part in the dialogs, as CASClothingRow). Uniforms keep hidden parts on purpose (career
  // uniforms for staff); the salon (stylist) follows CAS visibility: ClothingCollection.CasVisible.
  public static bool HairColoured(BodyTypes body){return body==BodyTypes.Hair||body==BodyTypes.Eyebrows||body==BodyTypes.Beard||body==BodyTypes.BodyHairUpperChest||body==BodyTypes.BodyHairStomach||body==BodyTypes.BodyHairLowerBack||body==BodyTypes.BodyHairUpperBack||body==BodyTypes.BodyHairFullBack||body==BodyTypes.BodyHairForearms||body==BodyTypes.BodyHairCalves||body==BodyTypes.BodyHairFeet;}
  public static List<ClothingGarment> Catalog(SimDescription recipient,ClothingCategory category,BodyTypes body){return Catalog(recipient,category,body,null,false,null);}
  // hats: null = hairstyles, then hats; true / false = only hats / only hairstyles. salon: CAS visibility for a stylist.
  public static List<ClothingGarment> Catalog(SimDescription recipient,ClothingCategory category,BodyTypes body,bool? hats,bool salon,ICollection<ResourceKey> worn)
  {List<ClothingGarment> result=new List<ClothingGarment>(),hatRows=new List<ClothingGarment>();Dictionary<ResourceKey,bool> seen=new Dictionary<ResourceKey,bool>();OutfitCategories native=ClothingOutfits.NativeCategory(category);uint[] categories=body==BodyTypes.Hair?new uint[]{0}:category==ClothingCategory.Everyday?new uint[]{(uint)native,(uint)OutfitCategories.Career}:new uint[]{(uint)native};bool tinted=HairColoured(body);
   foreach(uint filter in categories)foreach(CASPart part in OutfitUtils.GetCachedParts(recipient.AgeGenderSpecies,body,filter,uint.MaxValue)){if(seen.ContainsKey(part.Key))continue;seen.Add(part.Key,true);if(salon&&!ClothingCollection.CasVisible(part,recipient,true,worn))continue;
    bool hat=body==BodyTypes.Hair&&ClothingCollection.IsHat(part);if(hats.HasValue&&hat!=hats.Value)continue;List<ClothingGarment> target=hat&&!hats.HasValue?hatRows:result;
    if(tinted&&!hat){target.Add(new ClothingGarment{Part=part.Key,Body=(int)body,AgeGenderSpecies=(uint)part.AgeGenderSpecies,Category=(int)category,PresetIndex=ClothingCollection.DefaultDesign});continue;}
    uint count=Math.Max(1,ClothingCollection.DesignCount(part.Key));for(uint n=0;n<count;n++)target.Add(new ClothingGarment{Part=part.Key,Body=(int)body,AgeGenderSpecies=(uint)part.AgeGenderSpecies,Category=(int)category,PresetIndex=n});}
   result.AddRange(hatRows);return result;}
  public static List<ClothingGarment> Copy(IList<ClothingGarment> parts){List<ClothingGarment> result=new List<ClothingGarment>();if(parts!=null)foreach(ClothingGarment g in parts)result.Add(g.Copy());return result;}
  private static bool Fits(CASAgeGenderFlags available,CASAgeGenderFlags required)
  {if((available&CASAgeGenderFlags.SpeciesMask)==0)available|=CASAgeGenderFlags.Human;if((required&CASAgeGenderFlags.SpeciesMask)==0)required|=CASAgeGenderFlags.Human;return (available&required&(CASAgeGenderFlags.AgeMask|CASAgeGenderFlags.GenderMask))==(required&(CASAgeGenderFlags.AgeMask|CASAgeGenderFlags.GenderMask))&&(available&CASAgeGenderFlags.SpeciesMask)==(required&CASAgeGenderFlags.SpeciesMask);}
  public static bool Compatible(SimDescription d,BusinessUniformData uniform)
  {if(d==null||!d.IsHuman||d.IsEP11Bot||uniform==null||uniform.Parts==null||uniform.Parts.Count==0)return false;foreach(ClothingGarment g in uniform.Parts){CASPart p=new CASPart(g.Part);if(!AllowedBody(p.BodyType)||p.BodyType!=(BodyTypes)g.Body||!Fits(p.AgeGenderSpecies,d.AgeGenderSpecies))return false;}return true;}
  public static SimOutfit Compose(SimDescription d,StaffData e,IList<ClothingGarment> parts)
  {if(!Compatible(d,new BusinessUniformData{Parts=Copy(parts)}))return null;SimOutfit basis=Basis(d,e);if(basis==null||!basis.IsValid)return null;
   using(SimBuilder builder=new SimBuilder()){builder.UseCompression=true;OutfitUtils.SetOutfit(builder,basis,d,ulong.MaxValue,false);
    foreach(ClothingGarment g in parts){ClothingCollection.LoadDesign(g);BodyTypes body=(BodyTypes)g.Body;if(body==BodyTypes.FullBody)builder.RemoveParts(BodyTypes.UpperBody,BodyTypes.LowerBody);else if(body==BodyTypes.UpperBody||body==BodyTypes.LowerBody)builder.RemoveParts(BodyTypes.FullBody);builder.RemoveParts(body);CASPart part=new CASPart(g.Part);if(!builder.AddPart(part))return null;ClothingCollection.ApplyDesign(builder,part,g);}
    bool full=false,top=false,bottom=false;foreach(CASPart p in builder.Parts){full|=p.BodyType==BodyTypes.FullBody;top|=p.BodyType==BodyTypes.UpperBody;bottom|=p.BodyType==BodyTypes.LowerBody;}if(!full&&!(top&&bottom))return null;
    SimOutfit result=new SimOutfit(builder.CacheOutfit(ClothingCollection.CacheName("BusinessUniform",d)));if(result.IsValid)return result;result.Uncache();return null;
   }
  }
  public static void Assign(Sim sim,BusinessData b,StaffData e,BusinessUniformData uniform)
  {if(sim==null||!Compatible(sim.SimDescription,uniform)||!Library(b).Contains(uniform))return;SimOutfit outfit=Compose(sim.SimDescription,e,uniform.Parts);if(outfit==null)throw new InvalidOperationException("No se pudo generar el uniforme elegido.");try{EmployeeManagement.RestoreUniform(sim,e);e.BusinessUniformId=uniform.Id;e.HasUniform=true;Install(sim,e,outfit);}catch{if(e.UniformOutfitInstance!=outfit.Key.InstanceId)outfit.Uncache();throw;}}
  private static int Find(SimDescription d,StaffData e)
  {if(d==null||e.UniformOutfitInstance==0)return -1;System.Collections.ArrayList outfits=d.GetOutfits(OutfitCategories.Special,false);for(int n=0;n<outfits.Count;n++){SimOutfit o=outfits[n] as SimOutfit;if(o!=null&&o.Key.InstanceId==e.UniformOutfitInstance&&o.Key.TypeId==e.UniformOutfitType&&o.Key.GroupId==e.UniformOutfitGroup)return n;}return -1;}
  private static void Install(Sim sim,StaffData e,SimOutfit outfit)
  {SimDescription d=sim.SimDescription;int index=d.GetOutfitCount(OutfitCategories.Special);d.AddOutfit(outfit,OutfitCategories.Special);e.UniformOutfitInstance=outfit.Key.InstanceId;e.UniformOutfitType=outfit.Key.TypeId;e.UniformOutfitGroup=outfit.Key.GroupId;e.UniformCategory=(int)OutfitCategories.Special;e.UniformIndex=index;Apply(sim,e);}
  public static void Apply(Sim sim,StaffData e)
  {if(sim==null||!e.HasUniform||e.SentHome||sim.IsSleeping||sim.SimDescription.IsUsingMaternityOutfits||sim.SimDescription.IsEP11Bot)return;SimDescription d=sim.SimDescription;int index=Find(d,e);
   if(index<0){BusinessUniformData chosen=null;foreach(BusinessData b in Registry.Data.Businesses)if(b.Employees.Contains(e))foreach(BusinessUniformData u in Library(b))if(u.Id==e.BusinessUniformId)chosen=u;if(!Compatible(d,chosen))return;SimOutfit outfit=Compose(d,e,chosen.Parts);if(outfit!=null)Install(sim,e,outfit);return;}
   if(e.UniformApplied&&sim.CurrentOutfitCategory==OutfitCategories.Special&&sim.CurrentOutfitIndex==index)return;
   if(!e.UniformApplied){e.OriginalOutfitCategory=(int)sim.CurrentOutfitCategory;e.OriginalOutfitIndex=sim.CurrentOutfitIndex;}
   SimOutfit selected=d.GetOutfit(OutfitCategories.Special,index);sim.SwitchToOutfitWithoutSpin(OutfitCategories.Special,selected,index);e.UniformApplied=sim.CurrentOutfit!=null&&sim.CurrentOutfit.Key==selected.Key;e.UniformIndex=index;
  }
  public static void Restore(Sim sim,StaffData e)
  {SimDescription d=sim==null?SimDescription.Find(e.SimId):sim.SimDescription;if(sim==null&&d!=null)sim=d.CreatedSim;int index=Find(d,e);
   if(sim!=null&&sim.CurrentOutfit!=null&&sim.CurrentOutfit.Key.InstanceId==e.UniformOutfitInstance&&e.UniformOutfitInstance!=0){OutfitCategories category=(OutfitCategories)e.OriginalOutfitCategory;int original=e.OriginalOutfitIndex;if(d.GetOutfitCount(category)<=original||original<0){category=OutfitCategories.Everyday;original=0;}SimOutfit personal=d.GetOutfit(category,original);if(personal==null||!personal.IsValid)throw new InvalidOperationException("No se encontro la ropa personal del empleado.");sim.SwitchToOutfitWithoutSpin(category,personal,original);if(sim.CurrentOutfit==null||sim.CurrentOutfit.Key!=personal.Key)throw new InvalidOperationException("No se pudo restaurar la ropa personal del empleado.");}
   e.UniformApplied=false;if(index>=0)d.RemoveOutfit(OutfitCategories.Special,index,true,false);e.UniformOutfitInstance=0;e.UniformOutfitType=0;e.UniformOutfitGroup=0;
  }
  public static bool InUse(BusinessData b,ulong id){foreach(StaffData e in b.Employees)if(!e.Quit&&e.HasUniform&&e.BusinessUniformId==id)return true;return false;}
 }
}
