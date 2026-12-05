using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Rewards;
using STS2RitsuLib.Interop.AutoRegistration;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Event;

[RegisterCard(typeof(EventCardPool))]
public sealed class BloomElsewhere()
	: NagatoSalvageCardModel(0, CardType.Skill, CardRarity.Event, TargetType.Self, 2)
{
	private bool _salvageUpgradeHandled;

	public override CardPoolModel VisualCardPool => ModelDb.CardPool<NagatoCardPool>();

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

	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		.. base.CanonicalKeywords,
		CardKeyword.Exhaust
	];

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
