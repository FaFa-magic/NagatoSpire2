using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Ancient;

public sealed class SakuraKagura() : NagatoCardModel(3, CardType.Attack, CardRarity.Ancient, TargetType.AllEnemies)
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Readiness];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(7m, ValueProp.Move),
		new IntVar("Hits", 2)
	];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
	[
		HoverTipFactory.FromCard<Warhead>(IsUpgraded),
		HoverTipFactory.FromCard<ShellBody>(IsUpgraded),
		HoverTipFactory.FromCard<ShellTail>(IsUpgraded)
	];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		.. ModelDb.Card<Warhead>().RunAssetPaths,
		.. ModelDb.Card<ShellBody>().RunAssetPaths,
		.. ModelDb.Card<ShellTail>().RunAssetPaths
	];

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (CombatState is not { } combat)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.WithHitCount(DynamicVars["Hits"].IntValue)
			.FromCard(this, cardPlay)
			.TargetingAllOpponents(combat)
			.WithHitFx("vfx/vfx_attack_blunt")
			.Execute(choiceContext);
	}

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (card != this
			|| CombatState is not { } combat
			|| Owner.Creature.IsDead
			|| CombatManager.Instance.IsOverOrEnding)
			return;

		CardModel[] generated =
		[
			combat.CreateCard<Warhead>(Owner),
			combat.CreateCard<ShellBody>(Owner),
			combat.CreateCard<ShellTail>(Owner)
		];

		if (IsUpgraded)
			foreach (var item in generated)
				CardCmd.Upgrade(item);

		await CardPileCmd.AddGeneratedCardsToCombat(generated, PileType.Hand, Owner);
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
