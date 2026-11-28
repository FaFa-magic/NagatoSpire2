using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Commands;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public abstract class SakuraBarrageRelicModel : NagatoRelicModel
{
	private const int ShellsPerBarrage = 3;
	private int _shellsPlayed;
	public override RelicRarity Rarity => RelicRarity.Starter;
	public override bool ShowCounter => CombatManager.Instance.IsInProgress;
	public override int DisplayAmount => ShellsPlayed;
	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Cards", ShellsPerBarrage),
		new IntVar("LargeDamage", SakuraBarragePattern.LargeDamage), new IntVar("SmallDamage", SakuraBarragePattern.SmallDamage)
	];

	[SavedProperty]
	public int ShellsPlayed
	{
		get => _shellsPlayed;
		set
		{
			AssertMutable();
			_shellsPlayed = Math.Clamp(value, 0, ShellsPerBarrage);
			Status = _shellsPlayed >= ShellsPerBarrage ? RelicStatus.Disabled
				: _shellsPlayed == ShellsPerBarrage - 1 ? RelicStatus.Active : RelicStatus.Normal;
			InvokeDisplayAmountChanged();
		}
	}

	public override Task BeforeCombatStart()
	{
		ShellsPlayed = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Player != Owner || cardPlay.Card is not Shell || ShellsPlayed >= ShellsPerBarrage ||
			Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		ShellsPlayed++;
		if (ShellsPlayed != ShellsPerBarrage)
			return;
		Flash();
		await NagatoSakuraBarrageCmd.Fire(choiceContext, Owner, DynamicVars["LargeDamage"].BaseValue, DynamicVars["SmallDamage"].BaseValue);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ShellsPlayed = 0;
		return Task.CompletedTask;
	}
}
