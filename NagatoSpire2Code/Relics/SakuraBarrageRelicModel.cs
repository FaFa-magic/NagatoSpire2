using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public abstract class SakuraBarrageRelicModel : NagatoRelicModel
{
	private int _shellsPlayed;

	public override RelicRarity Rarity => RelicRarity.Starter;

	public override bool ShowCounter => IsMutable;
	public override int DisplayAmount => ShellsPlayed;

	protected abstract decimal LargeShellDamage { get; }

	protected abstract decimal SmallShellDamage { get; }

	protected abstract int ShellsRequired { get; }

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.Static(StaticHoverTip.Block),
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromCard<Shell>()
	];

	[SavedProperty]
	public int ShellsPlayed
	{
		get => _shellsPlayed;
		set
		{
			AssertMutable();
			_shellsPlayed = value;
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || cardPlay.Card is not Shell)
			return;

		ShellsPlayed = (ShellsPlayed + 1) % ShellsRequired;
		if (ShellsPlayed != 0 || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		Flash();
		await NagatoSakuraBarrageCmd.Fire(choiceContext, Owner, LargeShellDamage, SmallShellDamage);
	}
}
