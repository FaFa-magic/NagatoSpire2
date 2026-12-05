using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace NagatoSpire2.NagatoSpire2Code.Cards.Token;

public abstract class KamuiChoiceOption : NagatoChoiceOption
{
	internal CardModel SourceCard { get; set; } = null!;

	internal CardPlay SourcePlay { get; set; } = null!;
}
