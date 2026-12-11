using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Cards.Basic;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public abstract class KamuiChoiceOption() : NagatoChoiceOption(nameof(Kamui))
{
	internal CardModel SourceCard { get; set; } = null!;

	internal CardPlay SourcePlay { get; set; } = null!;
}
