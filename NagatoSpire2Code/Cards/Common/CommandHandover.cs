using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class CommandHandover() : NagatoCardModel(3, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	private int _handOwnerSlot = -1;

	[SavedProperty]
	public int HandOwnerSlot
	{
		get => _handOwnerSlot;
		set
		{
			AssertMutable();
			_handOwnerSlot = value;
		}
	}

	public override bool GainsBlock => true;

	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Retain,
		NagatoKeywords.Readiness
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<VigorPower>(9m),
		new BlockVar(9m, ValueProp.Move)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<VigorPower>()];

	public override async Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		if (card != this)
			return;

		var previous = HandOwnerSlot >= 0
			? Owner.RunState.Players.ElementAtOrDefault(HandOwnerSlot)
			: oldPileType == PileType.Hand ? Owner : null;
		var current = Pile?.Type == PileType.Hand ? Owner : null;
		HandOwnerSlot = current?.RunState.GetPlayerSlotIndex(current) ?? -1;

		if (previous == current || CombatManager.Instance.IsOverOrEnding)
			return;

		if (previous is { PlayerCombatState: not null, Creature.IsDead: false })
			await CreatureCmd.GainBlock(previous.Creature, DynamicVars.Block, null);

		if (current is { PlayerCombatState: not null, Creature.IsDead: false } &&
			!CombatManager.Instance.IsOverOrEnding)
			await PowerCmd.Apply<VigorPower>(
				new BlockingPlayerChoiceContext(),
				current.Creature,
				DynamicVars["VigorPower"].BaseValue,
				current.Creature,
				this);
	}

	protected override void AfterCloned()
	{
		base.AfterCloned();
		HandOwnerSlot = -1;
	}

	protected override void OnUpgrade()
	{
		DynamicVars["VigorPower"].UpgradeValueBy(3m);
		DynamicVars.Block.UpgradeValueBy(3m);
	}
}
