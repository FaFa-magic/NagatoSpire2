using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Audio;
using NagatoSpire2.NagatoSpire2Code.Monsters;
using static NagatoSpire2.NagatoSpire2Code.Nodes.Vfx.NNagatoDecreeVfx;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

internal static class NagatoDecreeVfx
{
    internal static IEnumerable<string> AssetPaths => [MirrorShader, GlowPath];

    internal static AttackCommand Strike(NagatoBoss boss, AttackCommand attack, int hits, bool climax = false)
    {
        float charge = climax ? EclipseCharge : VolleyCharge;
        attack.WithAttackerAnim("Attack", charge).OnlyPlayAnimOnce().WithAttackerFx(null, NagatoAudio.AttackEvent);
        if (!CanPlay())
            return attack;

        NNagatoDecreeVfx? wheel = null;
        Dictionary<Creature, int> contacts = new();
        return attack.WithAttackerFx(() => wheel = Create(boss, climax ? Form.Eclipse : Form.Volley, hits))
            .WithHitVfxNode(target =>
            {
                if (wheel == null || NCombatRoom.Instance?.GetCreatureNode(target) is not { } node)
                    return null;
                int hit = contacts.GetValueOrDefault(target);
                contacts[target] = hit + 1;
                return wheel.Fire(node.VfxSpawnPosition, hit);
            });
    }

    internal static void Cast(NagatoBoss boss) => Play(boss, Form.Ward);
    internal static void Shatter(NagatoBoss boss) => Play(boss, Form.Shatter);
    internal static void Intercept(NagatoBoss boss) => Play(boss, Form.Intercept);

    private static bool CanPlay() => !TestMode.IsOn && !NonInteractiveMode.IsActive &&
        SaveManager.Instance.PrefsSave.FastMode != FastModeType.Instant;

    private static void Play(NagatoBoss boss, Form form)
    {
        if (CanPlay() && boss.Creature.GetVfxContainer() is { } parent)
            parent.AddChildSafely(Create(boss, form, 1));
    }

    private static NNagatoDecreeVfx? Create(NagatoBoss boss, Form form, int hits) =>
        NCombatRoom.Instance?.GetCreatureNode(boss.Creature) is { } node
            ? Begin(form, node.VfxSpawnPosition, boss.IsKamui, hits, SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast)
            : null;
}
