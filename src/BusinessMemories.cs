using System;
using System.Reflection;
using Sims3.Gameplay;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.UI;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.UI;
using Sims3.UI.Hud;
namespace Elanvr.OpenForBusiness
{
 // 0.40.10 (user, TS2 difference 15): the EP3 business memories, kept as custom memories of Generations.
 // They are plain native records: the scrapbook still shows them without this mod.
 public static class BusinessMemories
 {
  public static void Opened(BusinessData business,bool another)
  {
   TalentData talents=Registry.Talents(business.OwnerSimId);if(talents.FirstBusinessRemembered)return;talents.FirstBusinessRemembered=true;if(another)return;
   Add(Owner(business),OFBLocalization.Text("Abrió su primer negocio"),OFBLocalization.Text("¡Abrir aquel negocio fue emocionante! Quiero abrir más negocios."),business);
  }
  public static void TopRank(BusinessData business)
  {Add(Owner(business),OFBLocalization.Text("Logró llevar un negocio a la máxima categoría"),OFBLocalization.Text("Invertir tanto esfuerzo en este negocio lo ha elevado a la máxima categoría. Es hora de que mis ganancias se disparen..."),business);}
  public static void Award(BusinessData business)
  {Add(Owner(business),OFBLocalization.Text("Ganó el premio «Lo mejor de lo mejor»"),OFBLocalization.Text("¡La verdad es que vale la pena llevar un negocio de éxito! Me pregunto dónde colocaré el premio..."),business);}
  public static void Badge(Sim sim,BadgeKind kind,float before,float after)
  {
   if(BusinessRules.BadgeLevel(before)>=3||BusinessRules.BadgeLevel(after)<3)return;
   switch(kind)
   {
    case BadgeKind.Sales:Add(sim,OFBLocalization.Text("Especialista en ventas"),OFBLocalization.Text("¿Duda? ¿No logra decidirse? No es problema... He aprendido todo lo que hace falta sobre el juego de las ventas."),null);break;
    case BadgeKind.Cashier:Add(sim,OFBLocalization.Text("Especialista en caja"),OFBLocalization.Text("Coger el dinero... dar el cambio... meter las compras en la bolsa... ¡Siguiente!"),null);break;
    case BadgeKind.Restock:Add(sim,OFBLocalization.Text("Especialista en reposición"),OFBLocalization.Text("Pones el objeto del que no hay existencias aquí, pones el objeto del que no hay existencias allá, y así hasta reponerlo todo..."),null);break;
    case BadgeKind.Cosmetology:Add(sim,OFBLocalization.Text("Especialista en estilismo"),OFBLocalization.Text("Tu pelo y tu rostro son el lienzo con el que yo juego..."),null);break;
    case BadgeKind.Flowers:Add(sim,OFBLocalization.Text("Especialista en preparación de flores"),OFBLocalization.Text("Tanto estornudar y pincharse con las espinas no fue en vano... ¡Ahora domino este campo!"),null);break;
    case BadgeKind.Toys:Add(sim,OFBLocalization.Text("Especialista en fabricación de juguetes"),OFBLocalization.Text("He fabricado más juguetes que Papá Noel... ¡Ahora esto es un juego para mí!"),null);break;
    case BadgeKind.Robotics:Add(sim,OFBLocalization.Text("Especialista en robótica"),OFBLocalization.Text("Ahora que domino estos procesos, me pregunto qué puede hacer Servo por mí."),null);break;
   }
  }
  private static Sim Owner(BusinessData business){return business.PublicCommunity?null:Registry.Owner(business);}
  // Some languages keep the masculine and feminine wording in one entry, "his|hers".
  public static string Gendered(string text,bool female)
  {int cut=text.IndexOf('|');return cut<0?text:female?text.Substring(cut+1):text.Substring(0,cut);}
  private static void Add(Sim sim,string name,string description,BusinessData business)
  {
   try
   {
    if(sim==null||sim.HasBeenDestroyed||!sim.IsSelectable||!GameUtils.IsInstalled(ProductVersion.EP4)||OptionsModel.GetMemoryMode()==OptionsDialog.MemoriesMode.Disabled)return;
    int generation=Bootstrap.Generation;name=Gendered(name,sim.IsFemale);description=Gendered(description,sim.IsFemale);
    // The photograph needs a task of its own, as the native memories do.
    Simulator.AddObject(new Sims3.UI.OneShotFunctionTask(delegate{
     try{if(generation==Bootstrap.Generation&&!sim.HasBeenDestroyed)Write(sim,name,description,business);}
     catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BusinessMemories.Write",ex);}
    }));
   }
   catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("BusinessMemories.Add",ex);}
  }
  private static void Write(Sim sim,string name,string description,BusinessData business)
  {
   LifeEventManager manager=sim.SimDescription.LifeEventManager;if(manager==null||!manager.IsValid||manager.HasReachedMaximumLimit())return;
   const BindingFlags all=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
   Type type=typeof(LifeEventManager).GetNestedType("LifeEvent",BindingFlags.Public|BindingFlags.NonPublic);if(type==null)return;
   ConstructorInfo create=type.GetConstructor(all,null,new Type[]{typeof(string),typeof(string),typeof(ResourceKey)},null);
   MethodInfo add=typeof(LifeEventManager).GetMethod("AddCustomLifeEvent",all,null,new Type[]{type},null),visible=typeof(LifeEventManager).GetMethod("OnLifeEventBecameVisible",all,null,Type.EmptyTypes,null);
   if(create==null||add==null||visible==null)return;
   ResourceKey photo=ResourceKey.kInvalidResourceKey;Lot lot=sim.LotCurrent;
   if(GameStates.IsLiveState&&lot!=null&&lot.IsActive)
   {
    photo=World.CapturePhoto(PaintingStyle.Normal,business!=null&&lot.LotId==business.LotId?new ObjectGuid[]{sim.ObjectId,new ObjectGuid(lot.LotId)}:new ObjectGuid[]{sim.ObjectId});
    Simulator.Sleep(0u);if(sim.HasBeenDestroyed)return;
   }
   object memory=create.Invoke(new object[]{name,description,photo});((ILifeEvent)memory).UpdateNature(LifeEventNature.Positive);
   add.Invoke(manager,new object[]{memory});visible.Invoke(manager,null);
   VisualEffect.FireOneShotEffect("ep4MemoriesHappyFx",sim,Sim.FXJoints.HatGrip,VisualEffect.TransitionType.SoftTransition);
   Bootstrap.Trace("BUSINESS_MEMORY; sim="+sim.SimDescription.SimDescriptionId+"; name="+name+"; photo="+(photo!=ResourceKey.kInvalidResourceKey));
  }
 }
}
