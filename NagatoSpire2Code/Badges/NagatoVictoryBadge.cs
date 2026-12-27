using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Badges;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using STS2RitsuLib.Scaffolding.Content;

namespace NagatoSpire2.NagatoSpire2Code.Badges;

public abstract class NagatoVictoryBadge<TEncounter> : ModBadgeTemplate where TEncounter : EncounterModel
{
    public sealed override bool RequiresWin => false;

    public sealed override bool IsObtained(SerializableRun run, SerializablePlayer player)
    {
        var encounter = ModelDb.GetId<TEncounter>();
        var lastRoom = run.MapPointHistory.LastOrDefault()?.LastOrDefault()?.Rooms.LastOrDefault();
        return run.MapPointHistory.SelectMany(act => act).SelectMany(point => point.Rooms)
            .Any(room => room.RoomType == RoomType.Boss && room.ModelId == encounter
                && (room != lastRoom || run.WinTime > 0 || run.PreFinishedRoom?.EncounterId == encounter));
    }
}
