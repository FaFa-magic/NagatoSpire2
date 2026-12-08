using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public abstract class SakuraBarrageRelicModel : NagatoRelicModel
{
	private bool _triggered;

	public override RelicRarity Rarity => RelicRarity.Starter;

	protected abstract decimal LargeShellDamage { get; }

	protected abstract decimal SmallShellDamage { get; }

	protected virtual int ShellsRequired => 1;

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.Static(StaticHoverTip.Block),
		HoverTipFactory.FromPower<PlatingPower>(),
		HoverTipFactory.FromCard<Shell>()
	];

	[SavedProperty]
	public bool Triggered
	{
		get => _triggered;
		set
		{
			AssertMutable();
			_triggered = value;
		}
	}

	public override Task BeforeCombatStart()
	{
		Triggered = false;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Triggered
			|| cardPlay.Player != Owner
			|| cardPlay.Card is not Shell
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
			return;

		if (ShellsRequired > 1 && CombatManager.Instance.History.CardPlaysFinished.Count(entry =>
			entry.CardPlay.Player == Owner && entry.CardPlay.Card is Shell) < ShellsRequired)
			return;

		Triggered = true;
		Flash();
		await NagatoSakuraBarrageCmd.Fire(choiceContext, Owner, LargeShellDamage, SmallShellDamage);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		Triggered = false;
		return Task.CompletedTask;
	}
}
