using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class ZFlag : NagatoRelicModel
{
	private bool _triggered;
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(1m), new PowerVar<DexterityPower>(1m)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromCard<Shell>(), HoverTipFactory.FromPower<StrengthPower>(), HoverTipFactory.FromPower<DexterityPower>()];

	[SavedProperty]
	public bool Triggered
	{
		get => _triggered;
		set
		{
			AssertMutable();
			_triggered = value;
			Status = value ? RelicStatus.Disabled : RelicStatus.Normal;
		}
	}

	public override Task BeforeCombatStart()
	{
		Triggered = false;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Triggered || cardPlay.Player != Owner || cardPlay.Card is not Shell ||
			Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		Triggered = true;
		Flash();
		await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, DynamicVars["StrengthPower"].BaseValue, Owner.Creature, null);
		await PowerCmd.Apply<DexterityPower>(choiceContext, Owner.Creature, DynamicVars["DexterityPower"].BaseValue, Owner.Creature, null);
	}
}
