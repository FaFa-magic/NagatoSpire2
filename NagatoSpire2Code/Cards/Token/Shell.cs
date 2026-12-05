using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using NagatoSpire2.NagatoSpire2Code.Capabilities;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Models.Capabilities;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

[RegisterCard(typeof(TokenCardPool))]
public sealed class Shell() : NagatoCardModel(0, CardType.Status, CardRarity.Status, TargetType.Self)
{
	public override CardPoolModel VisualCardPool => ModelDb.CardPool<NagatoCardPool>();

	public override bool CanBeGeneratedInCombat => false;

	public override int MaxUpgradeLevel => 0;

	internal IReadOnlyList<PackedShellCapability.Entry> Contents =>
		this.Capability<PackedShellCapability>()?.Entries ?? [];

	protected override IEnumerable<IHoverTip> AdditionalHoverTips =>
		Contents.Count == 0 ? [] : [new HoverTip(TitleLocString, FullContentsText())];

	protected override Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		NagatoLoadingPile.FireShell(choiceContext, this);

	protected override void AddExtraArgsToDescription(LocString description)
	{
		base.AddExtraArgsToDescription(description);
		description.Add("HasContents", Contents.Count > 0);

		var names = Contents.Take(3).Select(entry => entry.Card.Title).ToList();
		if (Contents.Count > 3)
			names.Add("……");

		description.Add("Cards", string.Join("\n", names));
	}

	private string FullContentsText()
	{
		var names = new List<string>();
		var pending = new Stack<(PackedShellCapability.Entry Entry, int Depth)>(
			Contents.Reverse().Select(entry => (entry, 0)));

		while (pending.TryPop(out var item))
		{
			names.Add(new string('　', item.Depth) + item.Entry.Card.Title);
			if (item.Entry.Card is Shell shell)
				foreach (var child in shell.Contents.Reverse())
					pending.Push((child, item.Depth + 1));
		}

		var text = new LocString("cards", Id.Entry + ".description");
		text.Add("HasContents", Contents.Count > 0);
		text.Add("Cards", string.Join("\n", names));
		return text.GetFormattedText();
	}
}
