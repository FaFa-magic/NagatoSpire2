using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interactions.RightClick;

namespace NagatoSpire2.NagatoSpire2Code.Combat;

public static class NagatoLoadingInput
{
	public static void Register() => ModRightClickRegistry.Register<CardModel>(MainFile.ModId, "load_card",
		context => context.PlayerChoiceContext == null ? Task.CompletedTask :
			NagatoLoadingPile.Load(context.PlayerChoiceContext, (CardModel)context.Model, manual: true),
		canHandleLocal: context => context.Trigger.Source == ModRightClickSource.HandCard &&
			context.Model is CardModel card && card.Owner == context.Player && NagatoLoadingPile.CanLoadManually(card) &&
			NPlayerHand.Instance is { CurrentMode: NPlayerHand.Mode.Play, InCardPlay: false, IsInCardSelection: false } &&
			NRun.Instance?.GlobalUi is { } ui && ui.Overlays.ScreenCount == 0 && !ui.MapScreen.IsOpen &&
			!ui.TargetManager.IsInSelection && !ui.CapstoneContainer.InUse,
		canExecute: context => context.Trigger.Source == ModRightClickSource.HandCard &&
			context.Model is CardModel card && card.Owner == context.Player && NagatoLoadingPile.CanLoadManually(card));
}
