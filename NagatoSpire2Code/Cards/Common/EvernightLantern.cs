using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using NagatoSpire2.NagatoSpire2Code.Afflictions;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class EvernightLantern() : NagatoCardModel(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<IntangiblePower>(1m)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromPower<IntangiblePower>(),
		HoverTipFactory.Static(StaticHoverTip.Transform)
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		await PowerCmd.Apply<IntangiblePower>(
			choiceContext,
			Owner.Creature,
			DynamicVars["IntangiblePower"].BaseValue,
			Owner.Creature,
			this);

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card != this ||
			Affliction is Sealed ||
			Owner.PlayerCombatState is not { } state ||
			Pile != state.Hand ||
			HasBeenRemovedFromState ||
			!IsTransformable ||
			Owner.Creature.IsDead ||
			CombatManager.Instance.IsOverOrEnding)
			return;

		var result = await CardCmd.TransformToRandom(this, Owner.RunState.Rng.CombatCardGeneration);
		if (IsUpgraded && result.success)
			CardCmd.Upgrade(result.cardAdded);
	}

	protected override void OnUpgrade() { }
}
