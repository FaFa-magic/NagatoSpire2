using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public sealed class FlagshipNominee : NagatoChoiceOption
{
	[SavedProperty]
	public ulong PlayerNetId { get; set; }

	public Player Candidate => Owner.RunState.Players.Single(player => player.NetId == PlayerNetId);

	public override Task OnChosen(PlayerChoiceContext choiceContext) => Task.CompletedTask;
}
