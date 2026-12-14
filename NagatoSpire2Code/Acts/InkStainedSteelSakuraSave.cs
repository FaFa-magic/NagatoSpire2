using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace NagatoSpire2.NagatoSpire2Code.Acts;

public static class InkStainedSteelSakuraSave
{
    public static void NormalizeRun(SerializableRun save)
    {
        if (save.GameMode == GameMode.Blitz)
        {
            int fourth = save.Acts.FindIndex(act => act.Id == ModelDb.GetId<InkStainedSteelSakura>());
            if (fourth > save.CurrentActIndex)
            {
                save.Acts.RemoveAt(fourth);
                RestoreBlitzBosses(save);
            }
        }

        foreach (SerializableActModel act in save.Acts)
            NormalizeRoomLists(act);
        if (save.CurrentActIndex >= 0 && save.CurrentActIndex < save.Acts.Count
            && save.Acts[save.CurrentActIndex].Id == ModelDb.GetId<InkStainedSteelSakura>()
            && save.PreFinishedRoom is { } room && room.EncounterId == ModelDb.GetId<QueenBoss>())
            room.EncounterId = InkStainedSteelSakura.Boss.Id;
    }

    private static void RestoreBlitzBosses(SerializableRun save)
    {
        SerializableActModel? glory = save.Acts.LastOrDefault(act => act.Id == ModelDb.GetId<Glory>());
        if (glory?.SerializableRooms is not { BossEncountersVisited: 0, SecondBossId: not null } rooms
            || glory.SavedMap?.SecondBossPoint is { } boss && save.VisitedMapCoords.Contains(boss.Coord))
            return;

        int level = AscensionManager.ClampToMode(save.GameMode, save.Ascension);
        if (new AscensionManager(save.GameMode, level).HasLevel(AscensionLevel.DoubleBoss))
            return;

        rooms.SecondBossId = null;
        if (glory.SavedMap?.SecondBossPoint is { } second)
        {
            glory.SavedMap.BossPoint.ChildCoords?.Remove(second.Coord);
            glory.SavedMap.SecondBossPoint = null;
        }
    }

    public static void NormalizeRoomLists(SerializableActModel save)
    {
        if (save.Id != ModelDb.GetId<InkStainedSteelSakura>() || save.SerializableRooms is not { } rooms)
            return;

        rooms.EventIds ??= [];
        rooms.NormalEncounterIds ??= [];
        rooms.EliteEncounterIds ??= [];
        if (rooms.BossId == null || rooms.BossId == ModelDb.GetId<QueenBoss>())
            rooms.BossId = InkStainedSteelSakura.Boss.Id;
        if (rooms.EliteEncounterIds.Count == 0
            && (save.SavedMap == null || save.SavedMap.Points.Any(point => point.PointType == MapPointType.Elite)))
            rooms.EliteEncounterIds.AddRange(InkStainedSteelSakura.InitialEliteEncounters.Select(encounter => encounter.Id));
    }
}
