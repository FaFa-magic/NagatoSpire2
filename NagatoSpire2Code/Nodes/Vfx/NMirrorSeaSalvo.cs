using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using NagatoSpire2.NagatoSpire2Code.Powers;

namespace NagatoSpire2.NagatoSpire2Code.Nodes.Vfx;

public partial class NMirrorSeaSalvo : Node2D
{
    private Vector2[] _targets = [];
    private float _age;

    public static NMirrorSeaSalvo? Create(Creature source)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room || source.CombatState is not { } combat ||
            room.GetCreatureNode(source) is not { } attacker)
            return null;

        var origin = attacker.VfxSpawnPosition;
        if (source.Powers.OfType<VanishingTidePower>().Any(p => p.Offscreen && p.IsVisible))
            origin += new Vector2(580, -135);

        return new NMirrorSeaSalvo
        {
            GlobalPosition = origin,
            _targets = combat.PlayerCreatures.Where(c => c.IsAlive)
                .Select(c => room.GetCreatureNode(c)?.VfxSpawnPosition - origin).OfType<Vector2>().ToArray()
        };
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age > 0.76f)
            QueueFree();
        else
            QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var end in _targets)
        {
            for (int i = -2; i <= 2; i++)
            {
                float t = Mathf.Clamp((_age - 0.10f - 0.031f * Mathf.Abs(i)) / 0.36f, 0, 1);
                if (t <= 0 || t >= 1)
                    continue;

                Vector2 Point(float u) => end * u + Vector2.Up * ((78 + 84 * i) * Mathf.Sin(u * Mathf.Pi));
                var head = Point(t);
                for (int j = 1; j <= 12; j++)
                {
                    var tail = Point(Mathf.Max(0, t - j * 0.019f));
                    float a = 1f - j / 13f;
                    DrawLine(head, tail, new Color(1f, 0.01f, 0.09f, 0.36f * a), 20 * a, true);
                    DrawLine(head, tail, new Color(1f, 0.42f + 0.5f * a, 0.47f, a), 6 * a, true);
                    head = tail;
                }
            }

            if (_age < 0.45f)
                continue;
            float burst = (_age - 0.45f) / 0.31f;
            DrawArc(end, 140 * burst, 0, Mathf.Tau, 48, new Color(1, 0.62f, 0.30f, 1 - burst), 6, true);
            for (int i = 0; i < 17; i++)
            {
                var dir = Vector2.FromAngle(i * 2.4f) * (105 + 6 * i);
                DrawLine(end + dir * burst * burst, end + dir * Mathf.Sqrt(burst),
                    new Color(1, 0.14f, 0.24f, 1 - burst), 5, true);
            }
        }
    }
}
