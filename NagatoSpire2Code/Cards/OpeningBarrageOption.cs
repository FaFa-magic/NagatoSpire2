using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;

namespace NagatoSpire2.NagatoSpire2Code.Cards;

public abstract class OpeningBarrageOption(decimal damage, bool hitsAll) : NagatoChoiceOption(nameof(PiercingOnslaught))
{
	private CardPlay _source = null!;

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(damage, ValueProp.Move)];

	internal void Bind(CardPlay source, decimal amount)
	{
		_source = source;
		DynamicVars.Damage.BaseValue = amount;
	}

	public override async Task OnChosen(PlayerChoiceContext choiceContext)
	{
		if (_source.Card.CombatState is not { } combat)
			return;

		var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(_source.Card, _source)
			.WithHitFx("vfx/vfx_attack_blunt");

		if (hitsAll)
			attack.TargetingAllOpponents(combat);
		else if (_source.Target is { IsHittable: true } target)
			attack.Targeting(target);
		else
			return;

		await attack.Execute(choiceContext);
	}
}
