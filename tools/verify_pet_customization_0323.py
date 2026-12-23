"""Actual private-builder controller with explicit engine boundary failure injection."""
from pathlib import Path
import json,hashlib,subprocess
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/pet_buy_ui_0_32_3/tests/customization');CSC='C:/Windows/Microsoft.NET/Framework/v3.5/csc.exe'
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 O.mkdir(parents=True,exist_ok=True);source=B/'modules/pets/logic/PetOwnership.cs';fixture=B/'tests/PetCustomizationBoundary0323.cs';text=source.read_text(encoding='utf8')
 classes=text[text.index(' public sealed class PetCoatLayer'):text.index(' public sealed class PetBreed')]
 helper=text[text.index('  [Persistable(false)]private static long CustomSerial;'):text.index('  public static bool IsHeld(PetOwnershipData data)')]
 actual='using System;using System.Collections.Generic;using Sims3.Gameplay.CAS;using Sims3.SimIFace;using Sims3.SimIFace.CAS;using Sims3.Metadata;namespace Elanvr.OpenForBusiness{'+classes+'public static partial class PetOwnership{'+helper+'}}'
 assert 'Responder.'not in helper and 'CASLogic.'not in helper
 def run(label,code):
  path=O/(label+'.cs');path.write_text(code,encoding='utf8');exe=O/(label+'.exe');r=subprocess.run([CSC,'/nologo','/out:'+str(exe),str(path),str(fixture)],capture_output=True,text=True);assert r.returncode==0,r.stdout+r.stderr;return subprocess.run([str(exe)],capture_output=True,text=True)
 result=run('production',actual);assert result.returncode==0,result.stdout+result.stderr;print(result.stdout.strip());controls=[]
 for label,old,new in [('imported_opacity_lost','Opacity=CoatOpacity(preset)','Opacity=1'),('duplicate_layers_collapse','OutfitUtils.SetCASPartLayer(ref part,order++);',''),('temporary_cache_leaks','if(cached!=null)cached.Uncache();',''),('generation_after_copy_ignored','if(!Bootstrap.Ready||generation!=Bootstrap.Generation||world!=(int)GameUtils.GetCurrentWorld()||ModRemoval.InProgress)return null;',''),('trait_axes_not_applied','pet.TraitManager.AddElement(traits[axis,value==0?0:1]);','{}'),('snapshot_layers_shared','value.Layers.Add(layer.Copy())','value.Layers.Add(layer)'),('fur_only_fastpath_ignored','&&settings.FurStyle<0',''),('fur_selected_silhouette_wrong','shape==chosen?1.5f:0f','0f'),('fur_curls_lost','builder.NumCurls=style==4?2.5f:0f;','builder.NumCurls=0f;'),('fur_cat_restriction_lost','if(species==CASAgeGenderFlags.Cat&&(style==1||style==4))return false;','if(false)return false;'),('fur_elder_unsupported','age==CASAgeGenderFlags.Elder?CASAgeGenderFlags.Adult:age','age')]:
  assert old in actual,(label,old);negative=run(label,actual.replace(old,new));assert negative.returncode!=0,label;controls.append(dict(name=label,rejected=True))
 report=dict(status='PASS',output=result.stdout,negative_controls=controls,native_game_tested=False,limits='Actual production customization methods with explicit native CAS part, preset compiler, builder, genetics and household doubles. Real production compile uses native TS3 refs; no renderer or in-game serialization executed.',inputs={str(p):sha(p)for p in [source,fixture,Path(__file__)]})
 (O/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(str(len(controls))+' negative controls rejected.')
if __name__=='__main__':main()
