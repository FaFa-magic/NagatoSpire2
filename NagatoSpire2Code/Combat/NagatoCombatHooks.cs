using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

[RegisterSingleton]
public sealed class NagatoCombatHooks() : HookedSingletonModel(HookType.Combat)
{
	public override Task BeforeCombatStart() => KawakazeIntelligence.Apply(CurrentCombatState);

	public override Task AfterCardChangedPiles(CardModel card, PileType oldPileType, AbstractModel? clonedBy)
	{
		NagatoLoadingPile.AfterCardChangedPiles(card);
		return Task.CompletedTask;
	}

	public override Task AfterFlush(PlayerChoiceContext choiceContext, Player player,
		IReadOnlyCollection<CardModel> flushedCards, IReadOnlyCollection<CardModel> retainedCards) =>
		NagatoLoadingPile.PackAfterFlush(choiceContext, player);

	public override Task AfterCombatEnd(CombatRoom room)
	{
		KawakazeIntelligence.AfterCombatEnd(room);
		foreach (var player in room.CombatState.Players)
		{
			NagatoChoiceHistory.Clear(player);
			NagatoLoadingPile.Clear(player);
		}
		return Task.CompletedTask;
	}
}
