using System;
using System.Collections;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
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
  private Request mDesired,mApplied;private ClothingPreviewModel mModel;private CASAgeGenderFlags mModelFlags;
  private ResourceKey mCurrent;private bool mDisposed,mQueued,mRunning,mSwapping,mDragging;private float mYaw=.36f,mZoom=1f;private int mCamera;private Vector2 mDrag;
  public ClothingSimPreview(WindowBase scene,WindowBase status)
  {
   mScene=scene as BabyMakerSceneWindow;mStatus=status;mGeneration=Bootstrap.Generation;
   if(mStatus!=null)mStatus.IgnoreMouse=true;
   if(mScene==null)throw new InvalidOperationException("No se pudo cargar el control nativo de vista 3D.");
   mScene.IgnoreMouse=false;mScene.Visible=false;
   mScene.MouseDown+=Down;mScene.MouseUp+=Up;mScene.MouseMove+=Move;mScene.MouseWheel+=Wheel;
   Open.Add(this);Status("Cargando vista 3D...");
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
   string signature="catalog|"+source.SimDescriptionId+"|"+(uint)flags+"|"+(int)category+"|"+ClothingCollection.SelectionSignature(garments);
   if(mDesired!=null&&mDesired.Signature==signature)return;
   List<ClothingGarment> copied=new List<ClothingGarment>();foreach(ClothingGarment g in garments)copied.Add(g.Copy());
   mDesired=new Request{Source=source,Flags=flags,Category=category,Garments=copied,Signature=signature};Queue();
  }
  public void Clear(){mDesired=null;if(!mRunning){DestroyModel();FlushRetired();}Status("Selecciona una prenda");}
  public void Retire(SimOutfit outfit)
  {if(outfit==null)return;if(mDisposed&&!mRunning){outfit.Uncache();return;}if(!mRetired.Contains(outfit))mRetired.Add(outfit);if(!mRunning)FlushRetired();}
  private void Queue()
  {if(!Alive||mQueued||mRunning)return;mQueued=true;Bootstrap.Defer(delegate{mQueued=false;Run();});}
  private void Run()
  {
   if(!Alive||mRunning)return;mRunning=true;
   try{
    if(!mScene.InitScene())throw new InvalidOperationException("No se pudo inicializar la escena 3D.");
    while(Alive&&mDesired!=null&&mDesired!=mApplied){
     Request request=mDesired;SimOutfit outfit=request.Outfit;
     if(outfit==null){outfit=BuildCatalog(request);if(outfit!=null)mRetired.Add(outfit);}
     if(!Alive||request!=mDesired){FlushRetired();continue;}
     if(outfit==null||!outfit.IsValid)throw new InvalidOperationException("No se pudo componer el atuendo de vista previa.");
     if(mModel==null||mModelFlags!=request.Flags){DestroyModel();mModel=CreateModel(request,outfit);mModelFlags=request.Flags;if(!Alive){DestroyModel();break;}mScene.AddObject(mModel.ObjectId);}
     ClothingPreviewModel model=mModel;bool ready=false;mSwapping=true;Status("Cargando vista 3D...");
     CASUtils.SetOutfitInGameObjectDelayed(outfit.Key,model.ObjectId,delegate{ready=true;});
     DateTime deadline=DateTime.UtcNow.AddSeconds(20);
     while(Alive&&request==mDesired&&!ready&&DateTime.UtcNow<deadline)Simulator.Sleep(0);
     if(!Alive)break;
     if(request!=mDesired){AbortSwap();FlushRetired();continue;}
     if(!ready){AbortSwap();throw new TimeoutException("La carga del modelo 3D no termino a tiempo.");}
     CASUtils.CompleteDelayedModelSwap(model.ObjectId);mSwapping=false;
     CASUtils.SetBodyShapeInGameObject(outfit.MorphWeightA,outfit.MorphWeightB,outfit.MorphWeightC,outfit.MorphWeightD,model.ObjectId);
     model.StartIdle(request.Flags);
     if(!Alive)break;
     mCurrent=outfit.Key;mApplied=request;mScene.Visible=true;Frame();Status("");FlushRetired();
    }
   }catch(ResetException){throw;}catch(Exception ex){mApplied=mDesired;DestroyModel();Status("Vista 3D no disponible. Puedes continuar eligiendo ropa.");Bootstrap.Error("Clothing 3D preview",ex);}
   finally{mRunning=false;if(mDisposed||mDesired==null||!Alive)DestroyModel();FlushRetired();if(Alive&&mDesired!=null&&mDesired!=mApplied)Queue();}
  }
  private static ClothingPreviewModel CreateModel(Request request,SimOutfit outfit)
  {
   Hashtable data=new Hashtable();data["simOutfitKey"]=outfit.Key;data["scriptClass"]=typeof(ClothingPreviewModel).FullName;
   data["rigKey"]=CASUtils.GetRigKeyForAgeGenderSpecies(request.Flags);data["enableSimPoseProcessing"]=1u;data["animationRunsInRealtime"]=1u;
   SimInitParameters init=new SimInitParameters(request.Source);init.AddToObjectManager=false;
   ClothingPreviewModel model=GlobalFunctions.CreateObjectWithOverrides("GameSim",Vector3.Zero,0,Vector3.UnitZ,data,init)as ClothingPreviewModel;
   if(model==null)throw new InvalidOperationException("No se pudo crear el modelo temporal de ropa.");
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
  public void Camera(int mode){mCamera=mode;mZoom=1f;mYaw=mode==2?(float)Math.PI/2:.36f;Frame();}
  private void Frame(){if(!Alive||mModel==null)return;if(mCamera==1)mScene.FrameHead();else mScene.FrameAll();mScene.SetCameraOrientation(mYaw,0f,0f,mZoom);}
  private void Down(WindowBase sender,UIMouseEventArgs e){if(!Alive||e.MouseKey!=MouseKeys.kMouseLeft)return;mDragging=true;mDrag=e.MousePosition;UIManager.SetCaptureTarget(InputContext.kICMouse,mScene);e.Handled=true;}
  private void Up(WindowBase sender,UIMouseEventArgs e){if(!mDragging)return;ReleaseCapture();e.Handled=true;}
  private void Move(WindowBase sender,UIMouseEventArgs e){if(!mDragging||!Alive)return;mYaw-=(e.MousePosition.x-mDrag.x)*.018f;mDrag=e.MousePosition;Frame();e.Handled=true;}
  private void Wheel(WindowBase sender,UIMouseEventArgs e){if(!Alive)return;mZoom=Math.Max(.5f,Math.Min(2f,mZoom+(e.MouseWheelDelta>0?-.1f:.1f)));Frame();e.Handled=true;}
  private void ReleaseCapture(){if(mDragging){mDragging=false;UIManager.ReleaseCapture(InputContext.kICMouse,mScene);}}
  public void Dispose()
  {
   if(mDisposed)return;mDisposed=true;mDesired=null;Open.Remove(this);
   try{ReleaseCapture();if(mScene!=null&&!mScene.Disposed){mScene.MouseDown-=Down;mScene.MouseUp-=Up;mScene.MouseMove-=Move;mScene.MouseWheel-=Wheel;}DestroyModel();}
   finally{FlushRetired();}
  }
  public static void StopAll(){foreach(ClothingSimPreview view in new List<ClothingSimPreview>(Open))try{view.Dispose();}catch(Exception ex){Bootstrap.Error("Clothing 3D cleanup",ex);}Open.Clear();}
 }
 [Persistable(false)]public sealed class ClothingPreviewModel:GameObject
 {
  [Persistable(false)]private StateMachineClient mDriver;
  public void StartIdle(CASAgeGenderFlags flags)
  {
   if(mDriver!=null)return;
   mDriver=StateMachineClient.Acquire(this,"cas");if(mDriver==null)return;
   mDriver.AddInterest<TraitNames>();mDriver.AddInterest<BuffNames>();mDriver.AddInterest<MoodFlavor>();
   mDriver.SetActor("x",this);mDriver.SetParameter("x:Species",Species.human);mDriver.SetParameter("x:age",CASLogic.AgeFromFlags(flags&CASAgeGenderFlags.AgeMask));
   mDriver.EnterState("x","standing");mDriver.RequestState(false,"x","standing",DriverRequestFlags.kInterrupt);
  }
  public override void Dispose(){StateMachineClient driver=mDriver;mDriver=null;try{if(driver!=null)try{driver.Reset();}finally{driver.Dispose();}}finally{base.Dispose();}}
 }
}
