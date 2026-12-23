using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.Interfaces;
using Sims3.Gameplay.ObjectComponents;
using Sims3.Gameplay.Skills;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;
using Sims3.UI;

namespace Sims3.Gameplay.Rewards
{
	public class Certificate : GameObject, IAmPutInMailbox, INonPurgeableFromNPCInventory, IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, GameObject.IDoNotDuplicateOnClone
	{
		private sealed class ViewCertificate : Interaction<Sim, Certificate>
		{
			private sealed class Definition : InteractionDefinition<Sim, Certificate, ViewCertificate>
			{
				protected override bool Test(Sim a, Certificate target, bool isAutonomous, ref GreyedOutTooltipCallback greyedOutTooltipCallback)
				{
					return target.OwnerSimDescription != null;
				}
			}

			public static readonly InteractionDefinition Singleton = new Definition();

			protected override bool Run()
			{
				if (!Actor.RouteToObjectRadius(Target, kViewDistance))
				{
					return false;
				}
				StandardEntry();
				BeginCommodityUpdates();
				Target.SkillName = Target.SkillName;
				Actor.PlayReaction(ReactionTypes.ViewLike, ReactionSpeed.ImmediateWithoutOverlay);
				Actor.ShowTNSIfSelectable(Localization.LocalizeString(Target.OwnerSimDescription.IsFemale, "Gameplay/Excel/Skills/SkillList:CertificateRewardInscription" + Target.SkillName, Target.OwnerSimDescription, Target.AwardDate), StyledNotification.NotificationStyle.kGameMessagePositive, Target.ObjectId);
				if (Actor != Target.Owner && Target.Owner != null)
				{
					Actor.SocialComponent.AddRelationshipUpdate(Target.Owner, kViewStc, kViewStcDelta, kViewLtrDelta);
				}
				EndCommodityUpdates(true);
				StandardExit();
				return true;
			}

			public override void Cleanup()
			{
				Actor.SocialComponent.RemoveRelationshipUpdate(Target.Owner);
				base.Cleanup();
			}
		}

		private SkillNames mSkillName;

		public ulong OwnerSimDescriptionId;

		public DateAndTime AwardDate;

		[Tunable]
		public static float kViewDistance = 2f;

		[Tunable]
		public static CommodityTypes kViewStc = CommodityTypes.Friendly;

		[Tunable]
		public static float kViewStcDelta = 30f;

		[Tunable]
		public static float kViewLtrDelta = 30f;

		public SkillNames SkillName
		{
			get
			{
				return mSkillName;
			}
			set
			{
				mSkillName = value;
				SetMaterial("certificateReward" + mSkillName);
			}
		}

		public SimDescription OwnerSimDescription
		{
			get
			{
				return SimDescription.Find(OwnerSimDescriptionId);
			}
			set
			{
				if (value == null)
				{
					OwnerSimDescriptionId = 0uL;
				}
				else
				{
					OwnerSimDescriptionId = value.SimDescriptionId;
				}
			}
		}

		public Sim Owner
		{
			get
			{
				SimDescription ownerSimDescription = OwnerSimDescription;
				if (ownerSimDescription == null)
				{
					return null;
				}
				return ownerSimDescription.CreatedSim;
			}
		}

		public override void OnCreation()
		{
			base.OnCreation();
			AwardDate = SimClock.CurrentTime();
		}

		public override void OnStartup()
		{
			AddComponent<ItemComponent>(new object[1] { ItemComponent.SimAndMailboxInventoryItem });
			AddFlags(FlagField.DoesNotStack);
			AddInteraction(ViewCertificate.Singleton);
		}

		public override bool PackForMovingOverride()
		{
			return true;
		}

		public void OnEnteringMailbox()
		{
		}

		public void OnRemovalFromMailbox(Sim actor)
		{
			if (OwnerSimDescription != null)
			{
				actor.ShowTNSIfSelectable(Localization.LocalizeString(OwnerSimDescription.IsFemale, "Gameplay/Excel/Skills/SkillList:CertificateRewardMessage" + SkillName, OwnerSimDescription, AwardDate), StyledNotification.NotificationStyle.kGameMessagePositive, ObjectId);
			}
		}

		public void OnTransferComplete(Sim actor)
		{
		}

		public bool CanTransferToVisibleList()
		{
			return true;
		}
	}
}
