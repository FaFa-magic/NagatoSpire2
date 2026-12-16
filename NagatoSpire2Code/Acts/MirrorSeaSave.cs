using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Acts;

public static class MirrorSeaSave
{
    public static void NormalizeRun(SerializableRun save)
    {
        if (save.GameMode == GameMode.Blitz)
        {
            int mirror = save.Acts.FindIndex(act => act.Id == ModelDb.GetId<MirrorSea>());
            if (mirror > save.CurrentActIndex)
                save.Acts.RemoveAt(mirror);
        }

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

        if (rooms.EliteEncounterIds.Count > 0 || save.SavedMap == null
            || save.SavedMap.Points.Any(p => p.PointType == MapPointType.Elite))
        {
            var elites = MirrorSea.InitialEliteEncounters.Select(e => e.Id).ToArray();
            rooms.EliteEncounterIds = rooms.EliteEncounterIds.Where(elites.Contains).Union(elites).ToList();
        }

        if (rooms.EventIds.Count == 0
            && (save.SavedMap == null || save.SavedMap.Points.Any(p => p.PointType == MapPointType.Unknown)))
        {
            rooms.EventIds.AddRange(MirrorSea.PoolEvents.Select(e => e.Id));
        }
    }
}
