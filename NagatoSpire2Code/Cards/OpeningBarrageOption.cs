using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Cards;

public abstract class OpeningBarrageOption(decimal damage, bool hitsAll) : NagatoChoiceOption
{
	private CardPlay _source = null!;

	public override CardAssetProfile AssetProfile => base.AssetProfile with
	{
		PortraitPath = "res://NagatoSpire2/images/cards/PiercingOnslaught.png"
	};

	protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(damage, ValueProp.Move), new RepeatVar(2)];

	internal void Bind(CardPlay source, decimal amount)
	{
		_source = source;
		if (source.Card.IsUpgraded)
			CardCmd.Upgrade(this);
		DynamicVars.Damage.BaseValue = amount;
		DynamicVars.Repeat.BaseValue = source.Card.DynamicVars.Repeat.BaseValue;
	}

	public override async Task OnChosen(PlayerChoiceContext choiceContext)
	{
		if (_source.Card.CombatState is not { } combat)
			return;

		var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue)
			.FromCard(_source.Card, _source)
			.WithHitCount(DynamicVars.Repeat.IntValue)
			.WithHitFx("vfx/vfx_attack_blunt");

		if (hitsAll)
			attack.TargetingAllOpponents(combat);
		else if (_source.Target is { IsHittable: true } target)
			attack.Targeting(target);
		else
			return;

		await attack.Execute(choiceContext);
	}

	protected override void OnUpgrade() => DynamicVars.Repeat.UpgradeValueBy(1m);
}
