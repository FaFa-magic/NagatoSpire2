using MegaCrit.Sts2.Core.Entities.Cards;

namespace NagatoSpire2.NagatoSpire2Code.Afflictions;

public sealed class Offbeat : NagatoAfflictionModel
{
    public const string ScenePath = "res://NagatoSpire2/scenes/cards/overlays/afflictions/Offbeat.tscn";
    public override bool HasExtraCardText => true;
    public override bool CanAfflictUnplayableCards => false;
    public override bool CanAfflictCardType(CardType cardType) =>
        cardType is CardType.Attack or CardType.Skill or CardType.Power;
}
