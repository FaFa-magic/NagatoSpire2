using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rooms;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public sealed class ThreefoldSeal : NagatoRelicModel
{
	private int? _activationTurn;

	public override RelicRarity Rarity => RelicRarity.Ancient;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];
	protected override bool IncludeEnergyHoverTip => true;

	public override Task BeforeCombatStart() => Reset();
	public override Task AfterCombatEnd(CombatRoom room) => Reset();

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (_activationTurn.HasValue || cardPlay.Player != Owner || !CombatManager.Instance.IsInProgress ||
			Owner.PlayerCombatState is not { } state || Owner.Creature.IsDead ||
			Owner.Creature.CombatState is not { } combat)
			return Task.CompletedTask;
		var types = CombatManager.Instance.History.CardPlaysFinished
			.Where(entry => entry.CardPlay.Player == Owner && entry.HappenedThisTurn(combat))
			.Select(entry => entry.CardPlay.Card.Type).ToHashSet();
		if (types.Contains(CardType.Attack) && types.Contains(CardType.Skill) && types.Contains(CardType.Power))
		{
			AssertMutable();
			_activationTurn = state.TurnNumber;
			Status = RelicStatus.Active;
			Flash();
		}
		return Task.CompletedTask;
	}

	public override async Task AfterEnergyReset(Player player)
	{
		if (_activationTurn is not { } activationTurn || player != Owner ||
			player.PlayerCombatState is not { } state || state.TurnNumber <= activationTurn ||
			player.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;
		Flash();
		await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, player);
	}

	private Task Reset()
	{
		AssertMutable();
		_activationTurn = null;
		Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}
}
