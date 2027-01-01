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
        int fourth = save.Acts.FindIndex(act => act.Id == ModelDb.GetId<InkStainedSteelSakura>());
        if (fourth > save.CurrentActIndex)
        {
            RestoreGloryBosses(save);
            if (InkStainedSteelSakuraRun.IsBlitz(save.GameMode))
                save.Acts.RemoveAt(fourth);
        }

        foreach (SerializableActModel act in save.Acts)
            NormalizeRoomLists(act);
        if (save.CurrentActIndex >= 0 && save.CurrentActIndex < save.Acts.Count
            && save.Acts[save.CurrentActIndex].Id == ModelDb.GetId<InkStainedSteelSakura>()
            && save.PreFinishedRoom is { } room && room.EncounterId == ModelDb.GetId<QueenBoss>())
            room.EncounterId = InkStainedSteelSakura.Boss.Id;
    }

    private static void RestoreGloryBosses(SerializableRun save)
    {
        int index = save.Acts.FindLastIndex(act => act.Id == ModelDb.GetId<Glory>());
        if (index < 0 || index < save.CurrentActIndex)
            return;

        SerializableActModel glory = save.Acts[index];
        if (glory.SerializableRooms is not { BossEncountersVisited: < 2, SecondBossId: not null } rooms
            || index == save.CurrentActIndex && glory.SavedMap?.SecondBossPoint is { } boss && save.VisitedMapCoords.Contains(boss.Coord))
            return;

#if STS2_111
        var ascension = new AscensionManager(save.Ascension);
#else
        var ascension = new AscensionManager(save.GameMode, AscensionManager.ClampToMode(save.GameMode, save.Ascension));
#endif
        if (ascension.HasLevel(AscensionLevel.DoubleBoss))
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
        if (save.SavedMap == null || save.SavedMap.StartingPoint?.PointType == MapPointType.Unknown)
        {
            rooms.EventIds = [InkStainedSteelSakura.OpeningEvent.Id];
            rooms.EliteEncounterIds = [InkStainedSteelSakura.Elite.Id];
        }
        else if (rooms.EliteEncounterIds.Count == 0)
            rooms.EliteEncounterIds.Add(InkStainedSteelSakura.Elite.Id);
    }
}
