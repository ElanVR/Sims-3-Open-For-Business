"""Restore the 3D implementation with the native object-class prefix corrected."""
from pathlib import Path
import json,shutil
B=Path(__file__).resolve().parents[1];O=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_2');OLD=Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_0')
def save(p,data):
 p.parent.mkdir(parents=True,exist_ok=True)
 with p.open('wb')as f:f.write(data)
def main():
 (O/'baseline').mkdir(exist_ok=True)
 for n in ['current_release.json','current_resource_lock.json','current_sources.json']:
  assert not(O/'baseline'/n).exists();shutil.copyfile(B/'.project'/n,O/'baseline'/n)
 paths=['modules/core/lifecycle/Bootstrap.cs','ui/clothing/scripts/ClothingCollectionDialog.cs','ui/employees/uniforms/scripts/BusinessUniformDialog.cs']
 for path in paths:
  p=B/path;shutil.copyfile(p,O/'baseline'/p.name)
  if p.name=='Bootstrap.cs':
   s=p.read_text(encoding='utf8').replace('0.26.1','0.26.2').replace('Cleanup("SaleUse",SaleUse.RestoreAll);','Cleanup("Clothing3DPreview",ClothingSimPreview.StopAll);Cleanup("SaleUse",SaleUse.RestoreAll);')
  else:s=(OLD/'baseline'/p.name).read_text(encoding='utf8') # overwritten below from archived 0.26.0 production snapshots
  if p.name!='Bootstrap.cs':
   # The previous recovery stage preserved the exact 0.26.0 integration sources.
   s=(Path('D:/TS3_Modding_Build/OFB/sim_preview_0_26_1/baseline')/p.name).read_text(encoding='utf8')
  save(p,s.encode('utf8'))
 p=B/'ui/shared/sim_preview/scripts/ClothingSimPreview.cs'
 s=(B/'research/sim_preview_3d_20261022/withdrawn_0_26_0/ClothingSimPreview.cs').read_text(encoding='utf8')
 s=s.replace('using Sims3.Gameplay.Abstracts;','using Sims3.Gameplay.Abstracts;\nusing Sims3.Gameplay.Objects.ElanvrBusiness;')
 s=s.replace(' [Persistable(false)]public sealed class ClothingPreviewModel:GameObject','}\nnamespace Sims3.Gameplay.Objects.ElanvrBusiness\n{\n [Persistable(false)]public sealed class ClothingPreviewModel:GameObject')
 s=s.replace('private ResourceKey mCurrent;','private int mTraceCount;\n  private void Trace(string phase){if(mTraceCount++<40)Bootstrap.Trace("CLOTHING_3D; "+phase);}\n  private ResourceKey mCurrent;')
 s=s.replace('if(!mScene.InitScene())throw new InvalidOperationException("No se pudo inicializar la escena 3D.");','Trace("scene-init begin");mScene.Visible=true;\n    if(!mScene.InitScene())throw new InvalidOperationException("No se pudo inicializar la escena 3D.");\n    DateTime sceneDeadline=DateTime.UtcNow.AddSeconds(20);\n    while(Alive&&!mScene.SceneLoaded&&DateTime.UtcNow<sceneDeadline)Simulator.Sleep(0);\n    if(!Alive)return;if(!mScene.SceneLoaded)throw new TimeoutException("La escena 3D no termino de cargar.");Trace("scene-loaded");')
 s=s.replace('mModel=CreateModel(request,outfit);','Trace("model-create begin; class="+typeof(ClothingPreviewModel).FullName);mModel=CreateModel(request,outfit);Trace("model-create end; id="+mModel.ObjectId);')
 s=s.replace('CASUtils.SetOutfitInGameObjectDelayed(outfit.Key,model.ObjectId,delegate{ready=true;});','Trace("outfit-swap begin");CASUtils.SetOutfitInGameObjectDelayed(outfit.Key,model.ObjectId,delegate{ready=true;});')
 s=s.replace('mScene.Visible=true;Frame();Status("");','mScene.Visible=true;Frame();Status("");Trace("model-visible; outfit="+outfit.Key);')
 s=s.replace('Hashtable data=new Hashtable();data["simOutfitKey"]=outfit.Key;data["scriptClass"]=typeof(ClothingPreviewModel).FullName;','string scriptClass=typeof(ClothingPreviewModel).FullName;\n   // Native class filtering recurses for names outside Sims3 (see namespace_probe.json).\n   if(!scriptClass.StartsWith("Sims3.Gameplay.Objects.",StringComparison.Ordinal))throw new InvalidOperationException("Invalid native preview script namespace.");\n   Hashtable data=new Hashtable();data["simOutfitKey"]=outfit.Key;data["scriptClass"]=scriptClass;')
 s=s.replace('if(mDisposed)return;mDisposed=true;mDesired=null;Open.Remove(this);','if(mDisposed)return;Trace("close begin");mDisposed=true;mDesired=null;Open.Remove(this);')
 s=s.replace('finally{FlushRetired();}\n  }','finally{FlushRetired();Trace("close end");}\n  }')
 save(p,s.encode('utf8'))
 print('Native proxy moved into Sims3.Gameplay.Objects.ElanvrBusiness; three dialog integrations restored')
if __name__=='__main__':main()
