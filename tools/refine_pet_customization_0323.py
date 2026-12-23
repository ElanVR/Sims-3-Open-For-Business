from pathlib import Path
B=Path(__file__).resolve().parents[1]
def main():
 p=B/'modules/pets/logic/PetOwnership.cs';s=p.read_text(encoding='utf8')
 old='foreach(CASPart part in outfit.Parts)if(part.BodyType==BodyTypes.PeltLayer)result.Add(new PetCoatLayer{Part=part,Preset=outfit.GetPartPreset(part.Key)});'
 new='foreach(CASPart part in outfit.Parts)if(part.BodyType==BodyTypes.PeltLayer){string preset=outfit.GetPartPreset(part.Key);result.Add(new PetCoatLayer{Part=part,Preset=preset,Opacity=CoatOpacity(preset)});}'
 assert old in s;s=s.replace(old,new)
 at='  public static string CoatPreset(PetCoatLayer layer)'
 extra='''  public static float CoatOpacity(string preset)
  {if(String.IsNullOrEmpty(preset))return 1;KeyValuePair<string,Dictionary<string,Complate>> entry=OutfitUtils.GetPresetEntryFromPresetString(preset);if(entry.Value!=null)foreach(Complate complate in entry.Value.Values){Complate.Variable opacity=complate.FindVariable("Opacity");float value;if(opacity!=null&&float.TryParse(opacity.Value,System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out value))return Math.Max(0,Math.Min(1,value));}return 1;}
'''
 assert at in s;s=s.replace(at,extra+at)
 old='   }catch{Discard(result);result=null;throw;}'
 new='   }catch{if(result!=null){SimDescription pending=result.Pet;Discard(result);if(result.Generated&&pending!=null&&pending.Household==null&&pending.CreatedSim==null){pending.Dispose();result.Pet=null;result.Generated=false;}}result=null;throw;}'
 assert old in s;s=s.replace(old,new);p.write_text(s,encoding='utf8');print('Preserve imported opacity and clean unattached customization on holding failure.')
if __name__=='__main__':main()
