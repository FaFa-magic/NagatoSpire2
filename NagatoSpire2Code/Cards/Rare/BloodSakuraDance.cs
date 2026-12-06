using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Token;
using NagatoSpire2.NagatoSpire2Code.Commands;
using NagatoSpire2.NagatoSpire2Code.Keywords;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Rare;

public sealed class BloodSakuraDance() : NagatoCardModel(0, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
	private Queue<Creature?> _pendingRepeats = [];
	private bool _resolvingRepeats;
	private PileType? _deferredFinalPile;

	public override IEnumerable<CardKeyword> CanonicalKeywords => [NagatoKeywords.Choice];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7m, ValueProp.Move)];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		[HoverTipFactory.FromKeyword(CardKeyword.Exhaust)];

	protected override IEnumerable<string> ExtraRunAssetPaths =>
	[
		.. base.ExtraRunAssetPaths,
		.. NagatoChoiceCmd.AssetPaths,
		.. ModelDb.Card<BloodSakuraDanceRepeat>().RunAssetPaths,
		.. ModelDb.Card<BloodSakuraDanceExhaust>().RunAssetPaths
	];

	protected override CardLocation GetResultLocationForCardPlay()
	{
		var location = base.GetResultLocationForCardPlay();
		if (location.pileType is PileType.Exhaust or PileType.None)
		{
			_deferredFinalPile ??= location.pileType;
			return location with { pileType = PileType.Discard };
		}

		return location;
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		ArgumentNullException.ThrowIfNull(cardPlay.Target, nameof(cardPlay.Target));

		if (CombatState is not { } combat || Owner.PlayerCombatState is not { } state ||
			Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(this, cardPlay)
			.Targeting(cardPlay.Target)
			.WithHitFx("vfx/vfx_attack_slash")
			.Execute(choiceContext);

		if (Owner.PlayerCombatState != state || Owner.Creature.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		var repeat = combat.CreateCard<BloodSakuraDanceRepeat>(Owner);
		repeat.SourceCard = this;
		repeat.SourcePlay = cardPlay;

		var exhaust = combat.CreateCard<BloodSakuraDanceExhaust>(Owner);
		exhaust.SourceCard = this;

		await NagatoChoiceCmd.Choose(choiceContext, Owner, [repeat, exhaust]);
	}

	internal void QueueRepeat(Creature? target) => _pendingRepeats.Enqueue(target);

	internal void ClearPendingRepeats()
	{
		_pendingRepeats.Clear();
		_deferredFinalPile = null;
	}

	internal async Task ResolvePendingRepeats(PlayerChoiceContext choiceContext)
	{
		if (_resolvingRepeats || (_pendingRepeats.Count == 0 && _deferredFinalPile == null))
			return;

		_resolvingRepeats = true;
		try
		{
			while (_pendingRepeats.TryDequeue(out var target))
			{
				if (Owner.PlayerCombatState is not { } state ||
					Owner.Creature.IsDead ||
					CombatManager.Instance.IsOverOrEnding ||
					HasBeenRemovedFromState ||
					Pile is not { IsCombatPile: true, Type: not PileType.Exhaust })
					break;

				await CardCmd.AutoPlay(
					choiceContext,
					this,
					target is { IsHittable: true } ? target : null);

				if (Owner.PlayerCombatState != state)
					break;
			}

			if (_deferredFinalPile is { } finalPile &&
				Owner.PlayerCombatState != null &&
				!Owner.Creature.IsDead &&
				!CombatManager.Instance.IsOverOrEnding &&
				!HasBeenRemovedFromState &&
				Pile is { IsCombatPile: true, Type: not PileType.Exhaust })
			{
				if (finalPile == PileType.None)
					await CardPileCmd.RemoveFromCombat(this);
				else if (finalPile == PileType.Exhaust)
					await CardCmd.Exhaust(choiceContext, this);
			}
		}
		finally
		{
			_pendingRepeats.Clear();
			_deferredFinalPile = null;
			_resolvingRepeats = false;
		}
	}

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_pendingRepeats = [];
		_resolvingRepeats = false;
		_deferredFinalPile = null;
	}

	protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2m);
}
