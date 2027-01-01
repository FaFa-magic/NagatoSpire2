#if STS2_111
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Common;

internal sealed class CalculatedHitCountVar(string name) : CalculatedVar(name)
{
	public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
	{
		int hits = (int)Calculate(target);
		PreviewValue = runGlobalHooks && card.CombatState is { } combat
			? Hook.ModifyAttackHitCount(combat, DamageCmd.Attack(0m).FromCard(card, null), hits)
			: hits;
	}
}
#endif
