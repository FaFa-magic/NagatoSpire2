using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Cards.Ancient;
using NagatoSpire2.NagatoSpire2Code.Cards.Rare;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NNagatoCardVfx : MeshInstance2D
{
    internal const string ShaderPath = "res://NagatoSpire2/shaders/vfx/nagato_card_flourish.gdshader";
    private enum Motif { Slash, Salvo, Guard, Plating, Windup, Prayer, Blessing, Thunder, Kagura, BloodDance, Embers }
    private static ArrayMesh? _sheet;
    private static int _active;
    private ShaderMaterial _material = null!;
    private float _speed, _progress;

    private static bool Skip => TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance == null ||
        SaveManager.Instance.PrefsSave.FastMode == FastModeType.Instant;

    internal static void Attach(AttackCommand attack)
    {
        if (attack.HitVfx is not (VfxCmd.slashPath or VfxCmd.bluntPath) || attack.ModelSource is Iai || Skip)
            return;
        var motif = attack.ModelSource switch
        {
            MoveAsThunder => Motif.Thunder,
            SakuraKagura => Motif.Kagura,
            BloodSakuraDance => Motif.BloodDance,
            UndyingEmbers => Motif.Embers,
            _ => attack.HitVfx == VfxCmd.slashPath ? Motif.Slash : Motif.Salvo
        };
        attack.WithHitFx(null, attack.HitSfx, attack.TmpHitSfx)
            .WithHitVfxNode(target => Create(target, motif, attack.Results.Count(), attack.IsMultiTargeted));
    }

    internal static void Cast(CardModel card)
    {
        if (card.Type is not (CardType.Skill or CardType.Power) ||
            card is LastWhiteLight or SakuraForm or BattleDisposition || Skip)
            return;
        var motif = card.GainsBlock ? Motif.Guard : card.Type == CardType.Power ? Motif.Blessing : Motif.Prayer;
        NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(Create(card.Owner.Creature, motif));
    }

    internal static void Empower(PowerModel power)
    {
        if (power is not (PlatingPower or WindupPower) || Skip)
            return;
        NCombatRoom.Instance?.CombatVfxContainer.AddChildSafely(Create(power.Owner,
            power is PlatingPower ? Motif.Plating : Motif.Windup));
    }

    private static NNagatoCardVfx? Create(Creature target, Motif motif, int hit = 0, bool crowd = false)
    {
        if (_active >= 16 || NCombatRoom.Instance?.GetCreatureNode(target) is not { } actor ||
            !actor.IsVisibleInTree() || actor.IsQueuedForDeletion())
            return null;
        var container = NCombatRoom.Instance.CombatVfxContainer;
        var at = container.GetGlobalTransform().AffineInverse() * actor.VfxSpawnPosition;
        var material = new ShaderMaterial { Shader = ResourceLoader.Load<Shader>(ShaderPath) };
        material.SetShaderParameter("motif", (int)motif);
        material.SetShaderParameter("variation", Mathf.PosMod(at.X * .007f + .382f * hit, 1f));
        float angle = motif switch
        {
            Motif.Slash => hit % 2 == 0 ? .76f : -.68f,
            Motif.Salvo => -.24f + .16f * (hit % 4),
            Motif.Kagura => hit * Mathf.Pi / 5,
            _ => 0
        };
        bool fast = SaveManager.Instance.PrefsSave.FastMode == FastModeType.Fast;
        float duration = motif is Motif.Slash or Motif.Salvo ? .48f : .68f;
        return new NNagatoCardVfx
        {
            Position = at,
            Mesh = _sheet ??= MakeSheet(),
            Rotation = angle,
            Modulate = new Color(1f, 1f, 1f, hit == 0 ? 1 : .78f),
            Scale = Vector2.One * (crowd ? .8f : 1f),
            Material = material,
            _material = material,
            _speed = (fast ? 1.6f : 1f) / duration
        };
    }

    public override void _EnterTree() => _active++;
    public override void _ExitTree() => _active--;

    public override void _Process(double delta)
    {
        _progress += (float)delta * _speed;
        if (_progress >= 1)
            QueueFree();
        else
            _material.SetShaderParameter("progress", _progress);
    }

    private static ArrayMesh MakeSheet()
    {
        const int count = 45;
        Vector2[] corners = [Vector2.Zero, Vector2.Right, Vector2.One, Vector2.Down];
        var positions = new Vector2[count * 4];
        var uv = new Vector2[count * 4];
        var indices = new int[count * 6];
        var data = new float[count * 16];
        for (int i = 0; i < count; i++)
        {
            var v = 4 * i;
            for (int j = 0; j < 4; j++)
            {
                uv[v + j] = corners[j];
                positions[v + j] = (corners[j] - Vector2.One * .5f) * 560;
                data[(v + j) * 4] = i;
            }
            indices[6 * i] = indices[6 * i + 3] = v;
            indices[6 * i + 1] = v + 1;
            indices[6 * i + 2] = indices[6 * i + 4] = v + 2;
            indices[6 * i + 5] = v + 3;
        }

        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = positions;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        arrays[(int)Mesh.ArrayType.Custom0] = data;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        var mesh = new ArrayMesh();
        var format = (Mesh.ArrayFormat)((ulong)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, flags: format);
        return mesh;
    }
}
