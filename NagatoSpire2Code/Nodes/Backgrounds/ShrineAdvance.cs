using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Characters;
using NagatoSpire2.NagatoSpire2Code.Nodes.Ui;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Backgrounds;

internal static class ShrineAdvance
{
    internal static void PositionParty(List<NCreature> actors, bool centered)
    {
        var players = actors.Where(node => node.Entity.IsPlayer).OrderByDescending(node => LocalContext.IsMe(node.Entity)).ToList();
        if (players.Count < 2)
            return;

        float spacing = Mathf.Min(184f, 552f / (players.Count - 1));
        float center = centered ? 0 : -300;
        for (int i = 0; i < players.Count; i++)
        {
            var player = players[i];
            bool right = i % 2 == 0;
            float distance = players.Count % 2 == 0 ? i / 2 + .5f : (i + 1) / 2;
            float x = center + (right ? distance : -distance) * spacing;
            var position = new Vector2(x, i < players.Count / 2 ? 228 : 188);
            var tint = LocalContext.IsMe(player.Entity) ? Colors.White : new Color(.88f, .88f, .88f);
            foreach (var pet in actors.Where(n => n.Entity.PetOwner == player.Entity.Player))
            {
                pet.Position += position - player.Position;
                pet.Visuals.Modulate = tint;
            }
            player.Position = position;
            player.Visuals.Modulate = tint;
            NNagatoLoadingPile.PositionBeside(player, right);
        }
    }

    internal static async Task Move(ICombatState combat, int wave)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance is not { } room ||
            room.Background is not NShrineApproach stage)
            return;

        var actors = room.CreatureNodes.Where(node => combat.Allies.Contains(node.Entity) && node.Entity.IsAlive &&
            node.Entity.PetOwner?.Creature.IsDead != true).ToList();
        var start = actors.Select(node => node.Position).ToArray();
        foreach (var actor in actors)
        {
            if (actor.Body.Scale.X < 0)
                actor.Body.Scale *= new Vector2(-1, 1);
            if (actor.Visuals.FormVfxHolder is { } vfx && vfx.Scale.X < 0)
                vfx.Scale *= new Vector2(-1, 1);
        }
        if (wave == 1 && actors.Any(a => a.Entity.IsPlayer))
        {
            NCombatRoom.PositionPlayersAndPets(actors, room.SceneContainer.Scale.X, false);
            PositionParty(actors, false);
        }
        var end = actors.Select(node => node.Position).ToArray();

        void Frame(float t)
        {
            if (!GodotObject.IsInstanceValid(stage))
                return;
            float u = t * t * (3f - 2f * t);
            float surge = Mathf.Sin(t * Mathf.Pi);
            stage.Follow(wave - 1 + u, surge);
            for (int i = 0; i < actors.Count; i++)
            {
                if (!GodotObject.IsInstanceValid(actors[i]))
                    continue;
                actors[i].Position = start[i].Lerp(end[i], u) +
                    new Vector2(148 * surge, -12 * surge * Mathf.Abs(Mathf.Sin(t * Mathf.Tau * 2f)));
            }
        }

        var speed = SaveManager.Instance.PrefsSave.FastMode;
        if (speed == FastModeType.Instant)
        {
            Frame(1);
            return;
        }
        var runners = actors.Where(node => node.Entity.Player?.Character is NagatoCharacter &&
            node.Visuals.SpineBody?.HasAnimation("move") == true).ToArray();
        foreach (var runner in runners)
            runner.SetAnimationTrigger("Pursue");
        Frame(0);
        var tween = stage.CreateTween();
        tween.TweenMethod(Callable.From<float>(Frame), 0f, 1f, speed == FastModeType.Fast ? .55 : 1.18);
        await GameApi.Current.AwaitTween(tween, stage);
        foreach (var runner in runners)
            if (GodotObject.IsInstanceValid(runner) && runner.Entity.IsAlive)
                runner.SetAnimationTrigger("Idle");
    }
}
