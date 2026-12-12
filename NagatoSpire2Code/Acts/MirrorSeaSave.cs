using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Acts;

public static class MirrorSeaSave
{
    public static void NormalizeRun(SerializableRun save)
    {
        foreach (SerializableActModel act in save.Acts)
            NormalizeRoomLists(act);
    }

    public static void NormalizeRoomLists(SerializableActModel save)
    {
        if (save.Id != ModelDb.GetId<MirrorSea>() || save.SerializableRooms is not { } rooms)
            return;

        rooms.EventIds ??= [];
        rooms.NormalEncounterIds ??= [];
        rooms.EliteEncounterIds ??= [];

        rooms.BossId ??= MirrorSea.Boss.Id;
        rooms.AncientId ??= MirrorSea.MirrorAncient.Id;

        if (rooms.EliteEncounterIds.Count == 0
            && (save.SavedMap == null || save.SavedMap.Points.Any(p => p.PointType == MapPointType.Elite)))
        {
            rooms.EliteEncounterIds.AddRange(MirrorSea.InitialEliteEncounters.Select(e => e.Id));
        }

        if (rooms.EventIds.Count == 0
            && (save.SavedMap == null || save.SavedMap.Points.Any(p => p.PointType == MapPointType.Unknown)))
        {
            rooms.EventIds.AddRange(MirrorSea.PoolEvents.Select(e => e.Id));
        }
    }
}
