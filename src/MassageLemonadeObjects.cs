using System;
using System.Collections.Generic;
using Elanvr.OpenForBusiness;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;
namespace Sims3.Gameplay.Objects.ElanvrBusiness
{
 // TS2 Open for Business lemonade stand (OBJD 7F9C13A1). Its eight cups are
 // real objects on ContainmentSlot_0..7 (TS2 slot_cup_1..8); price, last
 // walkby buyer and the fresh flag are the original object attributes.
 [Persistable]public sealed class LemonadeStand:GameObject
 {
  public int Price=LemonadeRules.DefaultPrice,PriceMode;public ulong LastWalkbyBuyer,AssignedOperatorId;public bool Fresh;
  [Persistable(false)]internal Sim Operator;[Persistable(false)]internal bool Making,CleanRequested,SmashRequested,SmashAcknowledged;[Persistable(false)]internal int MakeRequest;
  [Persistable(false)]internal LemonadeBuy Waiting;[Persistable(false)]internal Sim Smasher;
  public override void OnStartup(){base.OnStartup();Operator=null;Waiting=null;Smasher=null;Making=CleanRequested=SmashRequested=SmashAcknowledged=false;MakeRequest=0;ClearUseList();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);LemonadeService.AddInteractions(this);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)LemonadeService.Bind(this);});}
  public override void OnHandToolPlacement(){base.OnHandToolPlacement();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)LemonadeService.Bind(this);});}
  public override bool HandToolAllowUserPickup(){return Operator==null&&Waiting==null&&Smasher==null&&base.HandToolAllowUserPickup();}
  public override bool CanBeSold(){return Operator==null&&Smasher==null&&base.CanBeSold();}
  public override void OnHandToolPickup(ePickupTypeHandTool type){LemonadeService.RemoveCups(this);base.OnHandToolPickup(type);}
  public override void Dispose(){try{LemonadeService.Release(this);}finally{base.Dispose();}}
 }
 [Persistable]public sealed class LemonadeStandCrashed:GameObject
 {
  public override void OnStartup(){base.OnStartup();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);LemonadeService.AddCrashedInteractions(this);}
 }
 // TS2 cup (7F3BAFBA): 'Am I Spoiled' is derived from its making time (8 sim hours), 'fresh' from lemons.
 [Persistable]public sealed class LemonadeCup:GameObject
 {
  public bool Fresh;public double MadeAt;public ulong SellerId;
  public bool Spoiled{get{return Bootstrap.Now-MadeAt>=LemonadeRules.SpoilMinutes;}}
  public override void OnStartup(){base.OnStartup();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  public override bool HandToolAllowUserPickup(){return false;}public override bool CanBeSold(){return false;}public override bool CanBeRepossessed(bool doInUseCheck){return false;}
 }
 public abstract class MassageLemonadeProp:GameObject
 {
  public override void OnStartup(){base.OnStartup();foreach(uint footprint in GetFootprintNameHashes())DisableFootprint(footprint);Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);}
  public override bool HandToolAllowUserPickup(){return false;}public override bool CanBeSold(){return false;}public override bool CanBeRepossessed(bool doInUseCheck){return false;}
 }
 [Persistable]public sealed class LemonadeSpoon:MassageLemonadeProp{}
 [Persistable]public sealed class MassageOilBottle:MassageLemonadeProp{}
 [Persistable]public sealed class MassageStone:MassageLemonadeProp{}
 // TS2 Bon Voyage massage table (7F21F23E, semiglobal 7F514EE5): 'Cost for
 // Massage' (Shopping price), 'Assigned Masseuse' and the NPC masseuse id.
 // PriceMode: the Set Price dialog band (1..7) or 8 for a custom price; 0 = never set.
 [Persistable]public sealed class MassageTable:GameObject
 {
  public int Price=MassageRules.DefaultPrice,PriceMode;public ulong AssignedMasseuseId,NpcMasseuseId;
  [Persistable(false)]internal Sim Massagee,Masseuse,Attendant;[Persistable(false)]internal Elanvr.OpenForBusiness.MassageSession Session;[Persistable(false)]internal double LastVisited;
  public override void OnStartup(){base.OnStartup();Massagee=null;Masseuse=null;Attendant=null;Session=null;LastVisited=0;ClearUseList();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);MassageService.AddInteractions(this);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)MassageService.Bind(this);});}
  public override void OnHandToolPlacement(){base.OnHandToolPlacement();Sims3.SimIFace.Objects.EnableDropShadow(ObjectId,false);Bootstrap.Defer(delegate{if(!HasBeenDestroyed)MassageService.Bind(this);});}
  public override bool HandToolAllowUserPickup(){return Massagee==null&&Masseuse==null&&base.HandToolAllowUserPickup();}
  public override bool CanBeSold(){return Massagee==null&&Masseuse==null&&base.CanBeSold();}
  public override void Dispose(){try{MassageService.Release(this);}finally{base.Dispose();}}
 }
}
