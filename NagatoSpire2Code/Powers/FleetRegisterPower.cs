using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class FleetRegisterPower : NagatoPowerModel
{
	private sealed class Register
	{
		public int NextEntry;
		public readonly Dictionary<ModelId, CardPlay> FirstPlays = [];
	}

	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool UsesPackedIcon => true;
	protected override object InitInternalData() => new Register();

	internal CardPlay? FirstPlay(ModelId id)
	{
		var history = CombatManager.Instance.History;
		if (history.Entries is not IReadOnlyList<CombatHistoryEntry> entries)
			return history.CardPlaysStarted.FirstOrDefault(entry =>
				entry.CardPlay.Player == Owner.Player && entry.CardPlay.Card.Id == id)?.CardPlay;

		var register = GetInternalData<Register>();
		while (register.NextEntry < entries.Count)
		{
			if (entries[register.NextEntry++] is CardPlayStartedEntry { CardPlay: var play } && play.Player == Owner.Player)
				register.FirstPlays.TryAdd(play.Card.Id, play);
		}
		return register.FirstPlays.GetValueOrDefault(id);
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.Player is not { PlayerCombatState: not null } player || cardPlay.Player != player ||
			Amount <= 0 || Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		if (FirstPlay(cardPlay.Card.Id) != cardPlay)
			return;

		Flash();
		await CardPileCmd.Draw(choiceContext, Amount, player);
	}
}
