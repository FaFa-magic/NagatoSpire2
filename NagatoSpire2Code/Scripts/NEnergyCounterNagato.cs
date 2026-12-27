using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace NagatoSpire2.NagatoSpire2Code.Scripts;

public partial class NEnergyCounterNagato : NEnergyCounter
{
    private Label _energy = null!;
    private ShaderMaterial _tide = null!;
    private Tween? _swell;
    private float _target = -1;

    public override void _Ready()
    {
        base._Ready();
        _tide = (ShaderMaterial)GetNode<ColorRect>("%EnergyTide").Material;
        _energy = GetNode<Label>("Label");
        _energy.Draw += RefreshTide;
        RefreshTide();
    }

    private void RefreshTide()
    {
        var text = _energy.Text.AsSpan();
        int separator = text.IndexOf('/');
        if (separator < 1 || !int.TryParse(text[..separator], out int current)
            || !int.TryParse(text[(separator + 1)..], out int maximum))
            return;

        float next = Mathf.Clamp((float)current / Math.Max(maximum, 1), 0, 1.5f);
        if (Mathf.IsEqualApprox(next, _target))
            return;

        bool gain = next > _target;
        _target = next;
        _swell?.Kill();
        _swell = CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _swell.TweenProperty(_tide, "shader_parameter/reserve", next, gain ? .31 : .42);
        _swell.TweenProperty(_tide, "shader_parameter/rush", 0f, .56).From(gain ? 1f : -.55f);
    }
}
