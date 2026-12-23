using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Objects.ElanvrBusiness;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.Enums;
using Sims3.SimIFace.SACS;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // The outfit belongs to the dialog until Retire transfers its ownership here.
 // Neither the proxy nor this controller is a resident Sim or a saved outfit.
 public sealed class ClothingSimPreview : IDisposable
 {
  private sealed class Request
  {
   public SimDescription Source;public SimOutfit Outfit;public CASAgeGenderFlags Flags;
   public List<ClothingGarment> Garments;public ClothingCategory Category;public string Signature;
  }
  private static long sSerial;
  private static readonly List<ClothingSimPreview> Open=new List<ClothingSimPreview>();
  private readonly BabyMakerSceneWindow mScene;private readonly WindowBase mStatus;private readonly int mGeneration;
  private readonly List<SimOutfit> mRetired=new List<SimOutfit>();
  private readonly List<Sims3.Gameplay.Function> mAfterClose=new List<Sims3.Gameplay.Function>();
  public void AfterClose(Sims3.Gameplay.Function cleanup){if(cleanup==null)return;mAfterClose.Add(cleanup);FlushAfterClose();}
  private void FlushAfterClose(){if(!mDisposed||mRunning||mModel!=null)return;foreach(Sims3.Gameplay.Function cleanup in new List<Sims3.Gameplay.Function>(mAfterClose)){mAfterClose.Remove(cleanup);try{cleanup();}catch(Exception ex){Bootstrap.Error("Preview3D.AfterClose",ex);}}}
  private Request mDesired,mApplied;private ClothingPreviewModel mModel;private CASAgeGenderFlags mModelFlags;private ResourceKey mModelRig;private uint mModelLook;
  private void Trace(string phase){ClothingDiagnostics.Record("preview3d","CLOTHING_3D; "+phase,null,null);}
  private static int Ms(DateTime from){return (int)(DateTime.UtcNow-from).TotalMilliseconds;}
  private ResourceKey mCurrent;private bool mDisposed,mQueued,mRunning,mSwapping,mDragging;private float mYaw=.36f,mZoom=1f;private int mCamera;private Vector2 mDrag;
  public ClothingSimPreview(WindowBase scene,WindowBase status)
  {
   mScene=scene as BabyMakerSceneWindow;mStatus=status;mGeneration=Bootstrap.Generation;
   if(mStatus!=null)mStatus.IgnoreMouse=true;
   if(mScene==null)throw new InvalidOperationException("No se pudo cargar el control nativo de vista 3D.");
   mScene.IgnoreMouse=false;mScene.Visible=false;
   mScene.MouseDown+=Down;mScene.MouseUp+=Up;mScene.MouseMove+=Move;mScene.MouseWheel+=Wheel;
   Open.Add(this);Status(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cargando vista 3D..."));
  }
  private bool Alive{get{return !mDisposed&&mGeneration==Bootstrap.Generation&&mScene!=null&&!mScene.Disposed;}}
  private void Status(string text){if(mStatus!=null&&!mStatus.Disposed){mStatus.Caption=text;mStatus.Visible=!String.IsNullOrEmpty(text);if(mStatus.Visible)mStatus.MoveToFront();}}
  public void Show(SimDescription source,SimOutfit outfit)
  {
   if(mDisposed)return;
   if(source==null||outfit==null||!outfit.IsValid){Clear();return;}
   string signature=source.SimDescriptionId+"|"+outfit.Key;
   if(mDesired!=null&&mDesired.Signature==signature)return;
   mDesired=new Request{Source=source,Outfit=outfit,Flags=source.AgeGenderSpecies,Signature=signature};Queue();
  }
  public void ShowCatalog(SimDescription source,CASAgeGenderFlags flags,ClothingCategory category,IList<ClothingGarment> garments)
  {
   if(mDisposed||source==null)return;
   flags=ModelFlags(source,flags);
   string signature="catalog|"+source.SimDescriptionId+"|"+(uint)flags+"|"+(int)category+"|"+ClothingCollection.SelectionSignature(garments);
   if(mDesired!=null&&mDesired.Signature==signature)return;
   List<ClothingGarment> copied=new List<ClothingGarment>();foreach(ClothingGarment g in garments)copied.Add(g.Copy());
   mDesired=new Request{Source=source,Flags=flags,Category=category,Garments=copied,Signature=signature};Queue();
  }
  // Catalog filters may contain Adult|YoungAdult; a render rig cannot.
  public static CASAgeGenderFlags ModelFlags(SimDescription source,CASAgeGenderFlags filter)
  {
   CASAgeGenderFlags ages=filter&CASAgeGenderFlags.AgeMask,age=source.AgeGenderSpecies&CASAgeGenderFlags.AgeMask;
   if((ages&age)==0){age=CASAgeGenderFlags.None;foreach(CASAgeGenderFlags candidate in new[]{CASAgeGenderFlags.Adult,CASAgeGenderFlags.YoungAdult,CASAgeGenderFlags.Teen,CASAgeGenderFlags.Child,CASAgeGenderFlags.Toddler,CASAgeGenderFlags.Elder})if((ages&candidate)!=0){age=candidate;break;}}
   if(age==CASAgeGenderFlags.None)age=CASAgeGenderFlags.Adult;
   CASAgeGenderFlags genders=filter&CASAgeGenderFlags.GenderMask,gender=source.AgeGenderSpecies&CASAgeGenderFlags.GenderMask;
   if((genders&gender)==0)gender=(genders&CASAgeGenderFlags.Female)!=0?CASAgeGenderFlags.Female:CASAgeGenderFlags.Male;
   return CASAgeGenderFlags.Human|age|gender;
  }
  public void Clear(){mDesired=null;if(!mRunning){DestroyModel();FlushRetired();}Status(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Selecciona una prenda"));}
  public void Retire(SimOutfit outfit)
  {if(outfit==null)return;if(mDisposed&&!mRunning){outfit.Uncache();return;}if(!mRetired.Contains(outfit))mRetired.Add(outfit);if(!mRunning)FlushRetired();}
  private void Queue()
  {if(!Alive||mQueued||mRunning)return;mQueued=true;Bootstrap.Defer(delegate{mQueued=false;Run();});}
  private void Run()
  {
   if(!Alive||mRunning||mDesired==null)return;mRunning=true;
   try{
    Trace("scene-init begin");mScene.Visible=true;
    if(!mScene.InitScene())throw new InvalidOperationException("No se pudo inicializar la escena 3D.");
    DateTime sceneDeadline=DateTime.UtcNow.AddSeconds(20);
    while(Alive&&!mScene.SceneLoaded&&DateTime.UtcNow<sceneDeadline)Simulator.Sleep(0);
    if(!Alive)return;if(!mScene.SceneLoaded)throw new TimeoutException("La escena 3D no termino de cargar.");Trace("scene-loaded");
    while(Alive&&mDesired!=null&&mDesired!=mApplied){
     Request request=mDesired;SimOutfit outfit=request.Outfit;DateTime began=DateTime.UtcNow;
     if(outfit==null){outfit=BuildCatalog(request);if(outfit!=null)mRetired.Add(outfit);Trace("catalog-compose; ms="+Ms(began));}
     if(!Alive||request!=mDesired){FlushRetired();continue;}
     if(outfit==null||!outfit.IsValid)throw new InvalidOperationException("No se pudo componer el atuendo de vista previa.");
     // 0.38.6: a model is kept while its native rig, species and age stay the same
     // (e.g. a pet's sex), not only for identical flags. A different occult look
     // always gets a fresh model: overrides are applied, never removed.
     ResourceKey rig=CASUtils.GetRigKeyForAgeGenderSpecies(request.Flags);uint look=Look(request);string modelState="kept";
     bool keep=mModel!=null&&mModelLook==look&&(mModelFlags==request.Flags||(mModelFlags&BodyFlags)==(request.Flags&BodyFlags)&&rig==mModelRig);
     if(!keep){if(mModel!=null)DestroyModel();mScene.Visible=true;Trace("model-create begin; class="+typeof(ClothingPreviewModel).FullName);mModel=CreateModel(request,outfit);Trace("model-create end; id="+mModel.ObjectId);mModelFlags=request.Flags;mModelRig=rig;mModelLook=look;modelState="new";if(!Alive){DestroyModel();break;}mScene.AddObject(mModel.ObjectId);
      // Native CASLogic.CreateGeneticsPreviewSim starts the human idle before the outfit swap.
      if((request.Flags&CASAgeGenderFlags.SpeciesMask)==CASAgeGenderFlags.Human)mModel.StartIdle(request.Flags);}
     else if(mModelFlags!=request.Flags){Trace("model-reuse; rig="+rig+"; from="+mModelFlags+"; to="+request.Flags);mModelFlags=request.Flags;modelState="reused";}
     ClothingPreviewModel model=mModel;bool ready=false;mSwapping=true;Status(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cargando vista 3D..."));
     Trace("outfit-swap begin");DateTime swapBegan=DateTime.UtcNow;CASUtils.SetOutfitInGameObjectDelayed(outfit.Key,model.ObjectId,delegate{ready=true;});
     DateTime deadline=DateTime.UtcNow.AddSeconds(20);
     while(Alive&&request==mDesired&&!ready&&DateTime.UtcNow<deadline)Simulator.Sleep(0);
     if(!Alive)break;
     if(request!=mDesired){AbortSwap();FlushRetired();continue;}
     if(!ready){AbortSwap();throw new TimeoutException("La carga del modelo 3D no termino a tiempo.");}
     CASUtils.CompleteDelayedModelSwap(model.ObjectId);mSwapping=false;
     CASUtils.SetBodyShapeInGameObject(outfit.MorphWeightA,outfit.MorphWeightB,outfit.MorphWeightC,outfit.MorphWeightD,model.ObjectId);
     // Use the native local CAS rig on the working GameSim scene object.
     // The scene already requests high LOD; a direct CASSim model is not needed.
     ApplyLighting(model);ApplyLook(model,request.Source,look);
     model.StartIdle(request.Flags);
     if(!Alive)break;
     mCurrent=outfit.Key;mApplied=request;mScene.Visible=true;Frame();Status("");Trace("scene-ready; profile=GameSim; lightRig=cas; outfit="+outfit.Key+"; model="+modelState+"; look="+look+"; swapMs="+Ms(swapBegan)+"; totalMs="+Ms(began));FlushRetired();
    }
   }catch(ResetException){throw;}catch(Exception ex){ClothingDiagnostics.Record("preview3d","exception; "+ex,null,null);mApplied=mDesired;DestroyModel();Status(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vista 3D no disponible. Puedes continuar eligiendo ropa."));Bootstrap.Error("Clothing 3D preview",ex);}
   finally{mRunning=false;if(mDisposed||mDesired==null||!Alive)DestroyModel();FlushRetired();FlushAfterClose();if(Alive&&mDesired!=null&&mDesired!=mApplied)Queue();}
  }
  private const CASAgeGenderFlags BodyFlags=CASAgeGenderFlags.SpeciesMask|CASAgeGenderFlags.AgeMask;
  // The person's own occult look, as the game's live portraits (ThumbnailHelper) and
  // Sim.OnStartup apply it to the real Sim. Catalog mannequins of another age/sex get none.
  private static uint Look(Request request)
  {
   SimDescription d=request.Source;if(d==null||request.Flags!=d.AgeGenderSpecies||(request.Flags&CASAgeGenderFlags.SpeciesMask)!=CASAgeGenderFlags.Human)return 0;
   uint look=0;if(d.IsGhost)look|=1;if(d.IsVampire)look|=2;else if(d.IsWerewolf)look|=4;else if(d.IsGenie)look|=8;if(d.IsAlien)look|=16;return look;
  }
  private void ApplyLook(ClothingPreviewModel model,SimDescription d,uint look)
  {
   if(look==0||d==null)return;
   try{
    if((look&1)!=0)World.ObjectSetGhostState(model.ObjectId,d.IsEP11Bot?23u:(uint)d.DeathStyle,(uint)d.AgeGenderSpecies);
    if((look&2)!=0)World.ObjectSetVisualOverride(model.ObjectId,eVisualOverrideTypes.Vampire,null);
    else if((look&4)!=0)World.ObjectSetVisualOverride(model.ObjectId,eVisualOverrideTypes.Werewolf,null);
    else if((look&8)!=0)World.ObjectSetVisualOverride(model.ObjectId,eVisualOverrideTypes.Genie,null);
    if((look&16)!=0)World.ObjectSetVisualOverride(model.ObjectId,eVisualOverrideTypes.Alien,null);
   }
   catch(ResetException){throw;}
   catch(Exception ex){ClothingDiagnostics.Record("preview3d","occult-look exception; "+ex,null,null);Bootstrap.Error("Clothing preview occult look",ex);}
  }
  private void ApplyLighting(ClothingPreviewModel model)
  {
   try{World.ObjectSetCustomLightRig(model.ObjectId,"cas");}
   catch(ResetException){throw;}
   catch(Exception ex){ClothingDiagnostics.Record("preview3d","light-rig exception; "+ex,null,null);Bootstrap.Error("Clothing preview lighting",ex);}
  }
  private static ClothingPreviewModel CreateModel(Request request,SimOutfit outfit)
  {
   string scriptClass=typeof(ClothingPreviewModel).FullName;
   // Native class filtering recurses for names outside Sims3 (see namespace_probe.json).
   if(!scriptClass.StartsWith("Sims3.Gameplay.Objects.",StringComparison.Ordinal))throw new InvalidOperationException("Invalid native preview script namespace.");
   Hashtable data=new Hashtable();data["simOutfitKey"]=outfit.Key;data["scriptClass"]=scriptClass;
   data["rigKey"]=CASUtils.GetRigKeyForAgeGenderSpecies(request.Flags);data["enableSimPoseProcessing"]=1u;data["animationRunsInRealtime"]=1u;
   SimInitParameters init=new SimInitParameters(request.Source);init.AddToObjectManager=false;
   GameObject created=GlobalFunctions.CreateObjectWithOverrides("GameSim",Vector3.Zero,0,Vector3.UnitZ,data,init)as GameObject;
   ClothingPreviewModel model=created as ClothingPreviewModel;
   if(model==null){if(created!=null&&!created.HasBeenDestroyed)created.Destroy();throw new InvalidOperationException("No se pudo crear el modelo temporal de ropa.");}
   Sims3.SimIFace.Objects.EnableDropShadow(model.ObjectId,false);return model;
  }
  private static SimOutfit BuildCatalog(Request request)
  {
   // The filtered age/gender may have no corresponding household member.
   // Adapt a builder only; never create or age a real SimDescription.
   SimOutfit basis=ClothingCollection.DefaultOutfit(request.Source,request.Category);if(basis==null)return null;
   using(SimBuilder builder=new SimBuilder()){
    builder.UseCompression=true;OutfitUtils.SetOutfit(builder,basis,request.Source,ulong.MaxValue,false);
    OutfitCategories category=ClothingOutfits.NativeCategory(request.Category);
    if(request.Flags!=request.Source.AgeGenderSpecies){builder.Age=request.Flags&CASAgeGenderFlags.AgeMask;builder.Gender=request.Flags&CASAgeGenderFlags.GenderMask;builder.Species=CASAgeGenderFlags.Human;builder.MorphFat=builder.MorphFit=builder.MorphThin=builder.MorphSpecial=0;OutfitUtils.MakeAgeAppropriate(builder,category,request.Source);OutfitUtils.MakeGenderAppropriate(builder,category,request.Source);}
    foreach(ClothingGarment garment in request.Garments){
     ClothingCollection.LoadDesign(garment);BodyTypes body=(BodyTypes)garment.Body;
     if(body==BodyTypes.FullBody)builder.RemoveParts(BodyTypes.UpperBody,BodyTypes.LowerBody);else if(body==BodyTypes.UpperBody||body==BodyTypes.LowerBody)builder.RemoveParts(BodyTypes.FullBody);
     builder.RemoveParts(body);CASPart part=new CASPart(garment.Part);if(!builder.AddPart(part))return null;ClothingCollection.ApplyDesign(builder,part,garment);
    }
    OutfitUtils.AddMissingParts(builder,category,false,request.Source,false);
    SimOutfit result=new SimOutfit(builder.CacheOutfit("ElanvrOFB.Preview."+(++sSerial)));if(result.IsValid)return result;result.Uncache();return null;
   }
  }
  private void AbortSwap(){if(mSwapping&&mModel!=null&&!mModel.HasBeenDestroyed)CASUtils.AbortDelayedModelSwap(mModel.ObjectId);mSwapping=false;}
  private void DestroyModel()
  {
   try{AbortSwap();}finally{
    ClothingPreviewModel model=mModel;mModel=null;mCurrent=ResourceKey.kInvalidResourceKey;
    if(model!=null){try{if(mScene!=null&&!mScene.Disposed)mScene.RemoveObject(model.ObjectId);}finally{if(!model.HasBeenDestroyed)model.Destroy();}}
    if(mScene!=null&&!mScene.Disposed)mScene.Visible=false;
   }
  }
  private void FlushRetired()
  {
   if(mRunning)return;
   for(int n=mRetired.Count-1;n>=0;n--){SimOutfit outfit=mRetired[n];if(!mDisposed&&(mRunning||outfit.Key==mCurrent||mDesired!=null&&mDesired.Outfit!=null&&outfit.Key==mDesired.Outfit.Key))continue;mRetired.RemoveAt(n);outfit.Uncache();}
  }
  // The imported pet camera widget operates this existing scene only.
  public void AdjustPetView(float yaw,float zoom)
  {if(!Alive||mDesired==null||(mDesired.Flags&CASAgeGenderFlags.SpeciesMask)==CASAgeGenderFlags.Human)return;mYaw+=yaw;mZoom=Math.Max(MinZoom,Math.Min(2f,mZoom+zoom));Frame();}
  // Native salon window: the camera puck's rotate petals turn humans too.
  public void AdjustView(float yaw,float zoom)
  {if(!Alive||mDesired==null)return;mYaw+=yaw;mZoom=Math.Max(MinZoom,Math.Min(2f,mZoom+zoom));Frame();}
  // Pets open framed at zoom .6 (PetSelectionDialog): with the human floor of .5 'zoom in' worked
  // once and then did nothing. Pets may come closer.
  private float MinZoom{get{return mDesired!=null&&(mDesired.Flags&CASAgeGenderFlags.SpeciesMask)!=CASAgeGenderFlags.Human?.2f:.5f;}}
  public void Camera(int mode){mCamera=mode;mZoom=1f;mYaw=mode==2?(float)Math.PI/2:.36f;Frame();}
  private void Frame(){if(!Alive||mModel==null)return;if(mCamera==1)mScene.FrameHead();else mScene.FrameAll();mScene.SetCameraOrientation(mYaw,0f,0f,mZoom);}
  private void Down(WindowBase sender,UIMouseEventArgs e){if(!Alive||e.MouseKey!=MouseKeys.kMouseLeft)return;mDragging=true;mDrag=e.MousePosition;UIManager.SetCaptureTarget(InputContext.kICMouse,mScene);e.Handled=true;}
  private void Up(WindowBase sender,UIMouseEventArgs e){if(!mDragging)return;ReleaseCapture();e.Handled=true;}
  private void Move(WindowBase sender,UIMouseEventArgs e){if(!mDragging||!Alive)return;mYaw-=(e.MousePosition.x-mDrag.x)*.018f;mDrag=e.MousePosition;Frame();e.Handled=true;}
  private void Wheel(WindowBase sender,UIMouseEventArgs e){if(!Alive)return;mZoom=Math.Max(MinZoom,Math.Min(2f,mZoom+(e.MouseWheelDelta>0?-.1f:.1f)));Frame();e.Handled=true;}
  private void ReleaseCapture(){if(mDragging){mDragging=false;UIManager.ReleaseCapture(InputContext.kICMouse,mScene);}}
  public void Dispose()
  {
   if(mDisposed)return;Trace("close begin");mDisposed=true;mDesired=null;Open.Remove(this);
   try{ReleaseCapture();if(mScene!=null&&!mScene.Disposed){mScene.MouseDown-=Down;mScene.MouseUp-=Up;mScene.MouseMove-=Move;mScene.MouseWheel-=Wheel;}DestroyModel();}
   finally{FlushRetired();Trace("close end");}
  }
  public static void StopAll(){foreach(ClothingSimPreview view in new List<ClothingSimPreview>(Open))try{view.Dispose();}catch(Exception ex){Bootstrap.Error("Clothing 3D cleanup",ex);}Open.Clear();}
 }
}
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 [Persistable(false)]public sealed class ClothingPreviewModel:GameObject
 {
  [Persistable(false)]private StateMachineClient mDriver;
  public void StartIdle(CASAgeGenderFlags flags)
  {
   if(mDriver!=null)return;
   CASAgeGenderFlags species=flags&CASAgeGenderFlags.SpeciesMask;
   if(species==CASAgeGenderFlags.Cat||species==CASAgeGenderFlags.Dog||species==CASAgeGenderFlags.LittleDog){
    // Native CASSim.Init/RestartIdle use Enter -> BodyLoops for the pet CAS
    // graph. A human Standing pose is incompatible with the quadruped rig.
    mDriver=StateMachineClient.Acquire(this,"cas");if(mDriver==null)return;
    mDriver.SetActor("x",this);mDriver.SetParameter("x:Species",species==CASAgeGenderFlags.Cat?Species.cat:species==CASAgeGenderFlags.Dog?Species.dog:Species.littleDog);
    mDriver.SetParameter("x:age",CASLogic.AgeFromFlags(flags&CASAgeGenderFlags.AgeMask));mDriver.SetParameter("SitPosture",false);
    mDriver.EnterState("x","Enter");mDriver.RequestState(false,"x","BodyLoops");return;
   }
   mDriver=StateMachineClient.Acquire(this,"cas");if(mDriver==null)return;
   mDriver.AddInterest<TraitNames>();mDriver.AddInterest<BuffNames>();mDriver.AddInterest<MoodFlavor>();
   mDriver.SetActor("x",this);mDriver.SetParameter("x:Species",Species.human);mDriver.SetParameter("x:age",CASLogic.AgeFromFlags(flags&CASAgeGenderFlags.AgeMask));
   mDriver.EnterState("x","standing");mDriver.RequestState(false,"x","standing",DriverRequestFlags.kInterrupt);
  }
  public override void Dispose(){StateMachineClient driver=mDriver;mDriver=null;try{if(driver!=null)try{driver.Reset();}finally{driver.Dispose();}}finally{base.Dispose();}}
 }
}
