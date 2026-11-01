using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Combat;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

public sealed class EvernightLantern() : NagatoAmbushCardModel(1, CardType.Skill, CardRarity.Common, TargetType.Self), INagatoSalvageCard
{
	private int _salvageCount = 3;

	[SavedProperty]
	public int SalvageCount
	{
		get => _salvageCount;
		set
		{
			AssertMutable();
			_salvageCount = Math.Clamp(value, 0, 999999999);
			DynamicVars["Salvage"].BaseValue = _salvageCount;
		}
	}

	[SavedProperty]
	public bool SalvageUpgradeHandled { get; set; }

	public override IEnumerable<CardKeyword> CanonicalKeywords =>
		[.. base.CanonicalKeywords, CardKeyword.Exhaust, NagatoKeywords.Salvage, NagatoKeywords.Choice];
	protected override IEnumerable<DynamicVar> CanonicalVars =>
		[.. base.CanonicalVars, new IntVar("Salvage", SalvageCount), new PowerVar<PlatingPower>(2m), new CardsVar(1)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.FromPower<PlatingPower>()];

	public override Task BeforeCombatStart()
	{
		if (Pile?.IsCombatPile == true)
			AmbushCount = DeckVersion is INagatoSalvageCard original ? original.SalvageCount : SalvageCount;
		return Task.CompletedTask;
	}

	protected override async Task OnAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat || CombatManager.Instance.IsOverOrEnding || Owner.Creature.IsDead)
			return;
		var plating = combat.CreateCard<PlatingOffering>(Owner);
		plating.SourceCard = this;
		plating.DynamicVars["PlatingPower"].BaseValue = DynamicVars["PlatingPower"].BaseValue;
		CardModel[] options = [plating, combat.CreateCard<LanternInsight>(Owner)];
		await NagatoChoiceCmd.Choose(choiceContext, Owner, options);
	}

	public override Task AfterCombatEnd(CombatRoom room) => NagatoSalvageCmd.AfterCombat(this, this);

	protected override void OnUpgrade()
	{
		if (SalvageUpgradeHandled)
			return;
		SalvageUpgradeHandled = true;
		NagatoSalvageCmd.Upgrade(this, this);
	}
}
