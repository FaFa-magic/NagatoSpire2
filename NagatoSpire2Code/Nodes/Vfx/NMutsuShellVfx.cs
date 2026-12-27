using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Audio;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NMutsuShellVfx : Node2D
{
    internal const float Flight = .29f;
    internal const float FastFlight = .15f;
    private const string Art = "res://NagatoSpire2/images/vfx/sakura_barrage/";
    internal static IEnumerable<string> AssetPaths => [Art + "kuashetuowei.png", Art + "glow.png", Art + "smoke.png"];
    private Texture2D _shell = null!;
    private Texture2D _glow = null!;
    private Texture2D _smoke = null!;
    private Vector2 _launch;
    private float _age;
    private float _speed;
    private int _hit;

    internal static void Launch(ICombatState combat, IEnumerable<Creature> targets, int hit)
    {
        if (TestMode.IsOn || NonInteractiveMode.IsActive || !combat.IsLiveCombat() ||
            NCombatRoom.Instance is not { } room || SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant)
            return;

        var holder = room.CombatVfxContainer;
        var screenToLocal = holder.GetGlobalTransformWithCanvas().AffineInverse();
        var bounds = room.GetViewportRect();
        var start = screenToLocal * new Vector2(bounds.End.X + 160, bounds.Size.Y * (.32f + .035f * hit));
        SfxCmd.Play(NagatoAudio.AttackEvent, hit == 0 ? .65f : .36f);
        foreach (var target in targets)
        {
            if (room.GetCreatureNode(target) is not { } actor)
                continue;
            var contact = holder.GetGlobalTransform().AffineInverse() * actor.VfxSpawnPosition
                + new Vector2((hit % 2 == 0 ? -1 : 1) * 18, 22 - hit * 13);
            holder.AddChild(new NMutsuShellVfx
            {
                Position = contact,
                _launch = start - contact,
                _speed = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast ? Flight / FastFlight : 1f,
                _hit = hit
            });
        }
    }

    public override void _Ready()
    {
        ZIndex = 28;
        _shell = PreloadManager.Cache.GetTexture2D(Art + "kuashetuowei.png");
        _glow = PreloadManager.Cache.GetTexture2D(Art + "glow.png");
        _smoke = PreloadManager.Cache.GetTexture2D(Art + "smoke.png");
    }

    public override void _Process(double delta)
    {
        _age += (float)delta * _speed;
        if (_age > Flight + .45f)
            QueueFree();
        else
            QueueRedraw();
    }

    private Vector2 PathAt(float t) => _launch * (1 - t) + Vector2.Up * (460 * t * (1 - t));

    public override void _Draw()
    {
        float t = Mathf.Min(1, _age / Flight);
        float fade = 1 - Mathf.Clamp((_age - Flight) / .45f, 0, 1);
        var tip = PathAt(t);
        var point = tip;
        for (int i = 1; i <= 12 && t > (i - 1) * .036f; i++)
        {
            var behind = PathAt(Mathf.Max(0, t - i * .036f));
            float weight = (13 - i) / 12f;
            DrawLine(point, behind, new Color(1, .25f, .06f, .7f * weight * fade), 19 * weight, true);
            DrawLine(point, behind, new Color(1, .9f, .56f, weight * fade), 6 * weight, true);
            point = behind;
        }

        if (_age < Flight)
        {
            DrawSetTransform(tip, (tip - PathAt(t - .02f)).Angle());
            DrawTextureRect(_glow, new Rect2(-84, -48, 142, 96), false, new Color(1, .48f, .14f));
            DrawTextureRect(_shell, new Rect2(-148, -28, 183, 56), false);
            return;
        }

        float p = 1 - fade;
        for (int i = 0; i < 14; i++)
        {
            var ray = Vector2.Right.Rotated(i * 2.4f + _hit * .78f);
            float reach = 12 + Mathf.Sqrt(p) * (66 + i % 5 * 37);
            if (i % 2 == 0)
            {
                float r = 36 + i + 54 * p;
                var center = ray * (reach * .44f) + Vector2.Up * (p * 68);
                DrawTextureRect(_smoke, new Rect2(center - Vector2.One * r, Vector2.One * (2 * r)),
                    false, new Color(.34f, .21f, .29f, .95f * fade));
                DrawTextureRect(_glow, new Rect2(center - Vector2.One * r, Vector2.One * (2 * r)),
                    false, new Color(1.35f, .33f, .08f, fade * fade));
            }
            var spark = ray * reach + Vector2.Down * (82 * p * p);
            var end = spark + ray * ((22 + i % 4 * 19) * fade);
            DrawLine(spark, end, new Color(1, .36f, .07f, .7f * fade), 7 * fade, true);
            DrawLine(spark, end, new Color(1, .91f, .57f, fade), 3 * fade, true);
        }
        DrawArc(Vector2.Zero, 23 + 119 * Mathf.Sqrt(p), 0, Mathf.Tau, 36, new Color(1, .78f, .43f, fade * fade), 5 * fade, true);
        DrawTextureRect(_glow, new Rect2(-170, -170, 340, 340), false, new Color(1.4f, .55f, .12f, fade));
        DrawCircle(Vector2.Zero, 56 * fade * fade, new Color(1, .96f, .75f, fade * fade));
    }
}
