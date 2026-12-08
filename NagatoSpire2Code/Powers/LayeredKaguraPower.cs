using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace NagatoSpire2.NagatoSpire2Code.Powers;

public sealed class LayeredKaguraPower : NagatoPowerModel
{
	public override PowerType Type => PowerType.Buff;
	public override PowerStackType StackType => PowerStackType.Counter;
	protected override bool UsesPackedIcon => true;
	protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];
	protected override IEnumerable<IHoverTip> AdditionalHoverTips => [HoverTipFactory.Static(StaticHoverTip.ReplayStatic)];

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner.Player || player.PlayerCombatState is not { } state ||
			Owner.IsDead || CombatManager.Instance.IsOverOrEnding)
			return;

		int repeats = Amount;
		for (int i = 0; i < repeats; i++)
		{
			if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState != state ||
				state.Hand.Cards.Count == 0)
				break;
			Flash();
			var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 1)
			{
				RequireManualConfirmation = state.Hand.Cards.Count > 1
			};
			var card = (await CardSelectCmd.FromSimpleGrid(choiceContext, state.Hand.Cards, player, prefs)).FirstOrDefault();
			if (Owner.IsDead || CombatManager.Instance.IsOverOrEnding || player.PlayerCombatState != state)
				break;
			if (card?.Owner != player || card.HasBeenRemovedFromState || card.Pile != state.Hand)
				continue;
			if (!card.EnergyCost.CostsX && card.EnergyCost.GetWithModifiers(CostModifiers.None) >= 0)
				card.EnergyCost.AddThisCombat(1);
			card.BaseReplayCount++;
		}
	}
}
