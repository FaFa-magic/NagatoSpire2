using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using NagatoSpire2.NagatoSpire2Code.Acts;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Events;

[RegisterActEvent(typeof(MirrorSea))]
public sealed class MirrorSeaRiftEvent : ModEventTemplate
{
    public override bool IsShared => true;

    // Never rolled organically; forced exclusively on the first '?' room after Act 2's mid-map Treasure chest.
    public override bool IsAllowed(IRunState runState) => false;

    public override EventAssetProfile AssetProfile => new(
        InitialPortraitPath: MirrorSea.RiftEventPortraitPath);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new EventOption(this, OnEnterRift, InitialOptionKey("ENTER_RIFT")),
        new EventOption(this, OnClaimRelic, InitialOptionKey("CLAIM_RELIC"))
    ];

    private Task OnEnterRift()
    {
        ClearCurrentOptions();
        if (Owner?.RunState is RunState runState)
            MirrorSeaRun.ReadyToEnterFromRift(runState, Owner);
        return Task.CompletedTask;
    }

    protected override void OnEventFinished()
    {
        if (!IsFinished && MirrorSeaRun.HasMirrorSea(Owner?.RunState))
            SetEventState(InitialDescription, []);
    }

    private async Task OnClaimRelic()
    {
        if (Owner != null)
        {
            RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner, Rng).ToMutable();
            await RelicCmd.Obtain(relic, Owner);
        }

        SetEventFinished(PageDescription("CLAIM_RELIC"));
    }
}
