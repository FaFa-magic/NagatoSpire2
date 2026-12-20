using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Relics;

public enum MirrorForm
{
	Original,
	Broken,
	Perfect
}

public abstract class CelestialMirror(CardType cardType, MirrorForm form) : NagatoRelicModel
{
	private const int Durability = 3;
	private int _combatsCompleted;

	public override RelicRarity Rarity => form == MirrorForm.Original ? RelicRarity.Ancient : RelicRarity.Event;
	public override bool ShowCounter => form == MirrorForm.Original;
	public override int DisplayAmount => ShowCounter ? Durability - CombatsCompleted : 0;

	protected bool HasCost => form != MirrorForm.Perfect;
	protected abstract RelicModel BrokenMirror { get; }
	protected override IEnumerable<IHoverTip> AdditionalHoverTips
	{
		get
		{
			if (form != MirrorForm.Original)
				yield break;

			var broken = BrokenMirror;
			var tip = new HoverTip(broken.Title, broken.DynamicDescription, broken.Icon);
			tip.SetCanonicalModel(broken);
			yield return tip;
		}
	}

	[SavedProperty]
	public int CombatsCompleted
	{
		get => _combatsCompleted;
		set
		{
			AssertMutable();
			_combatsCompleted = value;
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (form != MirrorForm.Original)
			return;

		CombatsCompleted++;
		if (CombatsCompleted >= Durability)
		{
			Flash();
			await RelicCmd.Replace(this, BrokenMirror.ToMutable());
		}
	}

	public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
		form != MirrorForm.Broken && card.Owner == Owner && card.Type == cardType ? playCount + 1 : playCount;

	public override Task AfterModifyingCardPlayCount(CardModel card)
	{
		Flash();
		return Task.CompletedTask;
	}
}
