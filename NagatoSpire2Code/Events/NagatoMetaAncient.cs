using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using NagatoSpire2.NagatoSpire2Code.Acts;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

[RegisterActAncient(typeof(MirrorSea))]
public sealed class NagatoMetaAncient : ModAncientEventTemplate
{
    private const decimal MaxHpGain = 8m;
    private const int GoldGain = 120;
    private const int UpgradeCount = 2;

    public override bool IsValidForAct(ActModel act) => act is MirrorSea;
    public override FoolPronounGuess FoolPronounGuess => FoolPronounGuess.Feminine;
    public override Color ButtonColor => new(0.11f, 0.05f, 0.16f, 0.78f);
    public override Color DialogueColor => new("261333");

    public override EventAssetProfile AssetProfile => new(
        BackgroundScenePath: MirrorSea.AncientBgScenePath);

    // Single shared icon for BOTH Ancient and Boss nodes / run history.
    public override AncientEventPresentationAssetProfile AncientPresentationAssetProfile => new(
        MapIconPath: MirrorSea.SharedNodeIconPath,
        MapIconOutlinePath: MirrorSea.SharedNodeIconPath,
        RunHistoryIconPath: MirrorSea.SharedNodeIconPath,
        RunHistoryIconOutlinePath: MirrorSea.SharedNodeIconPath);

    public override IEnumerable<EventOption> AllPossibleOptions =>
    [
        CreateRelicOfferingOption(),
        CreateUpgradeOfferingOption(),
        CreateSupplyOfferingOption()
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        CreateRelicOfferingOption(),
        CreateUpgradeOfferingOption(),
        CreateSupplyOfferingOption()
    ];

    private EventOption CreateRelicOfferingOption() =>
        new(this, ChooseRelicOffering, InitialOptionKey("RELIC"));

    private EventOption CreateUpgradeOfferingOption() =>
        new(this, ChooseUpgradeOffering, InitialOptionKey("UPGRADE"));

    private EventOption CreateSupplyOfferingOption() =>
        new(this, ChooseSupplyOffering, InitialOptionKey("SUPPLY"));

    private async Task ChooseRelicOffering()
    {
        if (Owner != null)
        {
            RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner, Rng).ToMutable();
            await RelicCmd.Obtain(relic, Owner);
        }

        Done();
    }

    private async Task ChooseUpgradeOffering()
    {
        if (Owner != null)
        {
            CardSelectorPrefs prefs = new(CardSelectorPrefs.UpgradeSelectionPrompt, 0, UpgradeCount);
            IEnumerable<CardModel> selected = await CardSelectCmd.FromDeckForUpgrade(Owner, prefs);
            foreach (CardModel card in selected)
                CardCmd.Upgrade(card);
        }

        Done();
    }

    private async Task ChooseSupplyOffering()
    {
        if (Owner != null)
        {
            await CreatureCmd.GainMaxHp(Owner.Creature, MaxHpGain);
            await PlayerCmd.GainGold(GoldGain, Owner);
        }

        Done();
    }
}
