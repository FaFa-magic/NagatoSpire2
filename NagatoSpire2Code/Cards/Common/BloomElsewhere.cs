using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Rewards;
using NagatoSpire2.NagatoSpire2Code.Commands;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class BloomElsewhere() : NagatoSalvageCardModel(0, CardType.Skill, CardRarity.Common, TargetType.Self, 2)
{
	private bool _salvageUpgradeHandled;

	[SavedProperty]
	public bool SalvageUpgradeHandled
	{
		get => _salvageUpgradeHandled;
		set
		{
			AssertMutable();
			_salvageUpgradeHandled = value;
		}
	}

	public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, CardKeyword.Exhaust];

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Owner.RunState.CurrentRoom is CombatRoom room)
			room.AddExtraReward(Owner, new CardUpgradeReward(Owner));
		return Task.CompletedTask;
	}

	protected override void OnUpgrade()
	{
		if (SalvageUpgradeHandled)
			return;
		SalvageUpgradeHandled = true;
		NagatoSalvageCmd.Upgrade(this, this);
	}
}
