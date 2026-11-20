using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Multiplay;

public sealed class PassingFlame() : NagatoAmbushCardModel(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
	public override CardMultiplayerConstraint MultiplayerConstraint => CardMultiplayerConstraint.MultiplayerOnly;
	public override IEnumerable<CardKeyword> CanonicalKeywords => [.. base.CanonicalKeywords, CardKeyword.Ethereal];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
		[.. base.CanonicalVars, new DamageVar(3m, ValueProp.Move), new IntVar("Hits", 2), new IntVar("AmbushHits", 2)];

	protected override Task OnPlayWithAmbush(PlayerChoiceContext choiceContext, CardPlay cardPlay, int count)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));
		int hits = (int)Math.Min(int.MaxValue, DynamicVars["Hits"].IntValue + (long)count * DynamicVars["AmbushHits"].IntValue);
		return DamageCmd.Attack(DynamicVars.Damage.BaseValue).WithHitCount(hits)
			.FromCard(this, cardPlay).Targeting(cardPlay.Target).WithHitFx("vfx/vfx_attack_slash").Execute(choiceContext);
	}

	internal async Task PassAfterExhaust()
	{
		if (CombatManager.Instance.IsOverOrEnding || CombatState is not { } combat || Pile?.Type != PileType.Exhaust ||
			HasBeenRemovedFromState)
			return;
		var allies = combat.GetTeammatesOf(Owner.Creature)
			.Where(ally => ally.IsAlive && ally.Player != null && ally.Player != Owner && ally.Player.PlayerCombatState != null)
			.ToArray();
		if (allies.Length > 0 && Owner.RunState.Rng.CombatTargets.NextItem(allies)?.Player is { } recipient)
			await CardPileCmd.GiveToAnotherPlayer(this, recipient, PileType.Draw, CardPilePosition.Random);
	}

	protected override void OnUpgrade() => DynamicVars["AmbushHits"].UpgradeValueBy(1m);
}
