namespace NagatoSpire2.NagatoSpire2Code.Afflictions;

public sealed class Bloodtide : NagatoAfflictionModel
{
    public const string ScenePath = "res://NagatoSpire2/scenes/cards/overlays/afflictions/Bloodtide.tscn";

    public override bool IsStackable => true;
    public override bool HasExtraCardText => true;
}
